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
        /// <summary>Bright on purpose: the moving red pool is the camera's view and must stand out from the house lights.</summary>
        public float PoolBrightness = 2.6f;   // red reads darker than white, so a little stronger
        float ConeIntensity;
        float seen, cooldown, phase;
        public bool Broken { get; private set; }
        static readonly Color Idle = new(1f, 0.1f, 0.07f), Hot = new(1f, 0.02f, 0.01f);

        readonly System.Collections.Generic.List<Light> floods = new();

        void Awake()
        {
            // a floodlight hung beside the camera would read as the camera's own pool of light while it stood still and
            // outlived the camera: it turns with the camera and dies with it instead (Awake, before LightCuller lists lights)
            foreach (var l in FindObjectsByType<Light>())
                if (l.type == LightType.Spot && !l.GetComponentInParent<SecurityCamera>() && Vector3.Distance(l.transform.position, transform.position) < 2f)
                { l.transform.SetParent(transform, true); l.transform.rotation = transform.rotation; l.intensity *= 0.35f; floods.Add(l); }   // dimmed so the camera's own pool stays the bright one
        }

        void Start()
        {
            phase = Random.value * 10f;
            var go = new GameObject("Cone"); go.transform.SetParent(transform, false);
            cone = go.AddComponent<Light>();
            // light falls off with distance squared: scale by how far the floor is, so every camera's pool is equally bright
            float d = Physics.Raycast(transform.position + transform.forward * 0.6f, transform.forward, out var hit, 30f, ~0, QueryTriggerInteraction.Ignore) ? hit.distance + 0.6f : Range;
            ConeIntensity = PoolBrightness * d * d;
            // the lit pool IS the watched area: same angle as the check in Sees, a hard edge, shadows so cover shows as a gap,
            // and a range that reaches the far edge of the pool (the ray along the cone's upper edge)
            float dFar = d;
            foreach (float sweep in new[] { -SweepAngle, 0f, SweepAngle })   // farthest surface on the cone's rim, over the whole sweep
                for (int k = 0; k < 8; k++)
                {
                    var dir = Quaternion.Euler(Tilt, BaseYaw + sweep, 0f) * Quaternion.AngleAxis(k * 45f, Vector3.forward)
                              * Quaternion.AngleAxis(ConeAngle * 0.5f, Vector3.right) * Vector3.forward;
                    if (Physics.Raycast(transform.position + dir * 0.6f, dir, out var rim, 25f, ~0, QueryTriggerInteraction.Ignore)) dFar = Mathf.Max(dFar, rim.distance + 0.6f);
                }
            cone.type = LightType.Spot; cone.range = dFar * 1.1f; cone.spotAngle = ConeAngle; cone.innerSpotAngle = ConeAngle * 0.92f;
            cone.shadows = LightShadows.Hard; cone.shadowResolution = UnityEngine.Rendering.LightShadowResolution.Low; cone.shadowBias = 0.05f;
            // the red pool of light on the floor is what the camera sees; it grows brighter and pulses as the camera grows sure
            cone.intensity = ConeIntensity; cone.color = Idle;
            // the camera body is baked into the mansion mesh; this box is what a bullet hits
            if (!GetComponent<Collider>()) { var bc = gameObject.AddComponent<BoxCollider>(); bc.size = new Vector3(0.4f, 0.4f, 0.6f); bc.center = new Vector3(0f, 0f, 0.22f); }
            BuildModel();
        }

        static Material bodyMat, lensMat, ledMat;
        Light led; Renderer ledR;

        /// <summary>A white CCTV housing on a wall bracket that turns with the sweep; a red LED blinks while it watches.</summary>
        void BuildModel()
        {
            if (!bodyMat)
            {
                var lit = Shader.Find("Universal Render Pipeline/Lit");
                bodyMat = new Material(lit) { color = new Color(0.86f, 0.86f, 0.84f) }; bodyMat.SetFloat("_Smoothness", 0.55f); bodyMat.EnableKeyword("_EMISSION"); bodyMat.SetColor("_EmissionColor", new Color(0.42f, 0.42f, 0.4f));   // glows so it reads at night
                lensMat = new Material(lit) { color = new Color(0.03f, 0.03f, 0.035f) }; lensMat.SetFloat("_Smoothness", 0.9f);
                ledMat = new Material(lit) { color = Color.black }; ledMat.EnableKeyword("_EMISSION"); ledMat.SetColor("_EmissionColor", new Color(4f, 0.15f, 0.1f));
            }
            var mount = Part(PrimitiveType.Cube, transform.parent, transform.position, transform.rotation, new Vector3(0.16f, 0.2f, 0.05f), bodyMat);
            mount.transform.rotation = Quaternion.Euler(0f, BaseYaw, 0f);
            Part(PrimitiveType.Cube, transform, Vector3.zero, Quaternion.identity, new Vector3(0.05f, 0.05f, 0.18f), bodyMat, local: true).transform.localPosition = new Vector3(0f, 0.02f, 0.08f);
            Part(PrimitiveType.Cube, transform, new Vector3(0f, 0.04f, 0.28f), Quaternion.identity, new Vector3(0.15f, 0.14f, 0.34f), bodyMat, local: true);
            Part(PrimitiveType.Cube, transform, new Vector3(0f, 0.12f, 0.3f), Quaternion.identity, new Vector3(0.19f, 0.02f, 0.42f), bodyMat, local: true);   // sun hood
            Part(PrimitiveType.Cylinder, transform, new Vector3(0f, 0.04f, 0.46f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.09f, 0.025f, 0.09f), lensMat, local: true);
            var l = Part(PrimitiveType.Sphere, transform, new Vector3(0.05f, 0.09f, 0.45f), Quaternion.identity, Vector3.one * 0.022f, ledMat, local: true);
            ledR = l.GetComponent<Renderer>();
            led = l.AddComponent<Light>(); led.type = LightType.Point; led.color = new Color(1f, 0.15f, 0.1f); led.range = 2.2f; led.intensity = 1.8f; led.shadows = LightShadows.None;
        }

        static GameObject Part(PrimitiveType t, Transform parent, Vector3 pos, Quaternion rot, Vector3 scale, Material m, bool local = false)
        {
            var g = GameObject.CreatePrimitive(t); g.name = "CamPart"; Object.Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(parent, false);
            if (local) { g.transform.localPosition = pos; g.transform.localRotation = rot; } else g.transform.SetPositionAndRotation(pos, rot);
            g.transform.localScale = scale; var r = g.GetComponent<Renderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return g;
        }

        void Update()
        {
            if (led) { bool on = !Broken && (Heat > 0.05f ? Mathf.Repeat(Time.time * 6f, 1f) < 0.5f : Mathf.Repeat(Time.time * 0.8f, 1f) < 0.15f); led.enabled = on; ledR.enabled = on; }
            if (Broken) return;
            float yaw = BaseYaw + Mathf.Sin((Time.time + phase) * SweepSpeed) * SweepAngle;
            transform.rotation = Quaternion.Euler(Tilt, yaw, 0f);
            var gm = GameManager.I;
            if (gm == null || gm.State != GameState.Playing) return;
            cooldown -= Time.deltaTime;
            if (!gm.InGrace && Sees(gm.Player)) seen += Time.deltaTime * GameSettings.AwarenessScale * LightMeter.Exposure; else seen = Mathf.Max(0f, seen - Time.deltaTime * 0.5f);
            float heat = Mathf.Clamp01(seen / DetectSeconds);
            float h = gm.Alarm ? 1f : heat;
            cone.color = Color.Lerp(Idle, Hot, h);
            cone.intensity = ConeIntensity * (1f + h * (1.2f + 0.5f * Mathf.Sin(Time.time * 14f)));   // brighter and pulsing as it fills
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
            for (int i = 0; i < 7; i++)
            {
                cone.enabled = !cone.enabled; cone.intensity = ConeIntensity * Random.Range(0.1f, 0.6f);
                foreach (var f in floods) f.enabled = cone.enabled;
                yield return new WaitForSeconds(Random.Range(0.04f, 0.12f));
            }
            cone.enabled = false; foreach (var f in floods) f.enabled = false;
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
            // the thief is seen exactly when his feet stand in the lit pool: inside the light's cone and range, light not blocked
            var feet = p.transform.position + Vector3.up * 0.1f;
            var to = feet - transform.position;
            if (to.magnitude > cone.range) return false;
            if (Vector3.Angle(transform.forward, to) > cone.spotAngle * 0.5f) return false;
            if (!Physics.Linecast(transform.position + to.normalized * 0.4f, feet, out var hit, ~0, QueryTriggerInteraction.Ignore)) return true;
            return hit.collider.transform.IsChildOf(p.transform);
        }
    }
}
