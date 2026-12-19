// AI-assisted: written with Claude (Anthropic) for Castamere Games, Dec 2026. Reviewed and play-tested in Unity.
// Lock-picking minigame for locked doors. A pick sweeps across a strip; press E (or left mouse) while it is inside
// the gold notch to set the current pin. Every pin is quicker and has a narrower notch. A miss scrapes (guards
// within a few metres hear it) and drops the last set pin. The world keeps running: guards still patrol while you
// work, so Esc (or a guard on your heels) ends the attempt.
using PrimeTween;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace RobNight
{
    public class LockpickGame : MonoBehaviour
    {
        public static LockpickGame I { get; private set; }
        public static bool Active => I && I.door != null;

        LockedDoor door; PlayerController player;
        int pins, current; float t, speed, zoneC, zoneW; int dir = 1; float lockout;
        RectTransform panel, strip, zone, needle; Text title, hint; Image[] pinImgs; CanvasGroup group;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() => I = null;

        public static void Begin(LockedDoor d, PlayerController p)
        {
            if (!I) I = new GameObject("LockpickGame").AddComponent<LockpickGame>();
            I.Open(d, p);
        }

        void Build()
        {
            var go = new GameObject("LockpickUI", typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
            go.transform.SetParent(transform, false);
            var c = go.GetComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 8;
            var sc = go.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 0.5f;
            group = go.GetComponent<CanvasGroup>(); group.blocksRaycasts = false;
            var root = (RectTransform)go.transform;

            panel = Rect("Panel", root, new Vector2(820, 330), new Vector2(0, 90));
            Img("Bg", panel, new Color(0.04f, 0.035f, 0.03f, 0.9f)).rectTransform.sizeDelta = panel.sizeDelta;
            var edge = Img("Edge", panel, GameUI.Gold); edge.rectTransform.sizeDelta = new Vector2(820, 2); edge.rectTransform.anchoredPosition = new Vector2(0, 164);
            title = Txt(panel, 26, GameUI.Gold, GameUI.TitleFont, new Vector2(760, 40), new Vector2(0, 130));
            hint = Txt(panel, 21, GameUI.Ink, GameUI.ItalicFont, new Vector2(760, 34), new Vector2(0, -140));

            strip = Rect("Strip", panel, new Vector2(640, 26), new Vector2(0, -78));
            Img("StripBg", strip, new Color(1, 1, 1, 0.1f)).rectTransform.sizeDelta = strip.sizeDelta;
            zone = Img("Zone", strip, new Color(0.84f, 0.67f, 0.38f, 0.85f)).rectTransform;
            needle = Img("Pick", strip, Color.white).rectTransform; needle.sizeDelta = new Vector2(5, 44);
        }

        void Open(LockedDoor d, PlayerController p)
        {
            if (!panel) Build();
            door = d; player = p; pins = d.PickSeconds < 5f ? 3 : 5; current = 0; lockout = 0.25f;
            if (pinImgs != null) foreach (var im in pinImgs) if (im) Destroy(im.transform.parent.gameObject);
            pinImgs = new Image[pins];
            float gap = 74f, x0 = -(pins - 1) * gap * 0.5f;
            for (int i = 0; i < pins; i++)
            {
                var slot = Rect("Slot" + i, panel, new Vector2(30, 120), new Vector2(x0 + i * gap, 28));
                Img("Shaft", slot, new Color(1, 1, 1, 0.08f)).rectTransform.sizeDelta = new Vector2(30, 120);
                var pin = Img("Pin", slot, GameUI.Dim); pin.rectTransform.sizeDelta = new Vector2(22, 70); pin.rectTransform.anchoredPosition = new Vector2(0, -25);
                pinImgs[i] = pin;
            }
            title.text = $"PICKING THE LOCK  ·  {d.Label}";
            hint.text = "Press  E  when the pick is in the gold notch   ·   Esc to stop";
            NextPin();
            group.gameObject.SetActive(true); group.alpha = 0f; Tween.Alpha(group, 1f, 0.15f);
            Noise.Emit(d.transform.position, 1.5f);
        }

        void NextPin()
        {
            float k = pins > 1 ? (float)current / (pins - 1) : 0f;
            zoneW = Mathf.Lerp(0.2f, 0.1f, k); speed = Mathf.Lerp(0.75f, 1.45f, k);
            zoneC = Random.Range(0.12f + zoneW, 0.88f - zoneW); t = Random.value < 0.5f ? 0f : 1f; dir = t < 0.5f ? 1 : -1;
            zone.sizeDelta = new Vector2(640 * zoneW, 26); zone.anchoredPosition = new Vector2((zoneC - 0.5f) * 640, 0);
            for (int i = 0; i < pins; i++) pinImgs[i].color = i < current ? GameUI.Gold : i == current ? GameUI.Ink : GameUI.Dim;
        }

        void Update()
        {
            if (door == null) return;
            var gm = GameManager.I;
            if (gm == null || gm.State != GameState.Playing) { Close(); return; }
            foreach (var g in GuardAI.All) if (g.State == GuardState.Chase || g.State == GuardState.Challenge) { gm.Say("Someone's coming - you pull the pick out."); Close(); return; }
            var kb = Keyboard.current; var mouse = Mouse.current; if (kb == null) return;
            if (kb.escapeKey.wasPressedThisFrame) { Close(); return; }

            t += dir * speed * Time.deltaTime;
            if (t > 1f) { t = 1f; dir = -1; } else if (t < 0f) { t = 0f; dir = 1; }
            needle.anchoredPosition = new Vector2((t - 0.5f) * 640, 0);
            lockout -= Time.deltaTime;
            bool press = kb.eKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || (mouse != null && mouse.leftButton.wasPressedThisFrame);
            if (!press || lockout > 0f) return;
            if (Mathf.Abs(t - zoneC) <= zoneW * 0.5f + 0.01f) Set(); else Miss();
        }

        void Set()
        {
            var a = AudioDirector.I; if (a) a.Play(a.Lockpick2, 0.9f, 0.08f);
            var pin = pinImgs[current].rectTransform; Tween.UIAnchoredPositionY(pin, 20f, 0.12f, Ease.OutBack);
            current++;
            if (current >= pins) { var d = door; Close(); d.Open(); return; }
            NextPin();
        }

        void Miss()
        {
            var a = AudioDirector.I; if (a) a.Play(a.Lockpick1, 1f, 0.25f);
            Noise.Emit(door.transform.position, 3.5f);
            Tween.ShakeLocalPosition(panel, new Vector3(14f, 0f, 0f), 0.25f, frequency: 18);
            lockout = 0.35f;
            if (current > 0) { current--; Tween.UIAnchoredPositionY(pinImgs[current].rectTransform, -25f, 0.12f); }
            hint.text = "The pick slips. A pin drops back.   ·   Esc to stop";
            NextPin();
        }

        void Close()
        {
            door = null;
            if (group) group.gameObject.SetActive(false);
        }

        // --- tiny uGUI helpers -------------------------------------------------------------------------------
        static RectTransform Rect(string n, Transform parent, Vector2 size, Vector2 pos)
        {
            var r = new GameObject(n, typeof(RectTransform)).GetComponent<RectTransform>(); r.SetParent(parent, false);
            r.sizeDelta = size; r.anchoredPosition = pos; return r;
        }
        static Image Img(string n, Transform parent, Color c)
        {
            var i = new GameObject(n, typeof(RectTransform), typeof(Image)).GetComponent<Image>(); i.transform.SetParent(parent, false);
            i.color = c; i.raycastTarget = false; return i;
        }
        static Text Txt(Transform parent, int size, Color c, Font f, Vector2 box, Vector2 pos)
        {
            var t = new GameObject("Text", typeof(RectTransform), typeof(Text)).GetComponent<Text>(); t.transform.SetParent(parent, false);
            t.font = f; t.fontSize = size; t.color = c; t.alignment = TextAnchor.MiddleCenter; t.raycastTarget = false;
            t.rectTransform.sizeDelta = box; t.rectTransform.anchoredPosition = pos; return t;
        }
    }
}
