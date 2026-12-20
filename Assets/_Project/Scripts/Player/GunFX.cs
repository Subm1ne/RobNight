// AI-assisted: written with Claude (Anthropic) for Castamere Games, Dec 2026. Reviewed and play-tested in Unity.
// Shot effects, all made in code from two Resources materials: muzzle flash and smoke, an ejected brass casing,
// sparks and a scorch mark where the bullet lands (dust and a dark puff on a guard).
using UnityEngine;

namespace RobNight
{
    public static class GunFX
    {
        static Material add, alpha, brass, scorch;
        static void Load()
        {
            // each checked on its own: the brass material is made at runtime and is destroyed when play mode ends, while the
            // statics survive (no domain reload), which left casings with no material (drawn magenta)
            if (!add) add = Resources.Load<Material>("M_FX_Additive");
            if (!alpha) alpha = Resources.Load<Material>("M_FX_Alpha");
            if (!scorch) scorch = Resources.Load<Material>("M_FX_Scorch");
            if (brass) return;
            brass = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(0.75f, 0.55f, 0.2f) };
            brass.SetFloat("_Metallic", 1f); brass.SetFloat("_Smoothness", 0.7f);
        }

        static ParticleSystem Burst(Vector3 pos, Quaternion rot, Material m, int count, float speed, float size, float life, Color c, float spread, float gravity = 0f, Transform parent = null)
        {
            var go = new GameObject("FX"); go.transform.SetPositionAndRotation(pos, rot);
            if (parent) { go.transform.SetParent(parent, true); go.layer = parent.gameObject.layer; }   // muzzle FX stays on the viewmodel layer
            var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.duration = 0.2f; main.loop = false; main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.6f, life);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.4f, speed); main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size);
            main.startColor = c; main.gravityModifier = gravity; main.simulationSpace = ParticleSystemSimulationSpace.World; main.playOnAwake = false;
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            var em = ps.emission; em.rateOverTime = 0f; em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = spread; sh.radius = 0.005f;
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                                              new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.6f, 1, 1.4f));
            var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play(); Object.Destroy(go, life + 0.3f);
            return ps;
        }

        public static void Muzzle(Transform muzzle)
        {
            Load();
            // drawn by the viewmodel camera, like the gun, or the flash would sit off the muzzle (the two cameras differ in FOV)
            int layer = muzzle.gameObject.layer;
            Burst(muzzle.position, muzzle.rotation, add, 6, 1.2f, 0.05f, 0.06f, new Color(1f, 0.75f, 0.4f), 18f).gameObject.layer = layer;          // short hot flash (suppressed)
            Burst(muzzle.position, muzzle.rotation, alpha, 5, 0.35f, 0.06f, 0.9f, new Color(0.6f, 0.6f, 0.62f, 0.35f), 25f, -0.02f).gameObject.layer = layer; // wisp of smoke
        }

        public static void Casing(Vector3 pos, Transform cam)
        {
            Load();
            var c = GameObject.CreatePrimitive(PrimitiveType.Cylinder); c.name = "Casing";
            Object.Destroy(c.GetComponent<Collider>());
            c.transform.localScale = new Vector3(0.009f, 0.011f, 0.009f); c.transform.position = pos; c.transform.rotation = Random.rotation;
            c.GetComponent<Renderer>().sharedMaterial = brass; c.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var bc = c.AddComponent<CapsuleCollider>(); bc.radius = 0.5f;
            var rb = c.AddComponent<Rigidbody>(); rb.mass = 0.01f;
            rb.linearVelocity = cam.right * Random.Range(1.6f, 2.4f) + cam.up * Random.Range(1.4f, 2f) - cam.forward * 0.3f;
            rb.angularVelocity = Random.insideUnitSphere * 25f;
            Object.Destroy(c, 4f);
        }

        /// <summary>A shot-out camera: a burst of sparks, a white flash, glass bits and a column of smoke that lingers.</summary>
        public static void Electric(Vector3 pos)
        {
            Load();
            Burst(pos, Quaternion.LookRotation(Vector3.down), add, 45, 5f, 0.03f, 0.7f, new Color(1f, 0.85f, 0.45f), 80f, 1.6f);
            Burst(pos, Quaternion.LookRotation(Vector3.down), add, 14, 2.5f, 0.06f, 0.25f, new Color(0.55f, 0.75f, 1f), 90f, 0.4f);
            Burst(pos, Quaternion.LookRotation(Vector3.up), alpha, 18, 0.5f, 0.35f, 4f, new Color(0.2f, 0.2f, 0.22f, 0.55f), 25f, -0.04f);
            var lg = new GameObject("CamFlash"); lg.transform.position = pos;
            var l = lg.AddComponent<Light>(); l.type = LightType.Point; l.range = 7f; l.intensity = 8f; l.color = new Color(0.8f, 0.9f, 1f); l.shadows = LightShadows.None;
            PrimeTween.Tween.LightIntensity(l, 0f, 0.35f, PrimeTween.Ease.OutQuad).OnComplete(() => { if (lg) Object.Destroy(lg); });
        }

        public static void Sparks(Vector3 pos, int n)
        {
            Load();
            Burst(pos, Quaternion.LookRotation(Vector3.down), add, n, 3f, 0.025f, 0.5f, new Color(1f, 0.8f, 0.4f), 70f, 1.6f);
        }

        public static void Impact(RaycastHit hit, bool flesh)
        {
            Load();
            var rot = Quaternion.LookRotation(hit.normal);
            if (flesh) { Burst(hit.point, rot, alpha, 10, 1.2f, 0.08f, 0.5f, new Color(0.25f, 0.03f, 0.03f, 0.8f), 35f, 0.6f); return; }
            Burst(hit.point, rot, add, 12, 3.5f, 0.02f, 0.35f, new Color(1f, 0.7f, 0.35f), 40f, 1.2f);                   // sparks
            Burst(hit.point, rot, alpha, 6, 0.6f, 0.12f, 1.1f, new Color(0.55f, 0.5f, 0.45f, 0.45f), 30f, -0.05f);       // dust
            if (scorch)
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad); q.name = "BulletHole"; Object.Destroy(q.GetComponent<Collider>());
                q.transform.SetPositionAndRotation(hit.point + hit.normal * 0.004f, Quaternion.LookRotation(-hit.normal) * Quaternion.Euler(0, 0, Random.Range(0f, 360f)));
                q.transform.localScale = Vector3.one * Random.Range(0.05f, 0.07f);
                q.transform.SetParent(hit.collider.transform, true);
                var r = q.GetComponent<Renderer>(); r.sharedMaterial = scorch; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                Object.Destroy(q, 40f);
            }
        }
    }
}
