// AI-assisted: written with Claude (Anthropic) for Castamere Games, Dec 2026. Reviewed and play-tested in Unity.
// Stealth read-outs: a suspicion marker over every guard and camera that is noticing you ("?" filling up, "!" when
// they come for you, pinned to the screen edge when off-screen), a light meter, and one-time tips that explain
// the rules the first time they matter.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace RobNight
{
    public class StealthHUD : MonoBehaviour
    {
        public static StealthHUD I { get; private set; }

        static readonly Color White = new(0.93f, 0.9f, 0.84f), Amber = new(0.95f, 0.68f, 0.2f), Red = new(0.92f, 0.16f, 0.12f);
        static readonly HashSet<string> shownTips = new();

        class Marker { public RectTransform Root; public Image Ring, Back; public Text Glyph; public float Pulse; public bool WasAlert; }

        Font font;
        RectTransform root;
        CanvasGroup rootGroup;
        readonly Dictionary<Object, Marker> markers = new();
        Text lightText; Image lightFill; Text gearText;
        RectTransform tipBox; CanvasGroup tipGroup; Text tipTitle, tipBody;
        readonly Queue<(string, string)> tips = new();
        float tipTimer;
        SecurityCamera[] cameras;
        static Sprite ring, disc;

        // tips are shown once per game launch (the editor may keep statics between play sessions)
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => shownTips.Clear();

        void Awake()
        {
            I = this;
            font = GameUI.BodyFont;
            var go = new GameObject("StealthHUD", typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
            go.transform.SetParent(transform, false);
            var canvas = go.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 5;
            var scaler = go.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = 0.5f;
            root = (RectTransform)go.transform; rootGroup = go.GetComponent<CanvasGroup>(); rootGroup.blocksRaycasts = false;
            gameObject.AddComponent<LootMarkers>();

            // louvred-door view while hiding: dark slats with thin gaps of light, darker at the edges
            var slatTex = new Texture2D(4, 32, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
            for (int y = 0; y < 32; y++) for (int x = 0; x < 4; x++) slatTex.SetPixel(x, y, new Color(0.02f, 0.015f, 0.01f, y < 7 ? 0.25f : y < 10 ? 0.7f : 0.96f));
            slatTex.Apply();
            var slatGo = new GameObject("HideSlats", typeof(RectTransform), typeof(RawImage), typeof(CanvasGroup));
            slatGo.transform.SetParent(go.transform, false); slatGo.transform.SetAsFirstSibling();
            var sr = (RectTransform)slatGo.transform; sr.anchorMin = Vector2.zero; sr.anchorMax = Vector2.one; sr.offsetMin = sr.offsetMax = Vector2.zero;
            var raw = slatGo.GetComponent<RawImage>(); raw.texture = slatTex; raw.uvRect = new Rect(0, 0, 1, 16); raw.raycastTarget = false;
            hideGroup = slatGo.GetComponent<CanvasGroup>(); hideGroup.alpha = 0f;

            // light meter, bottom left
            var lm = NewRect("Light", root); lm.anchorMin = lm.anchorMax = lm.pivot = Vector2.zero; lm.anchoredPosition = new Vector2(40, 80); lm.sizeDelta = new Vector2(260, 46);
            lightText = Label(lm, "SHADOW", 22, White, TextAnchor.UpperLeft); Fill(lightText.rectTransform);
            var barBg = NewImage("Bar", lm, new Color(1, 1, 1, 0.12f)); barBg.rectTransform.anchorMin = new Vector2(0, 0); barBg.rectTransform.anchorMax = new Vector2(1, 0);
            barBg.rectTransform.pivot = new Vector2(0, 0); barBg.rectTransform.sizeDelta = new Vector2(0, 5); barBg.rectTransform.anchoredPosition = Vector2.zero;
            lightFill = NewImage("Fill", barBg.rectTransform, White); Fill(lightFill.rectTransform);
            lightFill.type = Image.Type.Filled; lightFill.fillMethod = Image.FillMethod.Horizontal; lightFill.sprite = Square();

            // gear, bottom right: ammo and the Q listen cooldown
            gearText = Label(root, "", 22, White, TextAnchor.LowerRight);
            gearText.rectTransform.anchorMin = gearText.rectTransform.anchorMax = gearText.rectTransform.pivot = new Vector2(1, 0);
            gearText.rectTransform.anchoredPosition = new Vector2(-40, 70); gearText.rectTransform.sizeDelta = new Vector2(720, 130);

            // tip box, top right
            tipBox = NewRect("Tip", root); tipBox.anchorMin = tipBox.anchorMax = tipBox.pivot = new Vector2(1, 1);
            tipBox.anchoredPosition = new Vector2(-40, -40); tipBox.sizeDelta = new Vector2(560, 150);
            tipGroup = tipBox.gameObject.AddComponent<CanvasGroup>(); tipGroup.alpha = 0f;
            var bg = NewImage("Bg", tipBox, new Color(0.05f, 0.04f, 0.035f, 0.82f)); Fill(bg.rectTransform);
            var edge = NewImage("Edge", tipBox, Amber); edge.rectTransform.anchorMin = new Vector2(0, 0); edge.rectTransform.anchorMax = new Vector2(0, 1);
            edge.rectTransform.pivot = new Vector2(0, 0.5f); edge.rectTransform.sizeDelta = new Vector2(4, 0); edge.rectTransform.anchoredPosition = Vector2.zero;
            tipTitle = Label(tipBox, "", 20, Amber, TextAnchor.UpperLeft); Fill(tipTitle.rectTransform, 24, 14, 20, 0);
            tipBody = Label(tipBox, "", 24, White, TextAnchor.UpperLeft); Fill(tipBody.rectTransform, 24, 44, 20, 14);
        }

        RectTransform hitMark; CanvasGroup hitGroup;
        CanvasGroup hideGroup;

        void Start()
        {
            cameras = FindObjectsByType<SecurityCamera>(FindObjectsSortMode.None);
            // hit marker: four short ticks around the crosshair
            hitMark = NewRect("HitMark", root); hitMark.anchorMin = hitMark.anchorMax = hitMark.pivot = new Vector2(0.5f, 0.5f); hitMark.sizeDelta = new Vector2(44, 44);
            hitGroup = hitMark.gameObject.AddComponent<CanvasGroup>(); hitGroup.alpha = 0f;
            for (int i = 0; i < 4; i++)
            {
                var t = NewImage("Tick", hitMark, White); var r = t.rectTransform;
                r.sizeDelta = new Vector2(3, 12); r.localRotation = Quaternion.Euler(0, 0, 45 + 90 * i);
                r.anchoredPosition = Quaternion.Euler(0, 0, 45 + 90 * i) * new Vector2(0, 13);
            }
            Pistol.Hit += OnHit;
        }
        void OnDestroy() => Pistol.Hit -= OnHit;
        void OnHit(bool target)
        {
            if (!hitGroup) return;
            foreach (var img in hitMark.GetComponentsInChildren<Image>()) img.color = target ? new Color(1f, 0.3f, 0.25f) : White;
            hitGroup.alpha = 1f; hitMark.localScale = Vector3.one * (target ? 1.25f : 0.9f);
            PrimeTween.Tween.Alpha(hitGroup, 0f, target ? 0.45f : 0.2f, PrimeTween.Ease.InQuad);
            PrimeTween.Tween.Scale(hitMark, 1f, 0.15f);
        }

        /// <summary>Show a tip once per session.</summary>
        public static void Tip(string id, string title, string body)
        {
            if (I == null || !shownTips.Add(id)) return;
            I.tips.Enqueue((title, body));
        }

        void Update()
        {
            var gm = GameManager.I;
            bool live = gm != null && (gm.State == GameState.Playing || gm.State == GameState.Bluff);
            rootGroup.alpha = live ? 1f : 0f;
            bool hid = gm != null && gm.Player && gm.Player.Hidden;
            if (hideGroup) hideGroup.alpha = Mathf.MoveTowards(hideGroup.alpha, hid ? 1f : 0f, Time.unscaledDeltaTime * 3f);
            if (gm == null || !live) { UpdateTips(); return; }

            var cam = Camera.main;
            var seen = new HashSet<Object>();
            foreach (var g in GuardAI.All)
            {
                bool alert = g.State == GuardState.Chase || g.State == GuardState.Challenge;
                bool show = alert || g.Suspicion > 0.02f || g.State == GuardState.Investigate || g.State == GuardState.Search;
                if (!show || !cam) continue;
                seen.Add(g);
                float fill = alert ? 1f : g.State == GuardState.Search ? Mathf.Max(0.5f, g.Suspicion) : g.Suspicion;
                Place(Get(g), cam, g.transform.position + Vector3.up * 2.25f, fill, alert, g.State == GuardState.Search ? "?" : alert ? "!" : "?");
            }
            if (cameras != null)
                foreach (var c in cameras)
                {
                    if (!c || !cam) continue;
                    float h = c.Heat; if (h < 0.02f) continue;
                    seen.Add(c);
                    Place(Get(c), cam, c.transform.position + Vector3.up * 0.45f, h, h >= 0.99f, "!");
                }
            foreach (var kv in markers) kv.Value.Root.gameObject.SetActive(seen.Contains(kv.Key));

            // light meter
            float lv = LightMeter.Level;
            lightFill.fillAmount = Mathf.Lerp(lightFill.fillAmount, lv, 10f * Time.unscaledDeltaTime);
            lightText.text = lv < 0.3f ? "IN SHADOW" : lv < 0.72f ? "DIM LIGHT" : "IN THE LIGHT";
            lightText.color = lightFill.color = lv < 0.3f ? White * new Color(1, 1, 1, 0.75f) : lv < 0.72f ? White : Amber;

            var pistol = gm.Player ? gm.Player.GetComponent<Pistol>() : null;
            string q = FocusVision.Active ? "<color=#F2AD33>LISTENING</color>" : FocusVision.Cooldown01 > 0f ? $"recovering {Mathf.CeilToInt(FocusVision.Cooldown01 * 16f)}s" : "ready";
            gearText.supportRichText = true;
            gearText.text = (pistol ? (pistol.IsReloading ? "<size=30><color=#F2AD33>RELOADING</color></size>" : $"<size=44>{pistol.Ammo}</size><color=#9A8F7D>  /  {pistol.Reserve}</color>") + "\n<size=17><color=#9A8F7D>PISTOL   ·   R RELOAD</color></size>\n" : "") + $"<size=17>Q  LISTEN   {q}</size>";

            Triggers(gm);
            UpdateTips();
        }

        void Triggers(GameManager gm)
        {
            float t = Time.time - gm.RunStartTime;
            if (t > 1.5f) Tip("start", "STAY IN THE SHADOWS",
                "Guards see you faster when you are lit, standing or running. Crouch (C) in the dark to stay unseen. The meter at bottom left shows how lit you are.");
            if (t > 6f && LightMeter.Level > 0.65f) Tip("lit", "YOU ARE IN THE LIGHT", "Lamps and floodlights make you easy to spot from far away. Move through the dark.");
            float sus = 0f; bool chase = false, investigate = false;
            foreach (var g in GuardAI.All) { sus = Mathf.Max(sus, g.Suspicion); chase |= g.State == GuardState.Chase; investigate |= g.State == GuardState.Investigate; }
            if (sus > 0.05f) Tip("sus", "SOMEONE NOTICED YOU", "A \"?\" above a guard fills up while he can see you. Break his line of sight before it is full, or he calls out.");
            if (investigate) Tip("inv", "HE IS COMING TO LOOK", "The guard stops, stares, then walks to where he saw or heard you. Move away quietly, do not run.");
            if (chase) Tip("chase", "YOU'VE BEEN SPOTTED", "Run, break line of sight around a corner and keep moving. He gives up after a few seconds without seeing you.");
            if (t > 25f) Tip("listen", "LISTEN (Q)", "Press Q to listen: guards nearby show through walls for a few seconds. Then you need a moment before you can do it again.");
            if (cameras != null) foreach (var c in cameras) if (c && c.Heat > 0.05f) { Tip("cam", "CAMERA", "The red pool of light it throws is what it sees right now; it glows brighter and pulses as it fills up. Stay in it too long and the alarm goes off. Wait until it sweeps away, or shoot it (left mouse) to break it. Other ways in: the kitchen and library windows, the coal hatch at the back, the trellis and the drainpipe."); break; }
        }

        void UpdateTips()
        {
            if (tipTimer > 0f)
            {
                tipTimer -= Time.unscaledDeltaTime;
                tipGroup.alpha = Mathf.Clamp01(Mathf.Min(tipTimer / 0.4f, (9f - tipTimer) / 0.3f));
                return;
            }
            tipGroup.alpha = 0f;
            if (tips.Count == 0) return;
            var (title, body) = tips.Dequeue();
            tipTitle.text = title; tipBody.text = body; tipTimer = 9f;
        }

        Marker Get(Object key)
        {
            if (markers.TryGetValue(key, out var m)) return m;
            m = new Marker { Root = NewRect("Marker", root) };
            m.Root.sizeDelta = new Vector2(64, 64);
            m.Back = NewImage("Back", m.Root, new Color(0, 0, 0, 0.55f)); Fill(m.Back.rectTransform); m.Back.sprite = Disc();
            m.Ring = NewImage("Ring", m.Root, White); Fill(m.Ring.rectTransform); m.Ring.sprite = Ring();
            m.Ring.type = Image.Type.Filled; m.Ring.fillMethod = Image.FillMethod.Radial360; m.Ring.fillOrigin = (int)Image.Origin360.Top; m.Ring.fillClockwise = true;
            m.Glyph = Label(m.Root, "?", 40, White, TextAnchor.MiddleCenter); Fill(m.Glyph.rectTransform); m.Glyph.fontStyle = FontStyle.Bold;
            markers[key] = m;
            return m;
        }

        void Place(Marker m, Camera cam, Vector3 world, float fill, bool alert, string glyph)
        {
            var sp = cam.WorldToScreenPoint(world);
            float scale = root.rect.width / Screen.width;
            var pos = new Vector2(sp.x, sp.y) * scale;
            var size = root.rect.size;
            bool behind = sp.z < 0f;
            if (behind) pos = size - pos;                                       // mirror so it points the right way
            const float pad = 60f;
            bool off = behind || pos.x < pad || pos.x > size.x - pad || pos.y < pad || pos.y > size.y - pad;
            if (off)
            {
                var c = size * 0.5f; var dir = pos - c; if (dir.sqrMagnitude < 1f) dir = Vector2.down;
                float k = Mathf.Min((c.x - pad) / Mathf.Abs(dir.x + 1e-4f), (c.y - pad) / Mathf.Abs(dir.y + 1e-4f));
                pos = c + dir * k;
            }
            m.Root.anchorMin = m.Root.anchorMax = Vector2.zero; m.Root.anchoredPosition = pos;

            var col = alert ? Red : fill >= 0.35f ? Amber : White;
            if (alert && !m.WasAlert) m.Pulse = 1f;
            m.WasAlert = alert;
            m.Pulse = Mathf.Max(0f, m.Pulse - Time.unscaledDeltaTime * 2.5f);
            float s = (off ? 0.8f : 1f) * (1f + m.Pulse * 0.6f);
            m.Root.localScale = Vector3.one * s;
            m.Ring.fillAmount = fill; m.Ring.color = col;
            m.Glyph.text = glyph; m.Glyph.color = col;
        }

        // ------------------------------------------------------------------ tiny UI helpers
        static RectTransform NewRect(string name, Transform parent) { var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(parent, false); return (RectTransform)go.transform; }
        static Image NewImage(string name, Transform parent, Color c) { var r = NewRect(name, parent); var i = r.gameObject.AddComponent<Image>(); i.color = c; i.raycastTarget = false; return i; }
        Text Label(Transform parent, string text, int size, Color c, TextAnchor a)
        {
            var r = NewRect("Text", parent); var t = r.gameObject.AddComponent<Text>();
            t.font = font; t.fontSize = size; t.color = c; t.alignment = a; t.text = text; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            var sh = r.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0, 0, 0, 0.8f); sh.effectDistance = new Vector2(1.5f, -1.5f);
            return t;
        }
        static void Fill(RectTransform r, float l = 0, float t = 0, float rt = 0, float b = 0) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = new Vector2(l, b); r.offsetMax = new Vector2(-rt, -t); }

        static Sprite square;
        static Sprite Square() { if (square) return square; var t = new Texture2D(4, 4); var c = new Color[16]; for (int i = 0; i < 16; i++) c[i] = Color.white; t.SetPixels(c); t.Apply(); return square = Sprite.Create(t, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f)); }
        static Sprite Ring() => ring ? ring : ring = Circle(0.80f);
        static Sprite Disc() => disc ? disc : disc = Circle(0f);
        static Sprite Circle(float inner)
        {
            const int n = 128; var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = new Vector2(x + 0.5f - n / 2f, y + 0.5f - n / 2f).magnitude / (n / 2f);
                    float a = Mathf.Clamp01((1f - d) * n / 2f) * (inner > 0f ? Mathf.Clamp01((d - inner) * n / 2f) : 1f);
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            tex.SetPixels32(px); tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
