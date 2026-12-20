// AI-assisted: written with Claude (Anthropic) for Castamere Games, Dec 2026. Reviewed and play-tested in Unity.
// Silenced pistol: 8-round magazine plus spares, R reloads. Left mouse fires, right mouse aims. A hit drops a guard
// (another guard who finds the body raises the alarm) or knocks out a camera. The shot is quiet, not silent.
// Feel: camera kick, gun recoil, muzzle flash and smoke, ejected casing, sparks and bullet holes, hit marker.
using System;
using PrimeTween;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

namespace RobNight
{
    public class Pistol : MonoBehaviour
    {
        public int Ammo = 8, MagSize = 8, Reserve = 16;
        public float Range = 60f, Cooldown = 0.28f, NoiseRadius = 5f, ReloadSeconds = 1.3f, AimSpeed = 14f;
        public static event Action Fired;
        public static event Action Reloading;
        /// <summary>Raised after a shot lands: true when it hit a guard or camera.</summary>
        public static event Action<bool> Hit;
        public bool IsReloading { get; private set; }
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
        [Header("First-person body (preferred over the hands rig)")]
        public GameObject BodyPrefab; public RuntimeAnimatorController BodyController;
        public float ViewScale = 0.55f;
        public Color BodyTint = new(0.16f, 0.16f, 0.17f);                         // pistol model scale under the camera
        public Vector3 BodyHeadOffset = new(0f, -0.07f, -0.16f);   // where the body's head bone sits, camera space
        public Vector3 SuppressorPos = new(0f, 0.02f, 0.2f), MuzzlePos = new(0f, 0.02f, 0.3f);

        PlayerController player;
        Transform model, muzzle, pivot;
        public Vector3 HipPos = new(0.18f, -0.16f, 0.45f), HipEuler = new(0f, -4f, 0f), AdsPos = new(0f, -0.064f, 0.42f);
        [Header("Viewmodel camera: the gun and hands draw on their own layer, through an overlay camera with a fixed FOV")]
        public float ViewmodelFov = 45f;
        [Header("Movement feel")]
        public float BobAmount = 0.012f, BobSpeed = 1.9f, SwayAmount = 0.0016f, SwayMax = 0.035f;
        Vector3 sway; float bobPhase, bobWeight;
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
            bool armed = gm && gm.State == GameState.Playing && !player.Hidden && !player.InTransit && !LockpickGame.Active;
            if (pivot) { bool vis = armed || (gm && gm.State == GameState.Paused); pivot.gameObject.SetActive(vis); if (handsRig) handsRig.gameObject.SetActive(vis); }
            cool -= Time.deltaTime;
            bool aiming = armed && mouse != null && mouse.rightButton.isPressed && !player.Running && !IsReloading;
            Aim = Mathf.MoveTowards(Aim, aiming ? 1f : 0f, Time.deltaTime * AimSpeed);
            var kb = Keyboard.current;
            if (armed && kb != null && kb.rKey.wasPressedThisFrame) StartReload();
            if (pivot)
            {
                float k = Mathf.SmoothStep(0f, 1f, Aim);
                // walking bob (a figure eight, stronger when running, nearly gone while aiming) and a lag behind mouse turns
                float speed01 = player.Speed / player.WalkSpeed;
                bobWeight = Mathf.MoveTowards(bobWeight, Mathf.Clamp01(speed01), Time.deltaTime * 4f);
                bobPhase += Time.deltaTime * BobSpeed * Mathf.Max(1f, speed01) * Mathf.PI * 2f;
                float amp = BobAmount * bobWeight * Mathf.Lerp(1f, 0.15f, k) * (player.Running ? 1.6f : 1f);
                var bob = new Vector3(Mathf.Sin(bobPhase) * amp, -Mathf.Abs(Mathf.Cos(bobPhase)) * amp, 0f);
                var md = armed && mouse != null ? mouse.delta.ReadValue() : Vector2.zero;
                var swayTarget = Vector3.ClampMagnitude(new Vector3(-md.x, -md.y, 0f) * SwayAmount * Mathf.Lerp(1f, 0.25f, k), SwayMax);
                sway = Vector3.Lerp(sway, swayTarget, Time.deltaTime * 9f);
                pivot.localPosition = Vector3.Lerp(HipPos, AdsPos, k) + bob + sway;
                pivot.localRotation = Quaternion.Slerp(Quaternion.Euler(HipEuler), Quaternion.identity, k)
                                      * Quaternion.Euler(sway.y * 220f, -sway.x * 220f, Mathf.Sin(bobPhase) * amp * 120f);
            }
            if (!armed || mouse == null || !mouse.leftButton.wasPressedThisFrame || cool > 0f || IsReloading) return;
            if (Ammo <= 0) { if (Reserve > 0) StartReload(); else { gm.Say("Click. Out of ammo."); cool = 0.4f; } return; }
            Fire();
        }

        void Fire()
        {
            Ammo--; cool = Cooldown;
            Fired?.Invoke();
            Noise.Emit(transform.position, NoiseRadius);
            flash.enabled = true; Tween.Delay(0.05f, () => { if (flash) flash.enabled = false; });
            Tween.StopAll(model);
            model.localRotation = Quaternion.identity; model.localPosition = Vector3.zero;
            Tween.PunchLocalRotation(model, new Vector3(-16f - 6f * (1f - Aim), UnityEngine.Random.Range(-3f, 3f), UnityEngine.Random.Range(-4f, 4f)), 0.3f, frequency: 4);
            Tween.PunchLocalPosition(model, new Vector3(0f, 0.012f, -0.09f), 0.22f, frequency: 4);
            player.Kick(Mathf.Lerp(2.6f, 1.6f, Aim), UnityEngine.Random.Range(-0.7f, 0.7f));
            GunFX.Muzzle(muzzle);
            GunFX.Casing(model.TransformPoint(new Vector3(0.03f, 0.05f, 0.02f)), player.CamPivot);

            var cam = player.CamPivot;
            // hip fire is a little loose, aimed fire is dead on
            var dir = (cam.forward + (Vector3)(UnityEngine.Random.insideUnitCircle * 0.018f * (1f - Aim))).normalized;
            if (!Physics.Raycast(cam.position, dir, out var hit, Range, ~0, QueryTriggerInteraction.Ignore)) return;
            var guard = hit.collider.GetComponentInParent<GuardAI>();
            if (guard) { GunFX.Impact(hit, true); guard.TakeDown(); Hit?.Invoke(true); return; }
            var camera = hit.collider.GetComponentInParent<SecurityCamera>();
            GunFX.Impact(hit, false);
            if (camera) { camera.Break(); Hit?.Invoke(true); } else Hit?.Invoke(false);
        }

        void StartReload()
        {
            if (IsReloading || Reserve <= 0 || Ammo >= MagSize) return;
            IsReloading = true; Reloading?.Invoke();
            // dip the gun out of view, swap the magazine, bring it back
            Tween.LocalRotation(model, Quaternion.Euler(35f, -20f, 40f), ReloadSeconds * 0.35f, Ease.OutQuad)
                .Chain(Tween.Delay(ReloadSeconds * 0.3f))
                .Chain(Tween.LocalRotation(model, Quaternion.identity, ReloadSeconds * 0.35f, Ease.OutBack))
                .OnComplete(() => { int take = Mathf.Min(MagSize - Ammo, Reserve); Ammo += take; Reserve -= take; IsReloading = false; });
        }

        void BuildModel()
        {
            // a simple blocky pistol with a long suppressor, held bottom right of the view
            var camT = player.CamPivot.GetComponentInChildren<Camera>().transform;
            pivot = new GameObject("WeaponHolder").transform; pivot.SetParent(camT, false);
            pivot.localPosition = HipPos; pivot.localRotation = Quaternion.Euler(HipEuler);
            model = new GameObject("Pistol").transform; model.SetParent(pivot, false); model.localScale = Vector3.one * ViewScale;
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
            SetupViewmodelCamera(camT.GetComponent<Camera>());
            if (BodyPrefab)
            {
                var gr = new GameObject("GripR").transform; gr.SetParent(model, false); gr.localPosition = GripRPos; gr.localRotation = Quaternion.Euler(GripREuler);
                var gl = new GameObject("GripL").transform; gl.SetParent(model, false); gl.localPosition = GripLPos; gl.localRotation = Quaternion.Euler(GripLEuler);
                var body = Instantiate(BodyPrefab, camT, false); body.name = "ViewBody"; handsRig = body.transform;
                var an = body.GetComponent<Animator>() ?? body.AddComponent<Animator>();
                an.runtimeAnimatorController = BodyController; an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                foreach (var r in body.GetComponentsInChildren<Renderer>())
                { foreach (var m in r.materials) if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", BodyTint);   // black clothes and gloves
                  r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; if (r is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = true; }
                foreach (var c in body.GetComponentsInChildren<Collider>()) Destroy(c);
                var head = an.GetBoneTransform(HumanBodyBones.Head);
                body.transform.localRotation = Quaternion.identity; body.transform.localPosition = Vector3.zero;
                if (head) body.transform.localPosition = BodyHeadOffset - camT.InverseTransformPoint(head.position);
                foreach (var leg in new[] { HumanBodyBones.LeftUpperLeg, HumanBodyBones.RightUpperLeg }) { var b = an.GetBoneTransform(leg); if (b) b.localScale = Vector3.one * 0.001f; }
                var vb = body.AddComponent<ViewBody>(); vb.GripR = gr; vb.GripL = gl; vb.HeadOffset = BodyHeadOffset;
            }
            else if (HandsPrefab)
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

        void SetupViewmodelCamera(Camera main)
        {
            int layer = LayerMask.NameToLayer("Viewmodel"); if (layer < 0 || !main) return;
            foreach (var t in pivot.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
            if (handsRig) foreach (var t in handsRig.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
            main.cullingMask &= ~(1 << layer);
            var go = new GameObject("ViewmodelCamera"); go.transform.SetParent(main.transform, false);
            var vc = go.AddComponent<Camera>(); vc.fieldOfView = ViewmodelFov; vc.nearClipPlane = 0.01f; vc.farClipPlane = 3f; vc.cullingMask = 1 << layer;
            var vd = vc.GetUniversalAdditionalCameraData(); vd.renderType = CameraRenderType.Overlay; vd.renderShadows = false; vd.renderPostProcessing = true;
            var md = main.GetUniversalAdditionalCameraData(); if (!md.cameraStack.Contains(vc)) md.cameraStack.Add(vc);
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
