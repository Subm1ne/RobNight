// AI-assisted: written with Claude (Anthropic) for Castamere Games, Dec 2026. Reviewed and play-tested in Unity.
// All screens, built in code: main menu (how to play, credits), HUD, pause, bluff dialogue, end screen.
using System.Collections.Generic;
using PrimeTween;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace RobNight
{
    public class GameUI : MonoBehaviour
    {
        public PlayerInteractor Interactor;

        static readonly Color Ink = new(0.93f, 0.89f, 0.8f), Gold = new(0.86f, 0.68f, 0.36f), Dim = new(0.65f, 0.62f, 0.56f),
                              Panel = new(0.03f, 0.03f, 0.05f, 0.82f), Danger = new(0.92f, 0.22f, 0.16f);
        Font font;
        RectTransform root, menu, menuMain, howTo, credits, hud, pause, end, bluff;
        Text clockText, lootText, eyeText, promptText, toastText, subtitle, hintText, endTitle, endBody;
        Text bluffGuard, bluffLine, bluffStatus; InputField bluffInput; Image bluffTimer, holdFill, eyeBar;
        Image fade;
        float toastUntil, hintUntil;
        readonly Queue<string> toasts = new();

        void Awake()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (!FindAnyObjectByType<EventSystem>())
            {
                var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                es.transform.SetParent(transform);
            }
            var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform);
            var canvas = canvasGo.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 10;
            var scaler = canvasGo.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = 0.5f;
            root = (RectTransform)canvasGo.transform;
            BuildMenu(); BuildHud(); BuildPause(); BuildEnd(); BuildBluff();
            fade = Img(root, "Fade", Color.black); Stretch(fade.rectTransform); fade.raycastTarget = false;
        }

        void Start()
        {
            var gm = GameManager.I;
            gm.StateChanged += OnState; gm.Toast += t => toasts.Enqueue(t);
            OnState(gm.State);
            Tween.Alpha(fade, 1f, 0f, 1.6f, useUnscaledTime: true);
        }

        void OnState(GameState s)
        {
            menu.gameObject.SetActive(s == GameState.Menu);
            hud.gameObject.SetActive(s == GameState.Playing || s == GameState.Bluff || s == GameState.Paused);
            pause.gameObject.SetActive(s == GameState.Paused);
            end.gameObject.SetActive(s == GameState.Ended);
            if (s == GameState.Menu) ShowMenuPage(menuMain);
            if (s == GameState.Playing && hintUntil == 0f)
            {
                hintUntil = Time.time + 18f;
                toasts.Enqueue("Get inside. Steal at least " + GameManager.I.Quota + " valuables and climb back over the garden wall before dawn.");
            }
            if (s == GameState.Ended) FillEnd();
        }

        void Update()
        {
            var gm = GameManager.I; if (gm == null) return;
            if (gm.State == GameState.Paused && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) gm.TogglePause();
            if (!hud.gameObject.activeSelf) return;

            clockText.text = gm.Clock + (gm.TimeLeft < 60f ? "   DAWN IS COMING" : "");
            clockText.color = gm.TimeLeft < 60f ? Danger : Ink;
            lootText.text = $"Loot  {gm.Stolen}/{gm.TotalValuables}   (need {gm.Quota})      ${gm.LootValue:N0}";

            float sus = 0f; bool chase = false;
            foreach (var g in GuardAI.All) { sus = Mathf.Max(sus, g.Suspicion); chase |= g.State == GuardState.Chase; }
            string eye = chase ? "SPOTTED" : gm.Alarm ? "ALARM" : sus > 0.3f ? "SUSPICIOUS" : sus > 0.02f ? "NOTICED" : "HIDDEN";
            eyeText.text = eye; eyeText.color = chase || gm.Alarm ? Danger : sus > 0.3f ? Gold : Dim;
            eyeBar.fillAmount = chase ? 1f : sus; eyeBar.color = eyeText.color;

            var it = Interactor ? Interactor.Current : null;
            promptText.text = it ? it.Prompt : "";
            promptText.color = it && !it.CanInteract ? Dim : Ink;
            holdFill.transform.parent.gameObject.SetActive(it && it.CanInteract);
            holdFill.fillAmount = Interactor ? Interactor.Progress : 0f;

            if (Time.unscaledTime > toastUntil)
            {
                if (toasts.Count > 0) { toastText.text = toasts.Dequeue(); toastUntil = Time.unscaledTime + 3.2f; Tween.Alpha(toastText, 0f, 1f, 0.25f, useUnscaledTime: true); }
                else toastText.text = "";
            }
            hintText.gameObject.SetActive(Time.time < hintUntil || (Keyboard.current != null && Keyboard.current.tabKey.isPressed));
        }

        // ---------------------------------------------------------------- menu
        void BuildMenu()
        {
            menu = Rect(root, "Menu"); Stretch(menu);
            var shade = Img(menu, "Shade", new Color(0, 0, 0, 0.35f)); Stretch(shade.rectTransform);
            menuMain = Rect(menu, "Main"); Stretch(menuMain);
            var title = Label(menuMain, "ROB NIGHT", 120, Gold, TextAnchor.MiddleLeft); Place(title.rectTransform, new Vector2(0.07f, 0.62f), new Vector2(1100, 160));
            title.fontStyle = FontStyle.Bold;
            var sub = Label(menuMain, "One night. One mansion. Every guard awake.", 34, Ink, TextAnchor.MiddleLeft); Place(sub.rectTransform, new Vector2(0.07f, 0.535f), new Vector2(1100, 60));
            float y = 0.42f;
            Button(menuMain, "Begin the heist", new Vector2(0.07f, y), () => GameManager.I.StartRun());
            Button(menuMain, "How to play", new Vector2(0.07f, y -= 0.075f), () => ShowMenuPage(howTo));
            Button(menuMain, "Credits", new Vector2(0.07f, y -= 0.075f), () => ShowMenuPage(credits));
            Button(menuMain, "Quit", new Vector2(0.07f, y -= 0.075f), () => GameManager.I.Quit());
            var foot = Label(menuMain, "Castamere Games  -  Game Studio: AI in Game Development, 2026", 22, Dim, TextAnchor.MiddleLeft);
            Place(foot.rectTransform, new Vector2(0.07f, 0.06f), new Vector2(1200, 40));

            howTo = Page(menu, "How to play",
                "GOAL\nSneak into the Ashcombe mansion, steal at least 5 of the 8 valuables and climb back over the garden wall before dawn (05:00).\n\n" +
                "CONTROLS\nW A S D  move          Mouse  look\nShift  run (loud: guards hear it)\nC  crouch toggle  /  Ctrl  hold   (quiet, harder to see)\n" +
                "E  hold to steal or climb          Tab  show controls          Esc  pause\n\n" +
                "GUARDS\nThe eye at the top shows how suspicious the guards are. Cameras sweep with a light cone: stay out of it or the alarm goes off.\n\n" +
                "WHO'S THERE?\nWhen a guard is sure he saw someone, he calls out once. Type an excuse and press Enter. " +
                "A local AI model plays the guard and decides if he believes you: a good lie sends him back to his rounds, a bad one starts a chase.");
            credits = Page(menu, "Credits",
                "Castamere Games  -  design, code, level\nBuilt with Unity 6 (URP), Blender, ProBuilder, AI Navigation, PrimeTween.\n\n" +
                "AI model: Qwen2.5 3B (Alibaba Qwen team, Qwen Research License) run locally with Ollama.\n\n" +
                "Furniture, props and textures: Poly Haven (CC0)  -  polyhaven.com\n" +
                "Guard character: Casino FREE Low Poly Asset Pack by ithappy (Unity Asset Store, Standard EULA)\n" +
                "Guard animations: Apocalypse FREE Low Poly Asset Pack by ithappy (Unity Asset Store, Standard EULA)\n\n" +
                "Code and mansion modelling written with AI assistance (Claude, Anthropic); see the project report and prompt log.");
        }

        RectTransform Page(RectTransform parent, string heading, string body)
        {
            var p = Rect(parent, heading); Stretch(p);
            var box = Img(p, "Box", Panel); Place(box.rectTransform, new Vector2(0.5f, 0.52f), new Vector2(1300, 760));
            var h = Label(box.rectTransform, heading.ToUpperInvariant(), 52, Gold, TextAnchor.UpperLeft); Inset(h.rectTransform, 60, 40, 60, 640);
            var b = Label(box.rectTransform, body, 28, Ink, TextAnchor.UpperLeft); Inset(b.rectTransform, 60, 130, 60, 40);
            Button(p, "Back", new Vector2(0.5f - 0.17f, 0.1f), () => ShowMenuPage(menuMain));
            return p;
        }

        void ShowMenuPage(RectTransform page)
        {
            menuMain.gameObject.SetActive(page == menuMain); howTo.gameObject.SetActive(page == howTo); credits.gameObject.SetActive(page == credits);
        }

        // ---------------------------------------------------------------- HUD
        void BuildHud()
        {
            hud = Rect(root, "HUD"); Stretch(hud);
            clockText = Label(hud, "23:00", 40, Ink, TextAnchor.UpperLeft); Corner(clockText.rectTransform, new Vector2(0, 1), new Vector2(40, -30), new Vector2(700, 60));
            lootText = Label(hud, "", 28, Gold, TextAnchor.UpperLeft); Corner(lootText.rectTransform, new Vector2(0, 1), new Vector2(40, -82), new Vector2(900, 44));

            eyeText = Label(hud, "HIDDEN", 30, Dim, TextAnchor.MiddleCenter); Corner(eyeText.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -38), new Vector2(400, 44));
            var barBg = Img(hud, "EyeBg", new Color(1, 1, 1, 0.12f)); Corner(barBg.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -72), new Vector2(280, 6));
            eyeBar = Img(barBg.rectTransform, "Eye", Dim); Stretch(eyeBar.rectTransform); eyeBar.type = Image.Type.Filled; eyeBar.fillMethod = Image.FillMethod.Horizontal; eyeBar.sprite = WhiteSprite();

            var dot = Img(hud, "Crosshair", new Color(1, 1, 1, 0.55f)); Corner(dot.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(5, 5));
            promptText = Label(hud, "", 30, Ink, TextAnchor.MiddleCenter); Corner(promptText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -90), new Vector2(1400, 50));
            var holdBg = Img(hud, "HoldBg", new Color(1, 1, 1, 0.15f)); Corner(holdBg.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -128), new Vector2(360, 8));
            holdFill = Img(holdBg.rectTransform, "Hold", Gold); Stretch(holdFill.rectTransform); holdFill.type = Image.Type.Filled; holdFill.fillMethod = Image.FillMethod.Horizontal; holdFill.sprite = WhiteSprite();

            toastText = Label(hud, "", 32, Ink, TextAnchor.MiddleCenter); Corner(toastText.rectTransform, new Vector2(0.5f, 0), new Vector2(0, 230), new Vector2(1600, 60));
            toastText.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(2, -2);
            hintText = Label(hud, "WASD move    Mouse look    Shift run (loud)    C / Ctrl crouch    E hold: steal / climb    Tab controls    Esc pause",
                24, Dim, TextAnchor.LowerLeft);
            Corner(hintText.rectTransform, new Vector2(0, 0), new Vector2(40, 34), new Vector2(1800, 40));
        }

        // ---------------------------------------------------------------- pause and end
        void BuildPause()
        {
            pause = Rect(root, "Pause"); Stretch(pause);
            var shade = Img(pause, "Shade", new Color(0, 0, 0, 0.6f)); Stretch(shade.rectTransform);
            var t = Label(pause, "PAUSED", 90, Gold, TextAnchor.MiddleCenter); Place(t.rectTransform, new Vector2(0.5f, 0.68f), new Vector2(900, 130));
            Button(pause, "Resume", new Vector2(0.5f - 0.085f, 0.5f), () => GameManager.I.TogglePause());
            Button(pause, "Restart the night", new Vector2(0.5f - 0.085f, 0.425f), () => GameManager.I.Restart());
            Button(pause, "Main menu", new Vector2(0.5f - 0.085f, 0.35f), () => GameManager.I.BackToMenu());
            Button(pause, "Quit", new Vector2(0.5f - 0.085f, 0.275f), () => GameManager.I.Quit());
        }

        void BuildEnd()
        {
            end = Rect(root, "End"); Stretch(end);
            var shade = Img(end, "Shade", new Color(0, 0, 0, 0.72f)); Stretch(shade.rectTransform);
            endTitle = Label(end, "", 110, Gold, TextAnchor.MiddleCenter); Place(endTitle.rectTransform, new Vector2(0.5f, 0.7f), new Vector2(1600, 150));
            endBody = Label(end, "", 32, Ink, TextAnchor.UpperCenter); Place(endBody.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(1400, 260));
            Button(end, "Play again", new Vector2(0.5f - 0.085f, 0.3f), () => GameManager.I.Restart());
            Button(end, "Main menu", new Vector2(0.5f - 0.085f, 0.225f), () => GameManager.I.BackToMenu());
            Button(end, "Quit", new Vector2(0.5f - 0.085f, 0.15f), () => GameManager.I.Quit());
        }

        void FillEnd()
        {
            var gm = GameManager.I;
            int m = Mathf.FloorToInt(gm.Elapsed / 60f), s = Mathf.FloorToInt(gm.Elapsed % 60f);
            string stats = $"Valuables  {gm.Stolen} / {gm.TotalValuables}        Haul  ${gm.LootValue:N0}        Time  {m}:{s:00}\nBluffs that worked  {gm.BluffsWon}        Bluffs that failed  {gm.BluffsLost}";
            switch (gm.Reason)
            {
                case EndReason.Escaped:
                    endTitle.text = gm.Stolen == gm.TotalValuables ? "A PERFECT NIGHT" : "YOU GOT AWAY"; endTitle.color = Gold;
                    endBody.text = "Over the wall and into the dark before anyone noticed.\n\n" + stats; break;
                case EndReason.Caught:
                    endTitle.text = "CAUGHT"; endTitle.color = Danger;
                    endBody.text = $"{gm.CaughtBy} grabbed you by the collar.\n\n" + stats; break;
                default:
                    endTitle.text = "DAWN BROKE"; endTitle.color = Danger;
                    endBody.text = "The sun came up and the staff arrived. The heist is over.\n\n" + stats; break;
            }
            Tween.Scale(endTitle.transform, 1.15f, 1f, 0.6f, Ease.OutCubic, useUnscaledTime: true);
        }

        // ---------------------------------------------------------------- bluff dialogue
        void BuildBluff()
        {
            bluff = Rect(root, "Bluff"); Stretch(bluff);
            var shade = Img(bluff, "Shade", new Color(0, 0, 0, 0.35f)); Stretch(shade.rectTransform);
            var box = Img(bluff, "Box", Panel); Corner(box.rectTransform, new Vector2(0.5f, 0), new Vector2(0, 300), new Vector2(1200, 330));
            bluffGuard = Label(box.rectTransform, "", 26, Gold, TextAnchor.UpperLeft); Inset(bluffGuard.rectTransform, 40, 26, 40, 260);
            bluffLine = Label(box.rectTransform, "", 44, Ink, TextAnchor.UpperLeft); Inset(bluffLine.rectTransform, 40, 66, 40, 180);
            var field = Img(box.rectTransform, "Input", new Color(1, 1, 1, 0.08f)); Inset(field.rectTransform, 40, 160, 40, 100);
            var txt = Label(field.rectTransform, "", 32, Ink, TextAnchor.MiddleLeft); Inset(txt.rectTransform, 18, 0, 18, 0); txt.supportRichText = false;
            var ph = Label(field.rectTransform, "Type your excuse and press Enter...", 32, Dim, TextAnchor.MiddleLeft); Inset(ph.rectTransform, 18, 0, 18, 0); ph.fontStyle = FontStyle.Italic;
            bluffInput = field.gameObject.AddComponent<InputField>(); bluffInput.textComponent = txt; bluffInput.placeholder = ph; bluffInput.characterLimit = 120;
            bluffInput.lineType = InputField.LineType.SingleLine;
            bluffInput.onSubmit.AddListener(v => { if (bluffInput.interactable) BluffDirector.I.Submit(v); });
            var tb = Img(box.rectTransform, "TimerBg", new Color(1, 1, 1, 0.1f)); Inset(tb.rectTransform, 40, 250, 40, 72);
            bluffTimer = Img(tb.rectTransform, "Timer", Gold); Stretch(bluffTimer.rectTransform); bluffTimer.type = Image.Type.Filled; bluffTimer.fillMethod = Image.FillMethod.Horizontal; bluffTimer.sprite = WhiteSprite();
            bluffStatus = Label(box.rectTransform, "", 24, Dim, TextAnchor.UpperLeft); Inset(bluffStatus.rectTransform, 40, 274, 40, 16);
            bluff.gameObject.SetActive(false);
        }

        public void ShowBluffPrompt(string guard, string line)
        {
            bluff.gameObject.SetActive(true);
            bluffGuard.text = guard.ToUpperInvariant(); bluffLine.text = line; bluffLine.color = Ink;
            bluffInput.text = ""; bluffInput.interactable = true; bluffStatus.text = "Answer in the dark. Say something he'd believe.";
            bluffTimer.transform.parent.gameObject.SetActive(true);
            EventSystem.current?.SetSelectedGameObject(bluffInput.gameObject); bluffInput.ActivateInputField();
            Tween.Scale(bluff.GetChild(1), 0.92f, 1f, 0.2f, Ease.OutBack, useUnscaledTime: true);
        }

        public void SetBluffTimer(float t01) { bluffTimer.fillAmount = t01; bluffTimer.color = t01 < 0.3f ? Danger : Gold; }

        public void ShowBluffThinking(string answer)
        {
            bluffInput.interactable = false; bluffInput.text = string.IsNullOrWhiteSpace(answer) ? "( silence )" : answer;
            bluffTimer.transform.parent.gameObject.SetActive(false);
            bluffStatus.text = "The guard squints into the dark...";
        }

        public void ShowBluffReply(string guard, BluffResult r)
        {
            bluffLine.text = "\"" + r.Line + "\"";
            bluffLine.color = r.Verdict == BluffVerdict.Believe ? Gold : r.Verdict == BluffVerdict.Suspicious ? Ink : Danger;
            string what = r.Verdict == BluffVerdict.Believe ? "He believes you." : r.Verdict == BluffVerdict.Suspicious ? "He is not convinced. He will keep an eye out." : "He doesn't buy it. RUN!";
            bluffStatus.text = what + (r.Fallback ? "   (offline guard)" : "");
        }

        public void HideBluff() => bluff.gameObject.SetActive(false);

        // ---------------------------------------------------------------- tiny UI kit
        static Sprite white;
        static Sprite WhiteSprite()
        {
            if (white) return white;
            var tex = Texture2D.whiteTexture;
            return white = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
        }

        static RectTransform Rect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(parent, false); return (RectTransform)go.transform;
        }

        static Image Img(Transform parent, string name, Color c)
        {
            var r = Rect(parent, name); var i = r.gameObject.AddComponent<Image>(); i.color = c; return i;
        }

        Text Label(Transform parent, string text, int size, Color c, TextAnchor align)
        {
            var r = Rect(parent, "Text"); var t = r.gameObject.AddComponent<Text>();
            t.font = font; t.text = text; t.fontSize = size; t.color = c; t.alignment = align; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow; t.lineSpacing = 1.1f;
            return t;
        }

        void Button(Transform parent, string text, Vector2 anchor, UnityEngine.Events.UnityAction onClick)
        {
            var bg = Img(parent, "Button", new Color(1, 1, 1, 0f));
            var r = bg.rectTransform; r.anchorMin = r.anchorMax = anchor; r.pivot = new Vector2(0, 0.5f); r.sizeDelta = new Vector2(560, 62);
            var b = bg.gameObject.AddComponent<Button>();
            var colors = b.colors; colors.normalColor = new Color(1, 1, 1, 0f); colors.highlightedColor = new Color(0.86f, 0.68f, 0.36f, 0.22f);
            colors.pressedColor = new Color(0.86f, 0.68f, 0.36f, 0.4f); colors.selectedColor = colors.normalColor; b.colors = colors;
            b.onClick.AddListener(onClick);
            var t = Label(r, text, 38, Ink, TextAnchor.MiddleLeft); Inset(t.rectTransform, 22, 0, 10, 0);
        }

        static void Stretch(RectTransform r) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; }
        static void Place(RectTransform r, Vector2 anchor, Vector2 size) { r.anchorMin = r.anchorMax = anchor; r.pivot = new Vector2(anchor.x < 0.3f ? 0 : 0.5f, 0.5f); r.sizeDelta = size; r.anchoredPosition = Vector2.zero; }
        static void Corner(RectTransform r, Vector2 anchor, Vector2 pos, Vector2 size) { r.anchorMin = r.anchorMax = r.pivot = anchor; r.anchoredPosition = pos; r.sizeDelta = size; }
        static void Inset(RectTransform r, float l, float t, float rr, float b) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = new Vector2(l, b); r.offsetMax = new Vector2(-rr, -t); }
    }
}
