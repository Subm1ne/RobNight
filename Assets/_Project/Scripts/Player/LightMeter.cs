// AI-assisted: written with Claude (Anthropic) for Castamere Games, Dec 2026. Reviewed and play-tested in Unity.
// How lit the thief is (0 = deep shadow, 1 = in full light). Sums the visible local lights around the body;
// guards and cameras use it, the HUD shows it. Cheap: a handful of linecasts every 0.15 s.
using System.Collections.Generic;
using UnityEngine;

namespace RobNight
{
    public class LightMeter : MonoBehaviour
    {
        public static float Level { get; private set; }
        /// <summary>Guard sight factor from the light level: shadows cut how far and how fast you are seen.</summary>
        public static float Exposure => Mathf.Lerp(0.4f, 1f, Level);

        public float FullBright = 8f;       // summed light that counts as "fully lit" (floodlight, right under a chandelier)
        readonly List<Light> lights = new();
        float tick, refresh;

        void Update()
        {
            refresh -= Time.deltaTime;
            if (refresh <= 0f)
            {
                refresh = 4f; lights.Clear();
                foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                    if (l.type != LightType.Directional && !l.transform.IsChildOf(transform)) lights.Add(l);
            }
            tick -= Time.deltaTime;
            if (tick > 0f) return;
            tick = 0.15f;

            var body = transform.position + Vector3.up * 1.0f;
            float sum = 0f;
            foreach (var l in lights)
            {
                if (!l || !l.isActiveAndEnabled) continue;
                var lp = l.transform.position;
                var to = body - lp; float d = to.magnitude;
                if (d > l.range) continue;
                if (l.type == LightType.Spot && Vector3.Angle(l.transform.forward, to) > l.spotAngle * 0.5f) continue;
                float att = 1f - d / l.range; float c = l.intensity * att * att;
                if (l.name.StartsWith("Fill_")) c *= 0.6f;       // soft room fill, not a lamp you stand under
                if (c < 0.04f) continue;
                if (Physics.Linecast(lp, body, out var hit, ~0, QueryTriggerInteraction.Ignore) && !hit.collider.transform.IsChildOf(transform)) continue;
                sum += c;
            }
            // log scale: room corners ~0.3, middle of a lit room ~0.6, under a floodlight 1
            Level = Mathf.Lerp(Level, Mathf.Clamp01(Mathf.Log(1f + sum, 2f) / Mathf.Log(1f + FullBright, 2f)), 0.5f);
        }
    }
}
