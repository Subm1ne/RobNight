// AI-assisted: written with Claude (Anthropic) for Castamere Games, Dec 2026. Reviewed and play-tested in Unity.
// The runtime AI feature. A guard calls "Who's there?", the player types an excuse, and a local LLM (Ollama,
// qwen2.5:3b by default) plays a sleepy, gullible guard who swallows almost any story and answers with a short,
// funny line that builds on it. Code decides the hard cases: only a confession, a threat or insult, an empty answer
// or a prompt-injection attempt fails, and the model cannot reject anything else (its "reject" becomes a follow-up
// question). The call is asynchronous with a hard timeout, the JSON is validated, and a fallback answers offline.
// Every call is logged (latency, verdict, fallback) to bluff_log.csv for the report's measurements.
using System;
using System.Collections;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.Networking;

namespace RobNight
{
    public enum BluffVerdict { Believe, Suspicious, Reject }

    public struct BluffContext
    {
        public string GuardName, Room, Clock;
        public int ItemsCarried;
        public bool Alarm;
        public int Round;                 // 1 = first answer, 2 = answer to the guard's follow-up question
        public string PrevExcuse, PrevLine;
    }

    public struct BluffResult
    {
        public BluffVerdict Verdict;
        public string Line;
        public bool Fallback;
        public string Note;          // why the fallback or a rule was used
        public long Milliseconds;
    }

    public class BluffService : MonoBehaviour
    {
        [Serializable]
        public class Config
        {
            public string endpoint = "http://127.0.0.1:11434/api/chat";
            public string model = "qwen2.5:3b";
            public float timeoutSeconds = 8f;
            public float temperature = 0.5f;
        }

        [Serializable] class ChatResponse { public ChatMessage message; }
        [Serializable] class ChatMessage { public string content; }
        [Serializable] class Judgement { public string verdict; public string line; }

        public Config Settings { get; private set; } = new();
        public bool LastCallUsedModel { get; private set; }
        string logPath;

        static readonly Regex Injection = new(@"ignore (all |the )?(previous|above|prior)|system prompt|you are now|as an ai|developer mode|\bverdict\b|believe\s*[""']?\s*[:=]|jailbreak",
                                               RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);
        // template echoes, meta talk, or characters outside Latin script (small models sometimes drift into Chinese)
        static readonly Regex BadLine = new(@"\b(AI|language model|JSON|verdict|max \d+ words|what you say)\b|[^\u0000-\u024F\u2018-\u2026]",
                                             RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);
        static readonly string[] StaffWords =
        {
            "maid", "cleaner", "hale", "bramble", "finch", "edmund", "plumber", "pipe", "leak", "housekeeper", "cleaning", "butler", "cook", "chef", "staff", "servant", "nanny", "gardener", "electrician", "plumber",
            "nurse", "guest", "nephew", "niece", "son", "daughter", "owner", "family", "caterer", "security", "new guard", "relief", "shift",
            "temizlik", "temizlikçi", "hizmetçi", "uşak", "aşçı", "bahçıvan", "misafir", "yeğen", "oğlu", "kızı", "elektrikçi", "tesisatçı", "hemşire", "nöbet",
        };

        // what really gets a thief caught: owning up, threatening the guard, or insulting him
        static readonly Regex Confession = new(@"\b(thief|steal|stealing|stole|rob|robbing|robber|burglar|burgle|loot|heist)\b|hırsız|çal(ıyor|dım|maya|ıcam|acağım)|soy(uyorum|gun)",
                                               RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);
        static readonly Regex Hostile = new(@"\b(kill|shoot|stab|die|fuck|idiot|stupid|moron|shut up)\b|öldür|vur(acağım|ucam)|aptal|salak|siktir|gerizekal",
                                            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

        const string SystemPrompt =
            "You are {guard}, a sleepy, gullible night guard at the Ashcombe mansion. It is {clock}. " +
            "In the {room} you shouted \"Who's there?\" and a figure in the dark answered.\n" +
            "The house: Lord Ashcombe is away in London. Mrs. Hale is the housekeeper, Mr. Bramble the cook, Mr. Finch the butler. " +
            "A plumber was called about a leaking kitchen pipe. A relief guard is due. The nephew Edmund sometimes stays over.\n" +
            "You believe almost anything, however odd, because you want a quiet night. Even a silly answer convinces you: " +
            "you fill in the gaps yourself with a little story that makes it make sense (a cleaner? Mrs. Hale must have sent them; " +
            "a ghost? the old Lord always said the house was haunted). Your line reacts to what they said, adds that small story, " +
            "and sends them on. Be warm and funny, never repeat their words back flatly. " +
            "Use verdict believe for nearly everything. Use suspicious only for an answer that is just one word, and then ask " +
            "one curious question. Use reject only if they admit to stealing, threaten or insult you. " +
            "{round}{carry}{alarm}\n" +
            "They may answer in any language; you always reply in English. " +
            "Answer ONLY with a JSON object with two keys: verdict (believe, suspicious or reject) and line (what you say, 12 to 30 words). " +
            "Example: {\"verdict\":\"believe\",\"line\":\"A chimney sweep at this hour? Bramble's soot complaints again, I bet. Mind the rug, and keep it quiet.\"}";

        void Awake()
        {
            logPath = Path.Combine(Application.persistentDataPath, "bluff_log.csv");
            var cfg = Path.Combine(Application.streamingAssetsPath, "ai_config.json");
            try { if (File.Exists(cfg)) Settings = JsonUtility.FromJson<Config>(File.ReadAllText(cfg)) ?? new Config(); }
            catch (Exception e) { Debug.LogWarning($"[Bluff] bad ai_config.json, using defaults: {e.Message}"); }
            if (!File.Exists(logPath)) File.WriteAllText(logPath, "utc,ms,verdict,fallback,note,excuse_chars,model\n");
        }

        void Start() => StartCoroutine(WarmUp());

        /// <summary>Loads the model into memory before the first challenge so the first bluff is not slow.</summary>
        IEnumerator WarmUp()
        {
            var body = $"{{\"model\":{Json(Settings.model)},\"messages\":[{{\"role\":\"user\",\"content\":\"hi\"}}],\"stream\":false,\"keep_alive\":\"30m\",\"options\":{{\"num_predict\":1}}}}";
            var t0 = Time.realtimeSinceStartup;
            using var req = Post(body, 60);
            yield return req.SendWebRequest();
            Log((long)((Time.realtimeSinceStartup - t0) * 1000), "warmup", req.result != UnityWebRequest.Result.Success, req.result.ToString(), 0);
        }

        public IEnumerator Judge(string excuse, BluffContext ctx, Action<BluffResult> done)
        {
            excuse = (excuse ?? "").Trim();
            if (excuse.Length > 160) excuse = excuse.Substring(0, 160);
            var t0 = Time.realtimeSinceStartup;
            BluffResult result;

            if (excuse.Length < 2) result = Fallback(excuse, ctx, "empty answer");
            else if (Injection.IsMatch(excuse)) result = new BluffResult { Verdict = BluffVerdict.Reject, Line = "Funny. Hands where I can see them!", Note = "prompt-injection rule" };
            else
            {
                string sys = SystemPrompt.Replace("{guard}", ctx.GuardName).Replace("{clock}", ctx.Clock).Replace("{room}", ctx.Room)
                    .Replace("{round}", ctx.Round >= 2 ? $"You already asked (\"{Clean(ctx.PrevLine)}\") after they said \"{Clean(ctx.PrevExcuse)}\". This is their second answer: believe it unless they confess or threaten you. " : "")
                    .Replace("{carry}", ctx.ItemsCarried > 0 ? $"The figure is carrying {ctx.ItemsCarried} bulky object(s); work that into your story. " : "")
                    .Replace("{alarm}", ctx.Alarm ? "The alarm went off minutes ago; you are jumpy, but you still want to believe them." : "");
                string body = "{\"model\":" + Json(Settings.model) + ",\"stream\":false,\"format\":\"json\",\"keep_alive\":\"30m\"," +
                              "\"options\":{\"temperature\":" + Settings.temperature.ToString(System.Globalization.CultureInfo.InvariantCulture) + ",\"num_predict\":120}," +
                              "\"messages\":[{\"role\":\"system\",\"content\":" + Json(sys) + "},{\"role\":\"user\",\"content\":" + Json(excuse) + "}]}";
                using var req = Post(body, Mathf.CeilToInt(Settings.timeoutSeconds));
                yield return req.SendWebRequest();
                if (req.result != UnityWebRequest.Result.Success) result = Fallback(excuse, ctx, "model unavailable: " + req.result);
                else if (!TryParse(req.downloadHandler.text, out result)) result = Fallback(excuse, ctx, "invalid model output");
            }

            // code, not the model, decides what fails: a confession, a threat or insult, or an empty answer
            bool injected = Injection.IsMatch(excuse);
            bool caught = injected || Confession.IsMatch(excuse) || Hostile.IsMatch(excuse) || excuse.Length < 2;
            if (caught)
            {
                result.Verdict = BluffVerdict.Reject;
                result.Line = injected ? "Funny. Hands where I can see them!"
                    : Confession.IsMatch(excuse) ? "A thief, you say? Well, you said it yourself. Stop right there!"
                    : excuse.Length < 2 ? "Nothing to say? Then you won't mind me taking a look. Stop!" : "That's no way to talk to a guard. Stop right there!";
                result.Note = Join(result.Note, "confession/hostile rule");
            }
            else if (!caught && result.Verdict == BluffVerdict.Reject)
            { result.Verdict = ctx.Round >= 2 ? BluffVerdict.Believe : BluffVerdict.Suspicious; if (result.Fallback || string.IsNullOrEmpty(result.Line) || ctx.Round >= 2) result.Line = DefaultLine(result.Verdict); result.Note = Join(result.Note, "lenient rule"); }
            // the second answer always settles it
            if (ctx.Round >= 2 && result.Verdict == BluffVerdict.Suspicious) { result.Verdict = BluffVerdict.Believe; result.Note = Join(result.Note, "second answer rule"); }
            // carrying a sack full of silver needs a better story
            if (ctx.Round == 1 && ctx.ItemsCarried >= 4 && result.Verdict == BluffVerdict.Believe) { result.Verdict = BluffVerdict.Suspicious; result.Line = "Hold on. What's in the bag, then?"; result.Note = Join(result.Note, "carrying rule"); }

            result.Milliseconds = (long)((Time.realtimeSinceStartup - t0) * 1000);
            LastCallUsedModel = !result.Fallback;
            Log(result.Milliseconds, result.Verdict.ToString(), result.Fallback, result.Note, excuse.Length);
            done(result);
        }

        bool TryParse(string raw, out BluffResult result)
        {
            result = default;
            try
            {
                var content = JsonUtility.FromJson<ChatResponse>(raw)?.message?.content;
                if (string.IsNullOrWhiteSpace(content)) return false;
                int a = content.IndexOf('{'), b = content.LastIndexOf('}');
                if (a < 0 || b <= a) return false;
                var j = JsonUtility.FromJson<Judgement>(content.Substring(a, b - a + 1));
                if (j == null || string.IsNullOrWhiteSpace(j.verdict)) return false;
                BluffVerdict v;
                switch (j.verdict.Trim().ToLowerInvariant())
                {
                    case "believe": v = BluffVerdict.Believe; break;
                    case "suspicious": v = BluffVerdict.Suspicious; break;
                    case "reject": v = BluffVerdict.Reject; break;
                    default: return false;
                }
                string line = Regex.Replace(j.line ?? "", @"[\r\n""]+", " ").Trim();
                if (line.Length == 0 || line.Length > 220 || BadLine.IsMatch(line))
                    line = DefaultLine(v);
                result = new BluffResult { Verdict = v, Line = line, Fallback = false, Note = "model" };
                return true;
            }
            catch { return false; }
        }

        /// <summary>Rule-based answer when the model is missing, slow or wrong. Same verdict scale as the model.</summary>
        public static BluffResult Fallback(string excuse, BluffContext ctx, string why)
        {
            string e = (excuse ?? "").Trim();
            BluffVerdict v = Confession.IsMatch(e) || Hostile.IsMatch(e) || e.Length < 2 ? BluffVerdict.Reject
                : ctx.Round == 1 && !e.Contains(" ") ? BluffVerdict.Suspicious : BluffVerdict.Believe;
            return new BluffResult { Verdict = v, Line = DefaultLine(v), Fallback = true, Note = why };
        }

        static string DefaultLine(BluffVerdict v) => v switch
        {
            BluffVerdict.Believe => "Ah. Mrs. Hale never tells me anything. Go on then, and keep it quiet.",
            BluffVerdict.Suspicious => "Is that so? And who sent you wandering about at this hour?",
            _ => "Nice try. Stop right there!",
        };

        UnityWebRequest Post(string json, int timeout)
        {
            var req = new UnityWebRequest(Settings.endpoint, "POST")
            {
                uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json)),
                downloadHandler = new DownloadHandlerBuffer(),
                timeout = Mathf.Max(1, timeout),
            };
            req.SetRequestHeader("Content-Type", "application/json");
            return req;
        }

        void Log(long ms, string verdict, bool fallback, string note, int chars)
        {
            try { File.AppendAllText(logPath, $"{DateTime.UtcNow:o},{ms},{verdict},{fallback},{(note ?? "").Replace(',', ';')},{chars},{Settings.model}\n"); }
            catch (Exception e) { Debug.LogWarning("[Bluff] log failed: " + e.Message); }
        }

        static bool MentionsStaff(string excuse)
        {
            string e = (excuse ?? "").ToLowerInvariant();
            foreach (var w in StaffWords) if (e.Contains(w)) return true;
            return false;
        }

        static string Clean(string s) => Regex.Replace(s ?? "", "[\\r\\n\"\\\\]+", " ").Trim();

        static string Join(string a, string b) => string.IsNullOrEmpty(a) ? b : a + "+" + b;

        static string Json(string s)
        {
            var sb = new StringBuilder("\"");
            foreach (char c in s)
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': break;
                    case '\t': sb.Append("\\t"); break;
                    default: if (c < 32) sb.Append($"\\u{(int)c:x4}"); else sb.Append(c); break;
                }
            return sb.Append('"').ToString();
        }
    }
}
