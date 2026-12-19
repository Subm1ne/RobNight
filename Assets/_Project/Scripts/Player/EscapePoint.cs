// AI-assisted: written with Claude (Anthropic) for Castamere Games, Dec 2026. Reviewed and play-tested in Unity.
// Look-and-hold interaction: valuables (break the case, steal) and the garden wall (escape).
using PrimeTween;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RobNight
{
    public class EscapePoint : Interactable
    {
        public override bool CanInteract => GameManager.I.Stolen >= GameManager.I.Quota;
        public override float HoldTime => 1.4f;
        public override string Prompt => CanInteract
            ? "Hold E  -  climb over the wall and escape"
            : $"You need at least {GameManager.I.Quota} valuables before you leave  ({GameManager.I.Stolen}/{GameManager.I.Quota})";
        public override void Interact(PlayerController player) => GameManager.I.End(EndReason.Escaped);
    }
}
