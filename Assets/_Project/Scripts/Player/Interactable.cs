// AI-assisted: written with Claude (Anthropic) for Castamere Games, Dec 2026. Reviewed and play-tested in Unity.
// Look-and-hold interaction: valuables (break the case, steal) and the garden wall (escape).
using PrimeTween;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RobNight
{
    public abstract class Interactable : MonoBehaviour
    {
        public abstract string Prompt { get; }
        public virtual float HoldTime => 0.8f;
        public virtual bool CanInteract => true;
        public abstract void Interact(PlayerController player);
    }
}
