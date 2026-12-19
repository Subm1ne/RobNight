// AI-assisted: written with Claude (Anthropic) for Castamere Games, Dec 2026. Reviewed and play-tested in Unity.
// Screen feel: a red danger grade that swells while you are hunted, a hit of shake and chromatic punch when a
// guard turns on you, a gold flash when you take something, a recoil kick, and a wider view while sprinting.
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace RobNight
{
    public class JuiceFX : MonoBehaviour
    {
        Volume vol; Vignette vig; ColorAdjustments col; ChromaticAberration ca;
        float shake, punch, gold, danger, baseFov = -1f;
        Transform camT; Camera cam;
        int lastStolen; bool wasHunted;

        void Awake()
        {
            var go = new GameObject("DangerVolume"); go.transform.SetParent(transform, false);
            vol = go.AddComponent<Volume>(); vol.isGlobal = true; vol.priority = 10f; vol.weight = 0f;
            var p = ScriptableObject.CreateInstance<VolumeProfile>(); vol.profile = p;
            vig = p.Add<Vignette>(true); vig.intensity.Override(0.36f); vig.smoothness.Override(0.6f); vig.color.Override(new Color(0.45f, 0.02f, 0.02f));
            col = p.Add<ColorAdjustments>(true); col.saturation.Override(-15f); col.colorFilter.Override(new Color(1f, 0.93f, 0.93f));
            ca = p.Add<ChromaticAberration>(true); ca.intensity.Override(0.35f);
            Pistol.Fired += OnFired;
        }

        void OnFired() { shake = Mathf.Max(shake, 0.42f); fovKick = 2.5f; }
        float fovKick;
        void OnDestroy() => Pistol.Fired -= OnFired;

        void LateUpdate()
        {
            var gm = GameManager.I; if (!gm || !gm.Player) return;
            if (!cam) { cam = gm.Player.CamPivot.GetComponentInChildren<Camera>(true); if (cam) { camT = cam.transform; baseFov = 1f; } }
            float dt = Time.unscaledDeltaTime;

            bool hunted = false; float sus = 0f;
            foreach (var g in GuardAI.All) { if (g.State == GuardState.Down) continue; hunted |= g.State == GuardState.Chase || g.State == GuardState.Challenge; sus = Mathf.Max(sus, g.Suspicion); }
            bool playing = gm.State == GameState.Playing || gm.State == GameState.Bluff;
            if (playing && hunted && !wasHunted) { shake = 0.6f; punch = 1f; }
            wasHunted = hunted;
            if (gm.Stolen != lastStolen) { lastStolen = gm.Stolen; gold = 1f; }

            float target = !playing ? 0f : hunted || gm.Alarm ? 0.7f : Mathf.InverseLerp(0.4f, 1f, sus) * 0.4f;
            danger = Mathf.MoveTowards(danger, target, dt * 1.5f);
            punch = Mathf.MoveTowards(punch, 0f, dt * 2.5f);
            gold = Mathf.MoveTowards(gold, 0f, dt * 1.8f);
            vol.weight = Mathf.Clamp01(danger + punch * 0.6f + gold * 0.5f);
            vig.color.value = Color.Lerp(new Color(0.45f, 0.02f, 0.02f), new Color(0.6f, 0.45f, 0.1f), gold > danger ? 1f : 0f);
            col.saturation.value = gold > danger ? 10f : -15f;
            ca.intensity.value = 0.15f + punch * 0.6f;

            if (camT)
            {
                shake = Mathf.MoveTowards(shake, 0f, dt * 1.8f);
                float s = shake * shake * 0.06f;
                camT.localPosition = new Vector3((Mathf.PerlinNoise(Time.time * 25f, 0f) - 0.5f) * s, (Mathf.PerlinNoise(0f, Time.time * 25f) - 0.5f) * s, 0f);
                if (cam && baseFov > 0f) cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, GameSettings.Fov + (gm.Player.Running && playing ? 6f : 0f) - Pistol.Aim * 24f + fovKick, dt * 10f);
                fovKick = Mathf.MoveTowards(fovKick, 0f, dt * 18f);
            }
        }
    }
}
