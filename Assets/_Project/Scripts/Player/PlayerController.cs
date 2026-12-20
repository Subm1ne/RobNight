// AI-assisted: written with Claude (Anthropic) for Castamere Games, Dec 2026. Reviewed and play-tested in Unity.
// First-person thief: walk, run (noisy), crouch (quiet, harder to see), mouse look, footstep noise for the guards.
using UnityEngine;
using UnityEngine.InputSystem;

namespace RobNight
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        public Transform CamPivot;
        /// <summary>A footstep landed: 0.3 crouched, 0.6 walking, 1 running (sound, camera).</summary>
        public static event System.Action<float> Step;
        public float WalkSpeed = 2.9f, RunSpeed = 5.2f, CrouchSpeed = 1.5f;
        public float StandHeight = 1.75f, CrouchHeight = 1.05f;
        public float Gravity = -20f, MouseSensitivity = 0.1f, JumpHeight = 1.0f;

        public bool Crouching { get; private set; }
        /// <summary>Inside a wardrobe or behind curtains: guards cannot see you, you cannot move.</summary>
        public bool Hidden => hideSpot != null;
        /// <summary>Crouched inside a bush: guards cannot see you unless they are right next to you.</summary>
        public bool Concealed { get; private set; }
        public bool Running { get; private set; }
        public float Speed { get; private set; }
        bool airborne;
        Vector2 recoil;

        /// <summary>Gun kick: the view jumps up (and a little sideways) and settles back on its own.</summary>
        public void Kick(float up, float side) { recoil += new Vector2(up, side); pitch -= up * 0.25f; }

        /// <summary>Jump if standing on the ground and not crouched.</summary>
        public bool TryJump(bool grounded)
        {
            if (!grounded || Crouching || hideSpot != null) return false;
            yVelocity = Mathf.Sqrt(2f * JumpHeight * -Gravity); airborne = true; return true;
        }
        public Vector3 HeadPosition => CamPivot.position;
        public Vector3 ChestPosition => transform.position + Vector3.up * (cc.height * 0.6f);

        CharacterController cc;
        Vector3 planar;
        float pitch, yVelocity, noiseTimer, bob;
        bool crouchToggle;
        HideSpot hideSpot;
        float hideYaw;

        void Awake() { cc = GetComponent<CharacterController>(); }

        void Update()
        {
            var gm = GameManager.I;
            if (gm == null || gm.State != GameState.Playing) return;
            var kb = Keyboard.current; var mouse = Mouse.current;
            if (kb == null || mouse == null) return;
            if (LockpickGame.Active) return;   // hands busy with the lock; the minigame reads the keys
            if (InTransit) return;             // stepping into or out of a hiding place

            // look
            var md = mouse.delta.ReadValue() * MouseSensitivity * GameSettings.MouseScale * (1f - Pistol.Aim * 0.45f);
            if (hideSpot != null)
            {
                // peeking out of the hiding place: limited look, E leaves
                hideYaw = Mathf.Clamp(hideYaw + md.x, -55f, 55f);
                transform.rotation = Quaternion.Euler(0f, hideSpot.Yaw + hideYaw, 0f);
                pitch = Mathf.Clamp(pitch - md.y, -35f, 35f);
                CamPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
                Speed = 0f; Concealed = false;
                if (kb.eKey.wasPressedThisFrame) hideSpot.Exit(this);
                if (kb.escapeKey.wasPressedThisFrame) gm.TogglePause();
                return;
            }
            transform.Rotate(0f, md.x, 0f);
            pitch = Mathf.Clamp(pitch - md.y, -82f, 82f);

            // crouch: C toggles, Ctrl holds; cannot stand up under a table
            if (kb.cKey.wasPressedThisFrame) crouchToggle = !crouchToggle;
            bool wantCrouch = crouchToggle || kb.leftCtrlKey.isPressed;
            if (!wantCrouch && Crouching && Physics.SphereCast(transform.position + Vector3.up * 0.5f, cc.radius * 0.9f, Vector3.up, out _,
                    StandHeight - 0.5f, ~0, QueryTriggerInteraction.Ignore)) wantCrouch = true;
            Crouching = wantCrouch;

            // move
            Vector2 input = Vector2.zero;
            if (kb.wKey.isPressed) input.y += 1; if (kb.sKey.isPressed) input.y -= 1;
            if (kb.dKey.isPressed) input.x += 1; if (kb.aKey.isPressed) input.x -= 1;
            input = Vector2.ClampMagnitude(input, 1f);
            Running = kb.leftShiftKey.isPressed && input.y > 0.1f && !Crouching;
            float target = (Crouching ? CrouchSpeed : Running ? RunSpeed : WalkSpeed) * (1f - Pistol.Aim * 0.35f);
            var wish = (transform.right * input.x + transform.forward * input.y) * target;
            // quick start, near-instant stop: letting go of the keys must not leave the thief drifting
            planar = Vector3.MoveTowards(planar, wish, (wish.sqrMagnitude > planar.sqrMagnitude ? 22f : 60f) * Time.deltaTime);

            bool grounded = cc.isGrounded;
            if (grounded && yVelocity < 0f)
            {
                if (airborne && yVelocity < -6f) { Noise.Emit(transform.position, 4f); Step?.Invoke(0.9f); }   // a heavy landing is heard
                airborne = false; yVelocity = -2f;
            }
            if (kb.spaceKey.wasPressedThisFrame) TryJump(grounded);
            if (!grounded) airborne = true;
            yVelocity += Gravity * Time.deltaTime;
            cc.Move((planar + Vector3.up * yVelocity) * Time.deltaTime);
            Speed = new Vector3(cc.velocity.x, 0f, cc.velocity.z).magnitude;
            Concealed = Crouching && Bush.Contains(transform.position);

            // body and camera height
            float h = Mathf.MoveTowards(cc.height, Crouching ? CrouchHeight : StandHeight, 4f * Time.deltaTime);
            cc.height = h; cc.center = Vector3.up * (h * 0.5f);
            bob += Speed * Time.deltaTime * (Running ? 1.9f : 2.3f);
            float bobY = Speed > 0.2f ? Mathf.Sin(bob * Mathf.PI) * (Running ? 0.045f : 0.025f) : 0f;
            CamPivot.localPosition = new Vector3(0f, h - 0.13f + bobY, 0f);
            recoil = Vector2.Lerp(recoil, Vector2.zero, 9f * Time.deltaTime);
            CamPivot.localRotation = Quaternion.Euler(pitch - recoil.x, recoil.y, Mathf.Sin(bob * Mathf.PI * 0.5f) * (Running ? 0.6f : 0f));

            // footsteps the guards can hear
            noiseTimer -= Time.deltaTime;
            if (Speed > 0.5f && noiseTimer <= 0f)
            {
                noiseTimer = Running ? 0.32f : Crouching ? 0.62f : 0.48f;
                float radius = Running ? 11f : Crouching ? 0f : 3.2f;
                if (radius > 0f) Noise.Emit(transform.position, radius);
                Step?.Invoke(Running ? 1f : Crouching ? 0.3f : 0.6f);
            }

            if (kb.escapeKey.wasPressedThisFrame) gm.TogglePause();
        }

        /// <summary>True while the step-in / step-out move of a hiding place plays.</summary>
        public bool InTransit { get; private set; }

        public void EnterHide(HideSpot spot)
        {
            if (InTransit) return;
            InTransit = true; hideYaw = 0f; planar = Vector3.zero; cc.enabled = false;
            // step in, turn round to face out, then the doors close (you count as hidden once inside)
            float startPitch = pitch;
            PrimeTween.Tween.Position(transform, spot.Inside, 0.55f, PrimeTween.Ease.InOutQuad);
            PrimeTween.Tween.Rotation(transform, Quaternion.Euler(0f, spot.Yaw, 0f), 0.55f, PrimeTween.Ease.InOutQuad);
            PrimeTween.Tween.Custom(startPitch, 0f, 0.55f, v => { pitch = v; CamPivot.localRotation = Quaternion.Euler(v, 0f, 0f); });
            PrimeTween.Tween.LocalPositionY(CamPivot, StandHeight - 0.13f, 0.55f).OnComplete(this, p => { p.hideSpot = spot; p.InTransit = false; });
        }

        public void LeaveHide(Vector3 at, float yaw)
        {
            if (InTransit) return;
            InTransit = true; hideSpot = null;
            PrimeTween.Tween.Position(transform, at, 0.4f, PrimeTween.Ease.OutQuad);
            PrimeTween.Tween.Rotation(transform, Quaternion.Euler(0f, yaw, 0f), 0.4f, PrimeTween.Ease.OutQuad)
                .OnComplete(this, p => { p.InTransit = false; p.Place(at, yaw); });
        }

        /// <summary>Instant teleport (spawn), keeps the CharacterController in sync.</summary>
        public void Place(Vector3 position, float yaw)
        {
            cc.enabled = false; transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f)); cc.enabled = true;
            pitch = 0f; planar = Vector3.zero;
        }
    }
}
