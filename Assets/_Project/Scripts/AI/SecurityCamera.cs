// AI-assisted: written with Claude (Anthropic) for Castamere Games, Dec 2026. Reviewed and play-tested in Unity.
// Sweeping CCTV camera: a visible cone of light. Seeing the thief for one second raises the alarm.
using UnityEngine;

namespace RobNight
{
    public class SecurityCamera : MonoBehaviour
    {
        public float SweepAngle = 35f, SweepSpeed = 0.35f, Range = 13f, ConeAngle = 46f, Tilt = 32f, DetectSeconds = 1.6f;
        public float BaseYaw;
        Light cone;
        float seen, cooldown, phase;
        public bool Broken { get; private set; }
        static readonly Color Idle = new(0.75f, 0.85f, 1f), Hot = new(1f, 0.15f, 0.1f);

        void Start()
        {
            phase = Random.value * 10f;
            var go = new GameObject("Cone"); go.transform.SetParent(transform, false);
            cone = go.AddComponent<Light>();
            cone.type = LightType.Spot; cone.range = Range; cone.spotAngle = ConeAngle + 8f; cone.innerSpotAngle = ConeAngle * 0.6f;
            cone.intensity = 2.2f; cone.color = Idle; cone.shadows = LightShadows.None;
            if (!GetComponent<CameraFootprint>()) gameObject.AddComponent<CameraFootprint>();
        }

        void Update()
        {
            if (Broken) return;
            float yaw = BaseYaw + Mathf.Sin((Time.time + phase) * SweepSpeed) * SweepAngle;
            transform.rotation = Quaternion.Euler(Tilt, yaw, 0f);
            var gm = GameManager.I;
            if (gm == null || gm.State != GameState.Playing) return;
            cooldown -= Time.deltaTime;
            if (Sees(gm.Player)) seen += Time.deltaTime * GameSettings.AwarenessScale * LightMeter.Exposure; else seen = Mathf.Max(0f, seen - Time.deltaTime * 0.5f);
            float heat = Mathf.Clamp01(seen / DetectSeconds);
            cone.color = Color.Lerp(Idle, Hot, gm.Alarm ? 1f : heat);
            if (seen >= DetectSeconds && cooldown <= 0f)
            {
                cooldown = 12f; seen = 0f;
                gm.RaiseAlarm(gm.Player.transform.position);
            }
        }

        public void Break()
        {
            Broken = true; seen = 0f; cone.enabled = false;
            transform.rotation = Quaternion.Euler(70f, BaseYaw, 0f);
            GameManager.I.Say("Camera knocked out.");
        }

        /// <summary>0..1 how close this camera is to raising the alarm (HUD markers).</summary>
        public float Heat => Mathf.Clamp01(seen / DetectSeconds);

        bool Sees(PlayerController p)
        {
            if (!p || !p.gameObject.activeInHierarchy) return false;
            var to = p.ChestPosition - transform.position;
            if (to.magnitude > Range * (p.Crouching ? 0.8f : 1f)) return false;
            if (Vector3.Angle(transform.forward, to) > ConeAngle * 0.5f) return false;
            if (!Physics.Linecast(transform.position + to.normalized * 0.4f, p.ChestPosition, out var hit, ~0, QueryTriggerInteraction.Ignore)) return true;
            return hit.collider.transform.IsChildOf(p.transform);
        }
    }
}
