// AI-assisted: written with Claude (Anthropic) for Castamere Games, Dec 2026. Reviewed and play-tested in Unity.
// Look-and-hold interaction: valuables (break the case, steal) and the garden wall (escape).
using PrimeTween;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RobNight
{
    public class Valuable : Interactable
    {
        public string DisplayName = "Valuable";
        public int Value = 10000;
        public bool InCase = true;
        public bool Taken { get; private set; }
        public static readonly System.Collections.Generic.List<Valuable> All = new();
        void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        void OnDestroy() => All.Remove(this);
        public override string Prompt => InCase ? $"Hold E  -  break the case and take the {DisplayName}" : $"Hold E  -  take the {DisplayName}";
        public override float HoldTime => InCase ? 1.6f : 0.9f;

        void Start()
        {
            // a faint warm glint so valuables read in the dark (created at runtime so the light rig rebuild never removes it)
            var g = new GameObject("Glint"); g.transform.SetParent(transform, false); g.transform.localPosition = Vector3.up * 0.45f;
            var l = g.AddComponent<Light>(); l.type = LightType.Point; l.color = new Color(1f, 0.82f, 0.55f); l.intensity = 0.9f; l.range = 1.6f; l.shadows = LightShadows.None;
            Tween.LocalPositionY(transform.GetChild(0), transform.GetChild(0).localPosition.y + 0.02f, 1.6f, Ease.InOutSine, cycles: -1, cycleMode: CycleMode.Yoyo);
        }

        public override void Interact(PlayerController player)
        {
            Taken = true;
            GameManager.I.AddLoot(this);
            Noise.Emit(transform.position, InCase ? 6f : 2f);     // breaking glass is not silent
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
            foreach (var l in GetComponentsInChildren<Light>()) l.enabled = false;
            Tween.Scale(transform, Vector3.zero, 0.35f, Ease.InBack).OnComplete(gameObject, g => g.SetActive(false));
        }
    }
}
