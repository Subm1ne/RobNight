// AI-assisted: written with Claude (Anthropic) for Castamere Games, Dec 2026. Reviewed and play-tested in Unity.
// Exterior door: solid and carved out of the guards' NavMesh until the thief picks the lock (E starts the
// lock-picking minigame, LockpickGame.cs). Then the leaves swing open (PrimeTween) and it stays open.
using PrimeTween;
using UnityEngine;
using UnityEngine.AI;

namespace RobNight
{
    public class LockedDoor : Interactable
    {
        public string Label = "back door";
        public float PickSeconds = 3.5f;
        public Transform[] Leaves;
        public float[] OpenAngles;
        public bool IsOpen { get; private set; }

        public override string Prompt => $"E  -  pick the lock of the {Label}";
        public override float HoldTime => 0.15f;
        public override bool CanInteract => !IsOpen && !LockpickGame.Active;

        public override void Interact(PlayerController player) => LockpickGame.Begin(this, player);

        /// <summary>The lock is picked: swing the door open for good.</summary>
        public void Open()
        {
            if (IsOpen) return;
            IsOpen = true;
            Noise.Emit(transform.position, 3f);
            foreach (var c in GetComponents<Collider>()) c.enabled = false;
            var ob = GetComponent<NavMeshObstacle>(); if (ob) ob.enabled = false;
            for (int i = 0; i < Leaves.Length; i++)
                Tween.LocalRotation(Leaves[i], Quaternion.Euler(0f, OpenAngles[i], 0f), 0.9f, Ease.OutCubic);
            GameManager.I.Say($"The {Label} is open.");
            enabled = false;
        }
    }
}
