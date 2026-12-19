// AI-assisted: written with Claude (Anthropic) for Castamere Games, Dec 2026. Reviewed and play-tested in Unity.
// Runs one "Who's there?" exchange: freezes the game, asks the player for an excuse (12 s to answer),
// sends it to BluffService, shows the guard's reply, then hands the verdict back to the guard.
using System.Collections;
using UnityEngine;

namespace RobNight
{
    public class BluffDirector : MonoBehaviour
    {
        public static BluffDirector I { get; private set; }
        public float AnswerSeconds = 12f;
        public BluffService Service;
        public GameUI UI;

        GuardAI guard;
        bool submitted;
        string answer;

        void Awake() { I = this; }

        public void Open(GuardAI g)
        {
            if (guard != null) return;
            guard = g; submitted = false; answer = "";
            GameManager.I.BeginBluff();
            StartCoroutine(Run());
        }

        public void Submit(string text) { if (!submitted) { answer = text; submitted = true; } }

        IEnumerator Run()
        {
            var gm = GameManager.I;
            UI.ShowBluffPrompt(guard.GuardName, "Who's there?!");
            float t = AnswerSeconds;
            while (!submitted && t > 0f) { t -= Time.unscaledDeltaTime; UI.SetBluffTimer(t / AnswerSeconds); yield return null; }
            if (!submitted) answer = "";
            UI.ShowBluffThinking(answer);

            var ctx = new BluffContext { GuardName = guard.GuardName, Room = RoomOf(gm.Player.transform.position), Clock = gm.Clock, ItemsCarried = gm.Stolen, Alarm = gm.Alarm };
            BluffResult result = default; bool done = false;
            yield return Service.Judge(answer, ctx, r => { result = r; done = true; });
            if (!done) result = BluffService.Fallback(answer, ctx, "no result");

            UI.ShowBluffReply(guard.GuardName, result);
            yield return new WaitForSecondsRealtime(2.6f);
            UI.HideBluff();
            var g = guard; guard = null;
            gm.EndBluff();
            g.ResolveBluff(result.Verdict);
        }

        /// <summary>Nearest room anchor on the same storey, as a readable name ("Master Bedroom", "garden").</summary>
        public static string RoomOf(Vector3 p)
        {
            string best = "garden"; float bd = 7.5f * 7.5f;
            foreach (var t in RoomAnchors())
            {
                if (Mathf.Abs(t.position.y - p.y) > 2f) continue;
                var d = t.position - p; d.y = 0; float sq = d.sqrMagnitude;
                if (sq < bd) { bd = sq; best = Pretty(t.name.Substring("Anchor_Room_".Length)); }
            }
            return best;
        }

        static Transform[] anchors;
        static Transform[] RoomAnchors()
        {
            if (anchors != null && anchors.Length > 0 && anchors[0]) return anchors;
            var list = new System.Collections.Generic.List<Transform>();
            foreach (var t in FindObjectsByType<Transform>()) if (t.name.StartsWith("Anchor_Room_")) list.Add(t);
            return anchors = list.ToArray();
        }

        static string Pretty(string s)
        {
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < s.Length; i++) { if (i > 0 && char.IsUpper(s[i])) sb.Append(' '); sb.Append(s[i]); }
            return sb.ToString().ToLowerInvariant();
        }
    }
}
