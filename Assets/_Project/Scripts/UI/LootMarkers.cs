// AI-assisted: written with Claude (Anthropic) for Castamere Games, Dec 2026. Reviewed and play-tested in Unity.
// Gold diamond over each valuable still in the house, with its name and distance, so the player can find them.
// Visible through walls within NearRange (dimmed when something is in the way), and at any range while listening (Q).
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace RobNight
{
    public class LootMarkers : MonoBehaviour
    {
        public float NearRange = 16f;
        class M { public RectTransform Root, Diamond; public Text Label; public CanvasGroup Group; }
        readonly Dictionary<Valuable, M> marks = new();
        RectTransform root; Canvas canvas;
        static readonly Color Gold = new(0.95f, 0.76f, 0.4f);

        void Awake()
        {
            var go = new GameObject("LootMarkers", typeof(Canvas), typeof(CanvasScaler));
            go.transform.SetParent(transform, false);
            var c = canvas = go.GetComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 4;
            var sc = go.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 0.5f;
            root = (RectTransform)go.transform;
        }

        M Make(Valuable v)
        {
            var r = new GameObject("Loot_" + v.DisplayName, typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            r.SetParent(root, false); r.sizeDelta = new Vector2(220, 70); r.anchorMin = r.anchorMax = Vector2.zero;
            var d = new GameObject("Diamond", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>(); d.SetParent(r, false);
            d.sizeDelta = new Vector2(16, 16); d.localRotation = Quaternion.Euler(0, 0, 45); d.anchoredPosition = new Vector2(0, 12);
            var img = d.GetComponent<Image>(); img.color = Gold; img.raycastTarget = false;
            var inner = new GameObject("Hole", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>(); inner.SetParent(d, false);
            inner.sizeDelta = new Vector2(8, 8); var ii = inner.GetComponent<Image>(); ii.color = new Color(0.08f, 0.06f, 0.04f, 0.9f); ii.raycastTarget = false;
            var t = new GameObject("Label", typeof(RectTransform), typeof(Text)).GetComponent<Text>(); t.transform.SetParent(r, false);
            t.font = GameUI.BodyFont; t.fontSize = 21; t.color = Gold; t.alignment = TextAnchor.UpperCenter; t.raycastTarget = false;
            t.rectTransform.sizeDelta = new Vector2(260, 44); t.rectTransform.anchoredPosition = new Vector2(0, -16);
            var sh = t.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0, 0, 0, 0.8f); sh.effectDistance = new Vector2(1, -1);
            var m = new M { Root = r, Diamond = d, Label = t, Group = r.GetComponent<CanvasGroup>() };
            m.Group.blocksRaycasts = false; marks[v] = m; return m;
        }

        void LateUpdate()
        {
            var gm = GameManager.I; var cam = Camera.main;
            bool live = gm && cam && (gm.State == GameState.Playing || gm.State == GameState.Paused);
            root.gameObject.SetActive(live);
            if (!live) return;
            foreach (var v in Valuable.All)
            {
                if (!marks.TryGetValue(v, out var m)) m = Make(v);
                bool taken = !v.isActiveAndEnabled || v.Taken;
                var pos = v.transform.position + Vector3.up * 0.75f;
                var sp = cam.WorldToScreenPoint(pos);
                float dist = Vector3.Distance(cam.transform.position, pos);
                bool inRange = FocusVision.Active || dist <= NearRange;
                if (taken || sp.z <= 0.1f || !inRange) { m.Root.gameObject.SetActive(false); continue; }
                m.Root.gameObject.SetActive(true);
                m.Root.anchoredPosition = new Vector2(sp.x, sp.y) / canvas.scaleFactor;
                bool blocked = Physics.Linecast(cam.transform.position, pos, out var hit, ~0, QueryTriggerInteraction.Ignore) && !hit.collider.transform.IsChildOf(v.transform);
                float near = 1f - Mathf.InverseLerp(4f, NearRange, dist);
                m.Group.alpha = (blocked ? 0.35f : 1f) * Mathf.Lerp(0.55f, 1f, near);
                m.Root.localScale = Vector3.one * Mathf.Lerp(0.75f, 1.1f, near);
                m.Diamond.localRotation = Quaternion.Euler(0, 0, 45f + Mathf.Sin(Time.time * 2f) * 6f);
                m.Label.text = dist < 3f ? v.DisplayName : $"{v.DisplayName}\n<size=15>{dist:F0} m</size>";
            }
        }
    }
}
