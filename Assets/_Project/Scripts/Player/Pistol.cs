// AI-assisted: written with Claude (Anthropic) for Castamere Games, Dec 2026. Reviewed and play-tested in Unity.
// Silenced pistol, last resort: three rounds. Left mouse fires. A hit drops a guard (another guard who finds the
// body raises the alarm) or knocks out a camera. The shot is quiet, not silent.
using System;
using PrimeTween;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RobNight
{
    public class Pistol : MonoBehaviour
    {
        public int Ammo = 3;
        public float Range = 60f, Cooldown = 0.7f, NoiseRadius = 5f;
        public static event Action Fired;
        [Header("Viewmodel (optional mesh; falls back to a blocky pistol)")]
        public GameObject ModelPrefab;
        public Vector3 ModelOffset, ModelEuler; public float ModelScale = 1f;
        public string[] HiddenParts = { };
        [Header("First-person hands (optional)")]
        public GameObject HandsPrefab; public float HandsScale = 0.6f;
        public Vector3 HandsRoot = new(0f, -0.2f, 0f);
        public Vector3 GripRPos = new(0f, -0.08f, -0.08f), GripREuler = new(-22f, 0f, -90f);
        public Vector3 GripLPos = new(-0.04f, -0.09f, -0.05f), GripLEuler = new(-17f, 11f, 90f);
        Transform handsRig;
        public Vector3 SuppressorPos = new(0f, 0.02f, 0.2f), MuzzlePos = new(0f, 0.02f, 0.3f);

        PlayerController player;
        Transform model, muzzle, pivot;
        public Vector3 HipPos = new(0.12f, -0.1f, 0.22f), HipEuler = new(0f, -4f, 0f), AdsPos = new(0f, -0.023f, 0.2f);
        /// <summary>0 = hip, 1 = aiming down the sights (right mouse). Read by the camera FOV, mouse look and movement.</summary>
        public static float Aim { get; private set; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { Aim = 0f; }
        Light flash;
        float cool;

        void Start()
        {
            player = GetComponent<PlayerController>();
            BuildModel();
        }

        void Update()
        {
            var gm = GameManager.I; var mouse = Mouse.current;
            bool armed = gm && gm.State == GameState.Playing && !player.Hidden;
            if (pivot) { bool vis = armed || (gm && gm.State == GameState.Paused); pivot.gameObject.SetActive(vis); if (handsRig) handsRig.gameObject.SetActive(vis); }
            cool -= Time.deltaTime;
            bool aiming = armed && mouse != null && mouse.rightButton.isPressed && !player.Running;
            Aim = Mathf.MoveTowards(Aim, aiming ? 1f : 0f, Time.deltaTime * 6f);
            if (pivot)
            {
                float k = Mathf.SmoothStep(0f, 1f, Aim);
                pivot.localPosition = Vector3.Lerp(HipPos, AdsPos, k);
                pivot.localRotation = Quaternion.Slerp(Quaternion.Euler(HipEuler), Quaternion.identity, k);
            }
            if (!armed || mouse == null || !mouse.leftButton.wasPressedThisFrame || cool > 0f) return;
            if (Ammo <= 0) { gm.Say("Click. Out of ammo."); cool = 0.4f; return; }
            Fire();
        }

        void Fire()
        {
            Ammo--; cool = Cooldown;
            Fired?.Invoke();
            Noise.Emit(transform.position, NoiseRadius);
            flash.enabled = true; Tween.Delay(0.05f, () => { if (flash) flash.enabled = false; });
            Tween.PunchLocalRotation(model, new Vector3(-14f, 0f, 0f), 0.25f, frequency: 6);
            Tween.PunchLocalPosition(model, new Vector3(0f, 0.01f, -0.06f), 0.2f, frequency: 6);

            var cam = player.CamPivot;
            if (!Physics.Raycast(cam.position, cam.forward, out var hit, Range, ~0, QueryTriggerInteraction.Ignore)) return;
            var guard = hit.collider.GetComponentInParent<GuardAI>();
            if (guard) { guard.TakeDown(); return; }
            var camera = hit.collider.GetComponentInParent<SecurityCamera>();
            if (camera) camera.Break();
        }

        void BuildModel()
        {
            // a simple blocky pistol with a long suppressor, held bottom right of the view
            var camT = player.CamPivot.GetComponentInChildren<Camera>().transform;
            pivot = new GameObject("PistolPivot").transform; pivot.SetParent(camT, false);
            pivot.localPosition = HipPos; pivot.localRotation = Quaternion.Euler(HipEuler);
            model = new GameObject("Pistol").transform; model.SetParent(pivot, false); model.localScale = Vector3.one * 0.55f;
            var metal = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(0.07f, 0.07f, 0.08f) };
            metal.SetFloat("_Metallic", 0.8f); metal.SetFloat("_Smoothness", 0.55f);
            if (ModelPrefab)
            {
                var m = Instantiate(ModelPrefab, model, false); m.name = "Mesh";
                m.transform.localPosition = ModelOffset; m.transform.localRotation = Quaternion.Euler(ModelEuler); m.transform.localScale = Vector3.one * ModelScale;
                foreach (var c in m.GetComponentsInChildren<Collider>()) Destroy(c);
                foreach (var t in m.GetComponentsInChildren<Transform>(true)) if (System.Array.IndexOf(HiddenParts, t.name) >= 0) t.gameObject.SetActive(false);
            }
            else
            {
                var grip = new Material(metal) { color = new Color(0.12f, 0.09f, 0.07f) }; grip.SetFloat("_Metallic", 0f); grip.SetFloat("_Smoothness", 0.3f);
                Part("Slide", new Vector3(0f, 0.02f, 0.02f), new Vector3(0.032f, 0.036f, 0.2f), metal);
                Part("Grip", new Vector3(0f, -0.05f, -0.05f), new Vector3(0.03f, 0.11f, 0.05f), grip, Quaternion.Euler(-14f, 0f, 0f));
                Part("Guard", new Vector3(0f, -0.018f, 0.0f), new Vector3(0.012f, 0.012f, 0.06f), metal);
            }
            var sup = GameObject.CreatePrimitive(PrimitiveType.Cylinder); sup.name = "Suppressor";
            Destroy(sup.GetComponent<Collider>()); sup.GetComponent<Renderer>().sharedMaterial = metal;
            sup.transform.SetParent(model, false); sup.transform.localPosition = SuppressorPos;
            sup.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); sup.transform.localScale = new Vector3(0.03f, 0.09f, 0.03f);
            muzzle = new GameObject("Muzzle").transform; muzzle.SetParent(model, false); muzzle.localPosition = MuzzlePos;
            flash = muzzle.gameObject.AddComponent<Light>(); flash.type = LightType.Point; flash.range = 4f; flash.intensity = 3f;
            flash.color = new Color(1f, 0.75f, 0.45f); flash.shadows = LightShadows.None; flash.enabled = false;
            foreach (var r in model.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (HandsPrefab)
            {
                handsRig = Instantiate(HandsPrefab, camT, false).transform; handsRig.name = "Hands";
                handsRig.localPosition = HandsRoot; handsRig.localRotation = Quaternion.identity; handsRig.localScale = Vector3.one * HandsScale;
                foreach (var smr in handsRig.GetComponentsInChildren<SkinnedMeshRenderer>())
                { smr.updateWhenOffscreen = true; smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
                var gr = new GameObject("GripR").transform; gr.SetParent(model, false); gr.localPosition = GripRPos; gr.localRotation = Quaternion.Euler(GripREuler);
                var gl = new GameObject("GripL").transform; gl.SetParent(model, false); gl.localPosition = GripLPos; gl.localRotation = Quaternion.Euler(GripLEuler);
                var vh = handsRig.gameObject.AddComponent<ViewHands>(); vh.GripR = gr; vh.GripL = gl; vh.Init(handsRig);
            }
        }

        void Part(string n, Vector3 pos, Vector3 size, Material m, Quaternion? rot = null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube); go.name = n;
            Destroy(go.GetComponent<Collider>()); go.GetComponent<Renderer>().sharedMaterial = m;
            go.transform.SetParent(model, false); go.transform.localPosition = pos; go.transform.localScale = size;
            go.transform.localRotation = rot ?? Quaternion.identity;
        }
    }
}
