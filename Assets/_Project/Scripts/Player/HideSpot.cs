// AI-assisted: written with Claude (Anthropic) for Castamere Games, Dec 2026. Reviewed and play-tested in Unity.
// Wardrobe or curtains the thief can step into. Hold E to hide, E again to come out. Guards cannot see inside,
// but one who is chasing you and watches you climb in will pull you out.
using UnityEngine;

namespace RobNight
{
    public class HideSpot : Interactable
    {
        public string Label = "wardrobe";
        public Vector3 Inside;          // world position of the feet while hidden
        public float Yaw;               // facing while hidden (out of the hiding place)
        public Vector3 ExitPoint;       // where you step out to

        public override string Prompt => $"Hold E  -  hide in the {Label}";
        public override float HoldTime => 0.45f;
        public override bool CanInteract => GameManager.I && GameManager.I.Player && !GameManager.I.Player.Hidden;

        public override void Interact(PlayerController player)
        {
            player.EnterHide(this);
            GameManager.I.Say("Hidden. Press E to come out.");
            StealthHUD.Tip("hide", "HIDING", "Guards cannot see you in here. Wait until they pass, then press E to step out.");
        }

        public void Exit(PlayerController player) => player.LeaveHide(ExitPoint, Yaw);
    }
}
