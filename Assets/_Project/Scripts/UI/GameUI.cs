// AI-assisted: written with Claude (Anthropic) for Castamere Games, Dec 2026. Reviewed and play-tested in Unity.
// All screens, built in code: main menu (how to play, settings, credits), HUD, pause, bluff dialogue, end screen.
// Victorian look: Old Standard TT and IM FELL English SC (both SIL OFL), parchment ink, gold hairlines and diamonds.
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

        public static readonly Color Ink = new(0.93f, 0.88f, 0.77f), Gold = new(0.84f, 0.67f, 0.38f), Dim = new(0.6f, 0.56f, 0.49f),
                                     Panel = new(0.035f, 0.03f, 0.028f, 0.9f), Danger = new(0.86f, 0.2f, 0.14f);

        static Font body, title, italic;
        static readonly System.Globalization.CultureInfo IC = System.Globalization.CultureInfo.InvariantCulture;
        public static Font BodyFont => body ??= Load("OldStandard-Regular");
        public static Font TitleFont => title ??= Load("IMFeENsc28P");
        public static Font ItalicFont => italic ??= Load("OldStandard-Italic");
        static Font Load(string n) { var f = Resources.Load<Font>("Fonts/" + n); return f ? f : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); }

        RectTransform root, menu, menuMain, howTo, credits, settings, hud, pause, pauseMain, end, bluff;
        Text clockText, lootText, eyeText, promptText, toastText, hintText, endTitle, endBody, menuDifficulty;
        RectTransform keyCap;
        Text bluffGuard, bluffLine, bluffStatus; InputField bluffInput; Image bluffTimer, holdFill, eyeBar;
        Image fade;
        RectTransform settingsReturn;
        float toastUntil, hintUntil;
        readonly Queue<string> toasts = new();

        void Awake()
        {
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
            BuildMenu(); BuildHud(); BuildPause(); BuildEnd(); BuildBluff(); BuildSettings();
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
            hud.gameObject.SetActive(s == GameState.Playing || s == GameState.Bluff);
            pause.gameObject.SetActive(s == GameState.Paused);
            end.gameObject.SetActive(s == GameState.Ended);
            settings.gameObject.SetActive(false);
            if (s == GameState.Menu) ShowMenuPage(menuMain);
            if (s == GameState.Paused) { pauseMain.gameObject.SetActive(true); Reveal(pauseMain); }
            if (s == GameState.Playing && hintUntil == 0f)
            {
                hintUntil = Time.time + 20f;
                toasts.Enqueue("Get inside. Steal at least " + GameManager.I.Quota + " valuables and climb back over the garden wall before dawn.");
            }
            if (s == GameState.Ended) FillEnd();
        }

        void Update()
        {
            var gm = GameManager.I; if (gm == null) return;
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                if (settings.gameObject.activeSelf) CloseSettings();
                else if (gm.State == GameState.Paused) gm.TogglePause();
                else if (gm.State == GameState.Menu && !menuMain.gameObject.activeSelf) ShowMenuPage(menuMain);
            }
            if (menuDifficulty) menuDifficulty.text = "Difficulty:  " + GameSettings.Difficulty;
            if (!hud.gameObject.activeSelf) return;

            clockText.text = gm.Clock + (gm.TimeLeft < 60f ? "    dawn is coming" : "");
            clockText.color = gm.TimeLeft < 60f ? Danger : Ink;
            lootText.text = $"Valuables  {gm.Stolen} / {gm.TotalValuables}   ·   need {gm.Quota}   ·   ${gm.LootValue:N0}";

            float sus = 0f; bool chase = false;
            foreach (var g in GuardAI.All) { if (g.State == GuardState.Down) continue; sus = Mathf.Max(sus, g.Suspicion); chase |= g.State == GuardState.Chase; }
            string eye = chase ? "SPOTTED" : gm.Alarm ? $"ALARM  ·  hide {Mathf.CeilToInt(gm.AlarmLeft)}s" : sus > 0.3f ? "SUSPICIOUS" : sus > 0.02f ? "NOTICED" : "UNSEEN";
            eyeText.text = eye; eyeText.color = chase || gm.Alarm ? Danger : sus > 0.3f ? Gold : Dim;
            eyeBar.fillAmount = chase ? 1f : sus; eyeBar.color = eyeText.color;

            var it = Interactor ? Interactor.Current : null;
            // "Hold E  -  take the vase" becomes a gold key cap with "E" plus "HOLD  ·  take the vase"
            string raw = it ? it.Prompt : "";
            bool hold = raw.StartsWith("Hold E"); string body = System.Text.RegularExpressions.Regex.Replace(raw, @"^(Hold )?E\s+-\s+", "");
            promptText.text = body.Length > 0 ? (hold ? "<size=20><color=#D6AB61>HOLD</color></size>   " : "") + char.ToUpper(body[0]) + body.Substring(1) : "";
            promptText.color = it && !it.CanInteract ? Dim : Ink;
            keyCap.gameObject.SetActive(body.Length > 0 && raw != body);
            if (keyCap.gameObject.activeSelf) keyCap.anchoredPosition = new Vector2(-promptText.preferredWidth * 0.5f - 40f, -90f);
            holdFill.transform.parent.gameObject.SetActive(it && it.CanInteract);
            holdFill.fillAmount = Interactor ? Interactor.Progress : 0f;

            if (Time.unscaledTime > toastUntil)
            {
                if (toasts.Count > 0) { toastText.text = toasts.Dequeue(); toastUntil = Time.unscaledTime + 3.4f; Tween.Alpha(toastText, 0f, 1f, 0.3f, useUnscaledTime: true); }
                else toastText.text = "";
            }
            hintText.gameObject.SetActive(Time.time < hintUntil || (Keyboard.current != null && Keyboard.current.tabKey.isPressed));
        }

        // ---------------------------------------------------------------- menu
        void BuildMenu()
        {
            menu = Rect(root, "Menu"); Stretch(menu);
            var shade = Img(menu, "Shade", Color.white); Stretch(shade.rectTransform); shade.sprite = Ramp(); shade.color = new Color(0, 0, 0, 0.92f);
            menuMain = Rect(menu, "Main"); Stretch(menuMain);

            var t = Label(menuMain, "Rob Night", 168, Gold, TextAnchor.LowerLeft, TitleFont); Corner(t.rectTransform, new Vector2(0, 0.5f), new Vector2(150, 285), new Vector2(1100, 200));
            t.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(3, -3);
            Rule(menuMain, new Vector2(0, 0.5f), new Vector2(158, 178), 520);
            var sub = Label(menuMain, "One night. One mansion. Every guard awake.", 32, Ink, TextAnchor.UpperLeft, ItalicFont);
            Corner(sub.rectTransform, new Vector2(0, 0.5f), new Vector2(154, 150), new Vector2(1100, 50));

            float y = 40f;
            MenuItem(menuMain, "Begin the heist", new Vector2(150, y), () => GameManager.I.StartRun());
            MenuItem(menuMain, "How to play", new Vector2(150, y -= 74), () => ShowMenuPage(howTo));
            MenuItem(menuMain, "Settings", new Vector2(150, y -= 74), () => OpenSettings(menuMain));
            MenuItem(menuMain, "Credits", new Vector2(150, y -= 74), () => ShowMenuPage(credits));
            MenuItem(menuMain, "Quit", new Vector2(150, y -= 74), () => GameManager.I.Quit());
            menuDifficulty = Label(menuMain, "", 24, Dim, TextAnchor.UpperLeft, ItalicFont); Corner(menuDifficulty.rectTransform, new Vector2(0, 0.5f), new Vector2(176, y - 70), new Vector2(600, 36));

            var foot = Label(menuMain, "Castamere Games   ·   Game Studio: AI in Game Development, 2026", 21, Dim, TextAnchor.LowerLeft);
            Corner(foot.rectTransform, new Vector2(0, 0), new Vector2(154, 50), new Vector2(1200, 34));

            howTo = Page(menu, "How to play",
                "<color=#D6AB61>THE JOB</color>\nSneak into the Ashcombe mansion, steal at least 5 of the 8 valuables and climb back over the back-garden wall before dawn (05:00). " +
                "There are four on each floor.\n\n" +
                "<color=#D6AB61>CONTROLS</color>\nWASD move  ·  Mouse look  ·  Shift run (loud)  ·  Space jump  ·  C crouch toggle, Ctrl hold\n" +
                "E hold: steal, climb, hide, leave a hiding place  ·  Left mouse: silenced pistol (8 per magazine)  ·  Right mouse aim  ·  R reload\n" +
                "Q listen: see guards through walls for a few seconds  ·  Tab controls  ·  Esc pause\n\n" +
                "<color=#D6AB61>HOW GUARDS SEE YOU</color>\nA ring over a guard fills as he grows suspicious: white ? he heard something, amber ? he is coming to look, red ! he has seen you. " +
                "Light matters: the meter at the bottom left says how lit you are. In shadow and crouched, guards must be close to notice you. " +
                "Running is loud. Cameras sweep a cone of light; a full ring sounds the alarm. Slip past when the cone turns away, or shoot the camera to break it. An alarm sends every guard to where you were seen: hide until it dies down. A guard who finds a body raises it too.\n\n" +
                "<color=#D6AB61>WAYS IN</color>\nPick the lock of the back or front door (press E, then E again each time the pick is in the gold notch; a miss scrapes loudly), climb through the kitchen window, or go up the drainpipe to the balcony. " +
                "Hide in wardrobes, cabinets and behind curtains, or crouch in the bushes outside.\n\n" +
                "<color=#D6AB61>WHO'S THERE?</color>\nWhen a guard is sure he saw someone he calls out. Type an excuse and press Enter. " +
                "A local AI model plays the guard and decides if he believes you: a good lie sends him back to his rounds, a bad one starts a chase.", 25);
            credits = Page(menu, "Credits",
                "<color=#D6AB61>CASTAMERE GAMES</color>\nMuhammed  -  design, code, level, mansion modelling\n" +
                "Built with Unity 6 (URP), Blender, AI Navigation, PrimeTween.\n\n" +
                "<color=#D6AB61>AI</color>\nGuard bluff model: Qwen2.5 3B (Alibaba Qwen team, Qwen Research License) run locally with Ollama.\n" +
                "Code and mansion modelling written with AI assistance (Claude, Anthropic); see the project report and prompt log.\n\n" +
                "<color=#D6AB61>ART</color>\nFurniture, props and textures: Poly Haven (CC0), polyhaven.com\n" +
                "Guards: Bodyguards and Police officer models; guard animations: Apocalypse FREE by ithappy\n" +
                "Trees: Big Oak Tree FREE (ALP) and European Forests - Realistic Trees; pistol: SSG226 by Poly Bebop (all Unity Asset Store EULA)\nFirst-person arms: X Bot with the Pistol Idle animation from Mixamo (Adobe, Mixamo terms)\n" +
                "Fonts: Old Standard TT (Alexey Kryukov) and IM FELL English SC (Igino Marini), SIL Open Font License\n\n" +
                "<color=#D6AB61>SOUND AND MUSIC</color> (free packs, Unity Asset Store EULA)\n" +
                "Atmospheric Horror Music by Evan Moxie Kitchener  ·  Dynamic Music  ·  Horror Music Free Starter Kit  ·  Ultimate Horror Collection  ·  " +
                "Arya of Terror Noir Mystery Stingers  ·  SOUNDS4U Footsteps  ·  The Sound Guild Footsteps Vol. 02  ·  Footsteps Small Sound Pack  ·  " +
                "44.1 General Library  ·  FREE SOUND PACK  ·  Shapeforms Audio  ·  Basic RPG Sounds  ·  Small Sound Kit  ·  Doors Small Sound Pack  ·  " +
                "Western Demo Audio  ·  Soundbits Free SFX  ·  Zombie Sound Pack  ·  Free UI Click Sound Pack", 24);
        }

        RectTransform Page(RectTransform parent, string heading, string bodyText, int size)
        {
            var p = Rect(parent, heading); Stretch(p);
            var box = Frame(p, new Vector2(0.5f, 0.53f), new Vector2(1440, 820));
            var h = Label(box, heading, 62, Gold, TextAnchor.UpperLeft, TitleFont); Inset(h.rectTransform, 70, 44, 70, 700);
            Rule(box, new Vector2(0, 1), new Vector2(72, -122), 300);
            var b = Label(box, bodyText, size, Ink, TextAnchor.UpperLeft); Inset(b.rectTransform, 70, 150, 70, 40); b.supportRichText = true; b.lineSpacing = 1.15f;
            MenuItem(p, "Back", new Vector2(0, 0), () => ShowMenuPage(menuMain), new Vector2(0.5f, 0.05f), centered: true);
            return p;
        }

        void ShowMenuPage(RectTransform page)
        {
            menuMain.gameObject.SetActive(page == menuMain); howTo.gameObject.SetActive(page == howTo); credits.gameObject.SetActive(page == credits);
            Reveal(page);
        }

        // ---------------------------------------------------------------- settings
        void BuildSettings()
        {
            settings = Rect(root, "Settings"); Stretch(settings);
            var shade = Img(settings, "Shade", new Color(0, 0, 0, 0.55f)); Stretch(shade.rectTransform);
            var box = Frame(settings, new Vector2(0.5f, 0.53f), new Vector2(1100, 860));
            var h = Label(box, "Settings", 62, Gold, TextAnchor.UpperLeft, TitleFont); Inset(h.rectTransform, 70, 44, 70, 740);
            Rule(box, new Vector2(0, 1), new Vector2(72, -122), 300);

            float y = -170f;
            Selector(box, "Difficulty", ref y, new[] { "Easy", "Normal", "Hard" }, () => (int)GameSettings.Difficulty, v => GameSettings.Difficulty = (Difficulty)v,
                "Easy: guards see less and notice slower.  Hard: the opposite.");
            Selector(box, "Graphics quality", ref y, GameSettings.QualityNames, () => GameSettings.Quality, v => GameSettings.Quality = v, "Low turns off ambient occlusion and lowers resolution scale.");
            Selector(box, "Anti-aliasing", ref y, GameSettings.AANames, () => GameSettings.AntiAliasing, v => GameSettings.AntiAliasing = v, "Smooths jagged edges. SMAA is the sharpest and smoothest.");
            Selector(box, "Display", ref y, new[] { "Windowed", "Fullscreen" }, () => GameSettings.Fullscreen ? 1 : 0, v => GameSettings.Fullscreen = v == 1, null);
            var res = GameSettings.Resolutions; var resNames = new string[res.Count];
            for (int i = 0; i < res.Count; i++) resNames[i] = res[i].width + " x " + res[i].height;
            if (resNames.Length > 0)
                Selector(box, "Resolution", ref y, resNames, () =>
                {
                    int i = GameSettings.ResolutionIndex; if (i >= 0 && i < res.Count) return i;
                    for (int k = 0; k < res.Count; k++) if (res[k].width == Screen.width && res[k].height == Screen.height) return k;
                    return res.Count - 1;
                }, v => GameSettings.ResolutionIndex = v, null);
            SliderRow(box, "Brightness", ref y, -1f, 1f, () => GameSettings.Brightness, v => GameSettings.Brightness = v, v => (v >= 0 ? "+" : "") + v.ToString("0.0", IC));
            SliderRow(box, "Field of view", ref y, 60f, 95f, () => GameSettings.Fov, v => GameSettings.Fov = v, v => v.ToString("0"));
            SliderRow(box, "Mouse sensitivity", ref y, 0.3f, 2.5f, () => GameSettings.MouseScale, v => GameSettings.MouseScale = v, v => v.ToString("0.0", IC) + "x");
            SliderRow(box, "Volume", ref y, 0f, 1f, () => GameSettings.Volume, v => GameSettings.Volume = v, v => Mathf.RoundToInt(v * 100) + "%");
            MenuItem(settings, "Back", Vector2.zero, CloseSettings, new Vector2(0.5f, 0.045f), centered: true);
            settings.gameObject.SetActive(false);
        }

        void OpenSettings(RectTransform from)
        {
            settingsReturn = from; from.gameObject.SetActive(false);
            settings.gameObject.SetActive(true); settings.SetAsLastSibling(); fade.transform.SetAsLastSibling(); Reveal(settings);
        }

        void CloseSettings()
        {
            settings.gameObject.SetActive(false);
            if (settingsReturn) { settingsReturn.gameObject.SetActive(true); Reveal(settingsReturn); }
        }

        void Selector(RectTransform box, string name, ref float y, string[] values, System.Func<int> get, System.Action<int> set, string help)
        {
            var row = RowLabel(box, name, y, help);
            var val = Label(row, "", 30, Ink, TextAnchor.MiddleCenter); Corner(val.rectTransform, new Vector2(1, 0.5f), new Vector2(-150, 0), new Vector2(300, 50));
            val.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            void Refresh() => val.text = values[Mathf.Clamp(get(), 0, values.Length - 1)];
            Arrow(row, "<", new Vector2(-320, 0), () => { set((get() - 1 + values.Length) % values.Length); Refresh(); Tween.PunchScale(val.transform, Vector3.one * 0.12f, 0.2f, useUnscaledTime: true); });
            Arrow(row, ">", new Vector2(-10, 0), () => { set((get() + 1) % values.Length); Refresh(); Tween.PunchScale(val.transform, Vector3.one * 0.12f, 0.2f, useUnscaledTime: true); });
            Refresh();
            y -= help != null ? 78f : 60f;
        }

        void SliderRow(RectTransform box, string name, ref float y, float min, float max, System.Func<float> get, System.Action<float> set, System.Func<float, string> fmt)
        {
            var row = RowLabel(box, name, y);
            var val = Label(row, "", 26, Ink, TextAnchor.MiddleRight); Corner(val.rectTransform, new Vector2(1, 0.5f), new Vector2(0, 0), new Vector2(110, 50));
            var sr = Rect(row, "Slider"); Corner(sr, new Vector2(1, 0.5f), new Vector2(-130, 0), new Vector2(330, 30));
            var hit = sr.gameObject.AddComponent<Image>(); hit.color = new Color(0, 0, 0, 0); // whole bar is clickable
            var bg = Img(sr, "Track", new Color(1, 1, 1, 0.14f)); Corner(bg.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(330, 3));
            var fillArea = Rect(sr, "FillArea"); Stretch(fillArea); fillArea.offsetMin = new Vector2(0, 13.5f); fillArea.offsetMax = new Vector2(0, -13.5f);
            var fill = Img(fillArea, "Fill", Gold); Stretch(fill.rectTransform);
            var handleArea = Rect(sr, "HandleArea"); Stretch(handleArea); handleArea.offsetMin = new Vector2(8, 15); handleArea.offsetMax = new Vector2(-8, -15);
            var handle = Img(handleArea, "Handle", Gold); handle.rectTransform.sizeDelta = new Vector2(16, 16); handle.raycastTarget = false; handle.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            var s = sr.gameObject.AddComponent<Slider>(); s.minValue = min; s.maxValue = max; s.fillRect = fill.rectTransform; s.handleRect = handle.rectTransform;
            s.targetGraphic = handle; s.direction = Slider.Direction.LeftToRight;
            s.SetValueWithoutNotify(get()); val.text = fmt(get());
            s.onValueChanged.AddListener(v => { set(v); val.text = fmt(v); });
            y -= 62f;
        }

        RectTransform RowLabel(RectTransform box, string name, float y, string help = null)
        {
            var row = Rect(box, name); row.anchorMin = new Vector2(0, 1); row.anchorMax = new Vector2(1, 1); row.pivot = new Vector2(0.5f, 0.5f);
            row.offsetMin = new Vector2(80, y - 25); row.offsetMax = new Vector2(-80, y + 25);
            var l = Label(row, name, 30, Ink, TextAnchor.MiddleLeft); Corner(l.rectTransform, new Vector2(0, 0.5f), new Vector2(0, help != null ? 8 : 0), new Vector2(420, 40));
            if (help != null) { var hl = Label(row, help, 18, Dim, TextAnchor.UpperLeft, ItalicFont); Corner(hl.rectTransform, new Vector2(0, 0.5f), new Vector2(0, -26), new Vector2(520, 28)); }
            return row;
        }

        void Arrow(RectTransform row, string glyph, Vector2 pos, UnityEngine.Events.UnityAction onClick)
        {
            var bg = Img(row, "Arrow", new Color(1, 1, 1, 0f)); Corner(bg.rectTransform, new Vector2(1, 0.5f), pos, new Vector2(50, 50));
            bg.rectTransform.pivot = new Vector2(1, 0.5f);
            var b = bg.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None; b.onClick.AddListener(onClick);
            var holder = Rect(bg.rectTransform, "Holder"); Stretch(holder);
            var t = Label(holder, glyph, 34, Gold, TextAnchor.MiddleCenter, TitleFont); Stretch(t.rectTransform);
            bg.gameObject.AddComponent<HoverFx>().Init(t, Ink, Gold, false, null);
        }

        // ---------------------------------------------------------------- HUD
        void BuildHud()
        {
            hud = Rect(root, "HUD"); Stretch(hud);
            clockText = Label(hud, "23:00", 46, Ink, TextAnchor.UpperLeft, TitleFont); Corner(clockText.rectTransform, new Vector2(0, 1), new Vector2(40, -26), new Vector2(700, 60));
            clockText.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(2, -2);
            lootText = Label(hud, "", 26, Gold, TextAnchor.UpperLeft); Corner(lootText.rectTransform, new Vector2(0, 1), new Vector2(42, -84), new Vector2(900, 40));
            lootText.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(2, -2);

            eyeText = Label(hud, "UNSEEN", 30, Dim, TextAnchor.MiddleCenter, TitleFont); Corner(eyeText.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -36), new Vector2(400, 44));
            eyeText.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(2, -2);
            var barBg = Img(hud, "EyeBg", new Color(1, 1, 1, 0.12f)); Corner(barBg.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -70), new Vector2(300, 3));
            eyeBar = Img(barBg.rectTransform, "Eye", Dim); Stretch(eyeBar.rectTransform); eyeBar.type = Image.Type.Filled; eyeBar.fillMethod = Image.FillMethod.Horizontal;
            eyeBar.sprite = WhiteSprite();
            Diamond(hud, new Vector2(0.5f, 1), new Vector2(-158, -70), 8, Gold); Diamond(hud, new Vector2(0.5f, 1), new Vector2(158, -70), 8, Gold);

            var dot = Img(hud, "Crosshair", new Color(1, 1, 1, 0.5f)); Corner(dot.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(4, 4));
            promptText = Label(hud, "", 30, Ink, TextAnchor.MiddleCenter); Corner(promptText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -90), new Vector2(1400, 50));
            promptText.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(2, -2);
            var cap = Img(hud, "KeyCap", new Color(0.05f, 0.04f, 0.03f, 0.85f)); keyCap = cap.rectTransform; Corner(keyCap, new Vector2(0.5f, 0.5f), new Vector2(0, -90), new Vector2(44, 44));
            var capEdge = cap.gameObject.AddComponent<Outline>(); capEdge.effectColor = Gold; capEdge.effectDistance = new Vector2(2, -2);
            var capT = Label(keyCap, "E", 28, Gold, TextAnchor.MiddleCenter, TitleFont); Stretch(capT.rectTransform);
            var holdBg = Img(hud, "HoldBg", new Color(1, 1, 1, 0.15f)); Corner(holdBg.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -124), new Vector2(320, 4));
            holdFill = Img(holdBg.rectTransform, "Hold", Gold); Stretch(holdFill.rectTransform); holdFill.type = Image.Type.Filled; holdFill.fillMethod = Image.FillMethod.Horizontal; holdFill.sprite = WhiteSprite();

            toastText = Label(hud, "", 30, Ink, TextAnchor.MiddleCenter, ItalicFont); Corner(toastText.rectTransform, new Vector2(0.5f, 0), new Vector2(0, 230), new Vector2(1600, 60));
            toastText.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(2, -2);
            hintText = Label(hud, "WASD move   ·   Shift run   ·   Space jump   ·   C crouch   ·   E steal / hide / climb   ·   LMB shoot   ·   RMB aim   ·   R reload   ·   Q listen   ·   Tab controls   ·   Esc pause",
                21, Dim, TextAnchor.LowerCenter);
            Corner(hintText.rectTransform, new Vector2(0.5f, 0), new Vector2(0, 22), new Vector2(1500, 34));
        }

        // ---------------------------------------------------------------- pause and end
        void BuildPause()
        {
            pause = Rect(root, "Pause"); Stretch(pause);
            var shade = Img(pause, "Shade", new Color(0, 0, 0, 0.7f)); Stretch(shade.rectTransform);
            pauseMain = Rect(pause, "Main"); Stretch(pauseMain);
            var t = Label(pauseMain, "Paused", 120, Gold, TextAnchor.MiddleCenter, TitleFont); Place(t.rectTransform, new Vector2(0.5f, 0.7f), new Vector2(900, 150));
            Rule(pauseMain, new Vector2(0.5f, 0.62f), new Vector2(-150, 0), 300);
            float y = 0.52f;
            MenuItem(pauseMain, "Resume", Vector2.zero, () => GameManager.I.TogglePause(), new Vector2(0.5f, y), true);
            MenuItem(pauseMain, "Settings", Vector2.zero, () => OpenSettings(pauseMain), new Vector2(0.5f, y -= 0.07f), true);
            MenuItem(pauseMain, "Restart the night", Vector2.zero, () => GameManager.I.Restart(), new Vector2(0.5f, y -= 0.07f), true);
            MenuItem(pauseMain, "Main menu", Vector2.zero, () => GameManager.I.BackToMenu(), new Vector2(0.5f, y -= 0.07f), true);
            MenuItem(pauseMain, "Quit", Vector2.zero, () => GameManager.I.Quit(), new Vector2(0.5f, y -= 0.07f), true);
        }

        void BuildEnd()
        {
            end = Rect(root, "End"); Stretch(end);
            var shade = Img(end, "Shade", new Color(0, 0, 0, 0.78f)); Stretch(shade.rectTransform);
            endTitle = Label(end, "", 140, Gold, TextAnchor.MiddleCenter, TitleFont); Place(endTitle.rectTransform, new Vector2(0.5f, 0.72f), new Vector2(1600, 170));
            Rule(end, new Vector2(0.5f, 0.62f), new Vector2(-200, 0), 400);
            endBody = Label(end, "", 30, Ink, TextAnchor.UpperCenter); Place(endBody.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(1400, 240)); endBody.supportRichText = true;
            MenuItem(end, "Play again", Vector2.zero, () => GameManager.I.Restart(), new Vector2(0.5f, 0.3f), true);
            MenuItem(end, "Main menu", Vector2.zero, () => GameManager.I.BackToMenu(), new Vector2(0.5f, 0.23f), true);
            MenuItem(end, "Quit", Vector2.zero, () => GameManager.I.Quit(), new Vector2(0.5f, 0.16f), true);
        }

        void FillEnd()
        {
            var gm = GameManager.I;
            int m = Mathf.FloorToInt(gm.Elapsed / 60f), s = Mathf.FloorToInt(gm.Elapsed % 60f);
            string stats = $"<color=#D6AB61>Valuables</color>  {gm.Stolen} / {gm.TotalValuables}      <color=#D6AB61>Haul</color>  ${gm.LootValue:N0}      <color=#D6AB61>Time</color>  {m}:{s:00}\n" +
                           $"<color=#D6AB61>Bluffs that worked</color>  {gm.BluffsWon}      <color=#D6AB61>Bluffs that failed</color>  {gm.BluffsLost}      <color=#D6AB61>Guards down</color>  {gm.GuardsDown}";
            switch (gm.Reason)
            {
                case EndReason.Escaped:
                    endTitle.text = gm.Stolen == gm.TotalValuables ? "A Perfect Night" : "You Got Away"; endTitle.color = Gold;
                    endBody.text = "<i>Over the wall and into the dark before anyone noticed.</i>\n\n" + stats; break;
                case EndReason.Caught:
                    endTitle.text = "Caught"; endTitle.color = Danger;
                    endBody.text = $"<i>{gm.CaughtBy} grabbed you by the collar.</i>\n\n" + stats; break;
                default:
                    endTitle.text = "Dawn Broke"; endTitle.color = Danger;
                    endBody.text = "<i>The sun came up and the staff arrived. The heist is over.</i>\n\n" + stats; break;
            }
            Tween.Scale(endTitle.transform, 1.2f, 1f, 0.9f, Ease.OutCubic, useUnscaledTime: true);
            Tween.Alpha(endTitle, 0f, 1f, 0.9f, useUnscaledTime: true);
            Tween.Alpha(endBody, 0f, 1f, 0.8f, startDelay: 0.5f, useUnscaledTime: true);
        }

        // ---------------------------------------------------------------- bluff dialogue
        void BuildBluff()
        {
            bluff = Rect(root, "Bluff"); Stretch(bluff);
            var shade = Img(bluff, "Shade", new Color(0, 0, 0, 0.3f)); Stretch(shade.rectTransform);
            var box = Frame(bluff, new Vector2(0.5f, 0), new Vector2(1200, 340)); box.anchoredPosition = new Vector2(0, 300);
            bluffGuard = Label(box, "", 28, Gold, TextAnchor.UpperLeft, TitleFont); Inset(bluffGuard.rectTransform, 44, 28, 44, 270);
            bluffLine = Label(box, "", 46, Ink, TextAnchor.UpperLeft, ItalicFont); Inset(bluffLine.rectTransform, 44, 70, 44, 180);
            var field = Img(box, "Input", new Color(1, 1, 1, 0.06f)); Inset(field.rectTransform, 44, 160, 44, 104);
            var line = Img(field.rectTransform, "Underline", Gold); line.rectTransform.anchorMin = Vector2.zero; line.rectTransform.anchorMax = new Vector2(1, 0);
            line.rectTransform.pivot = new Vector2(0.5f, 0); line.rectTransform.sizeDelta = new Vector2(0, 2); line.rectTransform.anchoredPosition = Vector2.zero;
            var txt = Label(field.rectTransform, "", 32, Ink, TextAnchor.MiddleLeft); Inset(txt.rectTransform, 18, 0, 18, 0); txt.supportRichText = false;
            var ph = Label(field.rectTransform, "Type your excuse and press Enter...", 32, Dim, TextAnchor.MiddleLeft, ItalicFont); Inset(ph.rectTransform, 18, 0, 18, 0);
            bluffInput = field.gameObject.AddComponent<InputField>(); bluffInput.textComponent = txt; bluffInput.placeholder = ph; bluffInput.characterLimit = 120;
            bluffInput.lineType = InputField.LineType.SingleLine; bluffInput.caretColor = Gold; bluffInput.selectionColor = new Color(0.84f, 0.67f, 0.38f, 0.35f);
            bluffInput.onSubmit.AddListener(v => { if (bluffInput.interactable) BluffDirector.I.Submit(v); });
            var tb = Img(box, "TimerBg", new Color(1, 1, 1, 0.1f)); Inset(tb.rectTransform, 44, 254, 44, 82);
            bluffTimer = Img(tb.rectTransform, "Timer", Gold); Stretch(bluffTimer.rectTransform); bluffTimer.type = Image.Type.Filled; bluffTimer.fillMethod = Image.FillMethod.Horizontal; bluffTimer.sprite = WhiteSprite();
            bluffStatus = Label(box, "", 20, Dim, TextAnchor.UpperLeft, ItalicFont); Inset(bluffStatus.rectTransform, 44, 270, 44, 6);
            bluff.gameObject.SetActive(false);
        }

        public void ShowBluffPrompt(string guard, string line, int round = 1)
        {
            bluff.gameObject.SetActive(true);
            bluffGuard.text = guard; bluffLine.text = line; bluffLine.color = Ink;
            bluffInput.text = ""; bluffInput.interactable = true; bluffStatus.text = round >= 2 ? "Answer his question. Anything will do, just don't confess."
                : "He is half asleep and wants to believe you. Say anything: who you are, why you are here. Just don't confess or insult him.";
            bluffTimer.transform.parent.gameObject.SetActive(true);
            EventSystem.current?.SetSelectedGameObject(bluffInput.gameObject); bluffInput.ActivateInputField();
            Tween.Scale(bluff.GetChild(1), 0.92f, 1f, 0.25f, Ease.OutBack, useUnscaledTime: true);
        }

        public void SetBluffTimer(float t01) { bluffTimer.fillAmount = t01; bluffTimer.color = t01 < 0.3f ? Danger : Gold; }

        public void ShowBluffThinking(string answer)
        {
            bluffInput.interactable = false; bluffInput.text = string.IsNullOrWhiteSpace(answer) ? "( silence )" : answer;
            bluffTimer.transform.parent.gameObject.SetActive(false);
            bluffStatus.text = "The guard squints into the dark...";
        }

        public void ShowBluffReply(string guard, BluffResult r, bool followUp = false)
        {
            bluffLine.text = "\u201C" + r.Line + "\u201D";
            bluffLine.color = r.Verdict == BluffVerdict.Believe ? Gold : r.Verdict == BluffVerdict.Suspicious ? Ink : Danger;
            string what = followUp ? "He is not sure yet. Answer him." : r.Verdict == BluffVerdict.Believe ? "He believes you." : r.Verdict == BluffVerdict.Suspicious ? "He is not convinced. He will keep an eye out." : "He doesn't buy it. Run!";
            bluffStatus.text = what + (r.Fallback ? "   (offline guard)" : "");
            Tween.PunchScale(bluffLine.transform, Vector3.one * 0.06f, 0.3f, useUnscaledTime: true);
        }

        public void HideBluff() => bluff.gameObject.SetActive(false);

        // ---------------------------------------------------------------- tiny UI kit
        static Sprite white, ramp;
        static Sprite WhiteSprite()
        {
            if (white) return white;
            var tex = Texture2D.whiteTexture;
            return white = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
        }

        /// <summary>Left-to-right alpha ramp, for the menu's dark side panel.</summary>
        static Sprite Ramp()
        {
            if (ramp) return ramp;
            var tex = new Texture2D(256, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int x = 0; x < 256; x++) { float a = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(40, 230, x)); tex.SetPixel(x, 0, new Color(1, 1, 1, a)); }
            tex.Apply();
            return ramp = Sprite.Create(tex, new Rect(0, 0, 256, 1), new Vector2(0.5f, 0.5f));
        }

        static void Reveal(RectTransform r)
        {
            var g = r.GetComponent<CanvasGroup>(); if (!g) g = r.gameObject.AddComponent<CanvasGroup>();
            Tween.Alpha(g, 0f, 1f, 0.35f, useUnscaledTime: true);
        }

        static RectTransform Rect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(parent, false); return (RectTransform)go.transform;
        }

        static Image Img(Transform parent, string name, Color c)
        {
            var r = Rect(parent, name); var i = r.gameObject.AddComponent<Image>(); i.color = c; return i;
        }

        /// <summary>Dark panel with a gold hairline border and a diamond on each corner.</summary>
        RectTransform Frame(RectTransform parent, Vector2 anchor, Vector2 size)
        {
            var bg = Img(parent, "Frame", Panel); Place(bg.rectTransform, anchor, size);
            Border(bg.rectTransform, 0f, 1.5f, new Color(0.84f, 0.67f, 0.38f, 0.6f));
            Border(bg.rectTransform, 12f, 1f, new Color(0.84f, 0.67f, 0.38f, 0.2f));
            foreach (var c in new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 0), new Vector2(1, 1) }) Diamond(bg.rectTransform, c, Vector2.zero, 12, Gold);
            return bg.rectTransform;
        }

        static void Border(RectTransform box, float inset, float w, Color c)
        {
            void Line(Vector2 min, Vector2 max, Vector2 offMin, Vector2 offMax)
            {
                var l = Img(box, "Border", c); l.raycastTarget = false; var r = l.rectTransform;
                r.anchorMin = min; r.anchorMax = max; r.offsetMin = offMin; r.offsetMax = offMax;
            }
            Line(new Vector2(0, 1), new Vector2(1, 1), new Vector2(inset, -inset - w), new Vector2(-inset, -inset));
            Line(new Vector2(0, 0), new Vector2(1, 0), new Vector2(inset, inset), new Vector2(-inset, inset + w));
            Line(new Vector2(0, 0), new Vector2(0, 1), new Vector2(inset, inset), new Vector2(inset + w, -inset));
            Line(new Vector2(1, 0), new Vector2(1, 1), new Vector2(-inset - w, inset), new Vector2(-inset, -inset));
        }

        static void Diamond(RectTransform parent, Vector2 anchor, Vector2 pos, float size, Color c)
        {
            var d = Img(parent, "Diamond", c); d.raycastTarget = false;
            var r = d.rectTransform; r.anchorMin = r.anchorMax = anchor; r.pivot = new Vector2(0.5f, 0.5f); r.anchoredPosition = pos; r.sizeDelta = new Vector2(size, size);
            r.localRotation = Quaternion.Euler(0, 0, 45);
        }

        /// <summary>A thin gold rule with a diamond at its right end.</summary>
        static void Rule(RectTransform parent, Vector2 anchor, Vector2 pos, float width)
        {
            var l = Img(parent, "Rule", new Color(0.84f, 0.67f, 0.38f, 0.7f)); l.raycastTarget = false;
            var r = l.rectTransform; r.anchorMin = r.anchorMax = anchor; r.pivot = new Vector2(0, 0.5f); r.anchoredPosition = pos; r.sizeDelta = new Vector2(width, 1.5f);
            Diamond(parent, anchor, pos + new Vector2(width + 10, 0), 7, Gold);
        }

        Text Label(Transform parent, string text, int size, Color c, TextAnchor align, Font f = null)
        {
            var r = Rect(parent, "Text"); var t = r.gameObject.AddComponent<Text>();
            t.font = f ? f : BodyFont; t.text = text; t.fontSize = size; t.color = c; t.alignment = align; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow; t.lineSpacing = 1.1f;
            return t;
        }

        /// <summary>A text button: ink at rest; on hover it turns gold, slides right and shows a diamond marker.</summary>
        void MenuItem(Transform parent, string text, Vector2 pos, UnityEngine.Events.UnityAction onClick, Vector2? anchor = null, bool centered = false)
        {
            var bg = Img(parent, "Button", new Color(1, 1, 1, 0f));
            var r = bg.rectTransform; r.anchorMin = r.anchorMax = anchor ?? new Vector2(0, 0.5f); r.pivot = centered ? new Vector2(0.5f, 0.5f) : new Vector2(0, 0.5f);
            r.sizeDelta = new Vector2(centered ? 460 : 560, 64); r.anchoredPosition = pos;
            var b = bg.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None; b.onClick.AddListener(onClick);
            var holder = Rect(r, "Holder"); Stretch(holder);
            var t = Label(holder, text, 44, Ink, centered ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft, TitleFont); Inset(t.rectTransform, centered ? 0 : 26, 0, 0, 0);
            var mark = Img(holder, "Mark", Gold); mark.raycastTarget = false;
            var mr = mark.rectTransform; mr.anchorMin = mr.anchorMax = new Vector2(centered ? 0.5f : 0f, 0.5f); mr.sizeDelta = new Vector2(10, 10);
            mr.anchoredPosition = centered ? new Vector2(-t.preferredWidth * 0.5f - 26, 0) : new Vector2(6, 0); mr.localRotation = Quaternion.Euler(0, 0, 45);
            bg.gameObject.AddComponent<HoverFx>().Init(t, Gold, Ink, !centered, mark);
        }

        static void Stretch(RectTransform r) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; }
        static void Place(RectTransform r, Vector2 anchor, Vector2 size) { r.anchorMin = r.anchorMax = anchor; r.pivot = new Vector2(anchor.x < 0.3f ? 0 : 0.5f, anchor.y <= 0f ? 0f : 0.5f); r.sizeDelta = size; r.anchoredPosition = Vector2.zero; }
        static void Corner(RectTransform r, Vector2 anchor, Vector2 pos, Vector2 size) { r.anchorMin = r.anchorMax = r.pivot = anchor; r.anchoredPosition = pos; r.sizeDelta = size; }
        static void Inset(RectTransform r, float l, float t, float rr, float b) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = new Vector2(l, b); r.offsetMax = new Vector2(-rr, -t); }
    }

    /// <summary>Hover and keyboard-select feedback for code-built buttons.</summary>
    public class HoverFx : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        Text label; Color on, off; bool slide; Image mark; RectTransform holder;

        public void Init(Text t, Color hover, Color rest, bool slideRight, Image marker)
        {
            label = t; on = hover; off = rest; slide = slideRight; mark = marker; holder = t.transform.parent as RectTransform;
            label.color = off; if (mark) mark.color = new Color(on.r, on.g, on.b, 0f);
        }

        void OnDisable() { if (label) Set(false, true); }
        public void OnPointerEnter(PointerEventData e) => Set(true);
        public void OnPointerExit(PointerEventData e) => Set(false);
        public void OnSelect(BaseEventData e) => Set(true);
        public void OnDeselect(BaseEventData e) => Set(false);

        void Set(bool hot, bool instant = false)
        {
            Tween.StopAll(label); if (holder) Tween.StopAll(holder); if (mark) Tween.StopAll(mark);
            if (instant)
            {
                label.color = hot ? on : off; if (slide && holder) holder.anchoredPosition = Vector2.zero;
                if (mark) mark.color = new Color(on.r, on.g, on.b, 0f); return;
            }
            Tween.Color(label, hot ? on : off, 0.18f, useUnscaledTime: true);
            if (slide && holder) Tween.UIAnchoredPositionX(holder, hot ? 14f : 0f, 0.18f, Ease.OutQuad, useUnscaledTime: true);
            if (mark) Tween.Alpha(mark, hot ? 1f : 0f, 0.18f, useUnscaledTime: true);
        }
    }
}
