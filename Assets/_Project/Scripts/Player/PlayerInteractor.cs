// AI-assisted: written with Claude (Anthropic) for Castamere Games, Dec 2026. Reviewed and play-tested in Unity.
// Look-and-hold interaction: valuables (break the case, steal) and the garden wall (escape).
using PrimeTween;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RobNight
{
    public class PlayerInteractor : MonoBehaviour
    {
        public float Reach = 2.4f;
        public Interactable Current { get; private set; }
        public float Progress { get; private set; }
        PlayerController player;
        Camera cam;
        readonly RaycastHit[] hits = new RaycastHit[16];

        void Awake() { player = GetComponent<PlayerController>(); }

        void Update()
        {
            var gm = GameManager.I;
            if (gm == null || gm.State != GameState.Playing) { if (gm != null && gm.State != GameState.Paused) Progress = 0f; return; }
            if (!cam) cam = player.CamPivot.GetComponentInChildren<Camera>();
            if (player.Hidden || LockpickGame.Active) { Current = null; Progress = 0f; return; }
            var target = Find();
            if (target != Current) { Current = target; Progress = 0f; }
            var kb = Keyboard.current;
            if (Current != null && Current.CanInteract && kb != null && kb.eKey.isPressed)
            {
                Progress += Time.deltaTime / Mathf.Max(0.01f, Current.HoldTime);
                if (Progress >= 1f) { var it = Current; Current = null; Progress = 0f; it.Interact(player); }
            }
            else Progress = Mathf.MoveTowards(Progress, 0f, Time.deltaTime * 2f);
        }

        /// <summary>First interactable along the view ray; glass and frames up to 0.7 m in front of it do not block.</summary>
        Interactable Find()
        {
            var ray = new Ray(cam.transform.position, cam.transform.forward);
            int n = Physics.SphereCastNonAlloc(ray, 0.12f, hits, Reach, ~0, QueryTriggerInteraction.Collide);
            float nearestBlock = float.MaxValue; Interactable best = null; float bestDist = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                var h = hits[i];
                if (h.collider.transform.IsChildOf(transform)) continue;
                var it = h.collider.GetComponentInParent<Interactable>();
                if (it != null && it.isActiveAndEnabled) { if (h.distance < bestDist) { bestDist = h.distance; best = it; } }
                else if (!h.collider.isTrigger && h.distance > 0f) nearestBlock = Mathf.Min(nearestBlock, h.distance);
            }
            return best != null && bestDist <= nearestBlock + 0.7f ? best : null;
        }
    }
}
