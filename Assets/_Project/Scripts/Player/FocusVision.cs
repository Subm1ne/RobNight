// AI-assisted: written with Claude (Anthropic) for Castamere Games, Dec 2026. Reviewed and play-tested in Unity.
// Q: listen closely for a moment. Every guard within range shows through walls for a few seconds, then it needs
// time to recover. A guard who has just seen you also stays outlined briefly. Outlines are drawn by a URP
// Render Objects pass for the "XRay" layer (depth test Greater).
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RobNight
{
    public class FocusVision : MonoBehaviour
    {
        public float Duration = 4f, CooldownSeconds = 12f, Range = 35f, SeenReveal = 3f;
        public static float Cooldown01 { get; private set; }
        public static bool Active { get; private set; }

        int xray, normal;
        float activeUntil = -1f, readyAt;
        readonly Dictionary<GuardAI, float> seenUntil = new();
        readonly Dictionary<GuardAI, bool> shown = new();

        void Awake() { xray = LayerMask.NameToLayer("XRay"); normal = 0; }

        void Update()
        {
            var gm = GameManager.I;
            bool playing = gm && (gm.State == GameState.Playing || gm.State == GameState.Bluff || gm.State == GameState.Paused);
            var kb = Keyboard.current;
            if (gm && gm.State == GameState.Playing && kb != null && kb.qKey.wasPressedThisFrame)
            {
                if (Time.time >= readyAt) { activeUntil = Time.time + Duration; readyAt = Time.time + Duration + CooldownSeconds; }
                else gm.Say("You need a moment before you can listen again.");
            }
            Active = Time.time < activeUntil;
            Cooldown01 = Time.time >= readyAt ? 0f : (readyAt - Time.time) / (Duration + CooldownSeconds);

            foreach (var g in GuardAI.All)
            {
                if (g.SeesPlayer) seenUntil[g] = Time.time + SeenReveal;
                bool reveal = playing && xray >= 0 && g.State != GuardState.Down &&
                              ((Active && (g.transform.position - transform.position).sqrMagnitude < Range * Range) ||
                               (seenUntil.TryGetValue(g, out var t) && Time.time < t));
                if (shown.TryGetValue(g, out var was) && was == reveal) continue;
                shown[g] = reveal;
                foreach (var r in g.GetComponentsInChildren<Renderer>()) r.gameObject.layer = reveal ? xray : normal;
            }
        }
    }
}
