// AI-assisted: written with Claude (Anthropic) for Castamere Games, Dec 2026. Reviewed and play-tested in Unity.
// Performance: the mansion has over a hundred point and spot lights. Only those near the player are worth paying
// for, so lights fade out between FadeStart and FadeEnd metres and switch off beyond it; shadows are kept only on
// lights within ShadowRange. Moving lights (guard flashlights, camera cones, muzzle flashes) are left alone.
using System.Collections.Generic;
using UnityEngine;

namespace RobNight
{
    public class LightCuller : MonoBehaviour
    {
        public float FadeStart = 24f, FadeEnd = 32f, ShadowRange = 14f, Interval = 0.2f;
        struct Entry { public Light L; public float Intensity; public LightShadows Shadows; }
        readonly List<Entry> lights = new();
        float timer;

        void Start()
        {
            foreach (var l in FindObjectsByType<Light>(FindObjectsInactive.Exclude))
            {
                if (l.type == LightType.Directional) continue;
                if (l.GetComponentInParent<GuardAI>() || l.GetComponentInParent<SecurityCamera>() || l.GetComponentInParent<PlayerController>() || l.GetComponentInParent<Valuable>()) continue;
                lights.Add(new Entry { L = l, Intensity = l.intensity, Shadows = l.shadows });
            }
        }

        void Update()
        {
            timer -= Time.unscaledDeltaTime; if (timer > 0f) return; timer = Interval;
            var gm = GameManager.I; var cam = Camera.main; if (!cam) return;
            Vector3 p = gm && gm.Player && gm.State != GameState.Menu ? gm.Player.transform.position : cam.transform.position;
            foreach (var e in lights)
            {
                if (!e.L) continue;
                float d = Vector3.Distance(p, e.L.transform.position) - e.L.range * 0.25f;
                float k = 1f - Mathf.InverseLerp(FadeStart, FadeEnd, d);
                bool on = k > 0.01f;
                if (e.L.enabled != on) e.L.enabled = on;
                if (on) { e.L.intensity = e.Intensity * k; e.L.shadows = d < ShadowRange ? e.Shadows : LightShadows.None; }
            }
        }
    }
}
