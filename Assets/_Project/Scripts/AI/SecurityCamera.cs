// AI-assisted: written with Claude (Anthropic) for Castamere Games, Dec 2026. Reviewed and play-tested in Unity.
// Sweeping CCTV camera: a visible cone of light. Seeing the thief for DetectSeconds raises the alarm.
// A shot breaks it: sparks, a flash, smoke and a dying, flickering light; it keeps spitting sparks afterwards.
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
            // the camera body is baked into the mansion mesh; this box is what a bullet hits
            if (!GetComponent<Collider>()) { var bc = gameObject.AddComponent<BoxCollider>(); bc.size = new Vector3(0.45f, 0.4f, 0.55f); }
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
            if (Broken) return;
            Broken = true; seen = 0f;
            GunFX.Electric(transform.position);
            var a = AudioDirector.I; if (a) a.PlayAt(a.GlassBreak, transform.position, 1f);
            StartCoroutine(Die());
            GameManager.I.Say("Camera down.");
        }

        System.Collections.IEnumerator Die()
        {
            // the lens droops, the light stutters and dies, then the wreck sparks now and then
            PrimeTween.Tween.Rotation(transform, Quaternion.Euler(68f, BaseYaw + 18f, 12f), 0.5f, PrimeTween.Ease.OutBounce);
            cone.color = Hot;
            for (int i = 0; i < 7; i++) { cone.enabled = !cone.enabled; cone.intensity = Random.Range(0.5f, 3f); yield return new WaitForSeconds(Random.Range(0.04f, 0.12f)); }
            cone.enabled = false;
            while (this)
            {
                yield return new WaitForSeconds(Random.Range(1.2f, 3.5f));
                GunFX.Sparks(transform.position, 10);
            }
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
