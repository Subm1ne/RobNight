// AI-assisted: written with Claude (Anthropic) for Castamere Games, Dec 2026. Reviewed and play-tested in Unity.
// A way in or out that is not a door: an unlatched window, a drainpipe up to the balcony. Hold E to go through.
using UnityEngine;

namespace RobNight
{
    public class Passage : Interactable
    {
        public string Text = "climb through the window";
        public float Seconds = 1.2f;
        public Vector3 Destination;
        public float DestinationYaw;
        public float NoiseRadius = 2.5f;

        public override string Prompt => $"Hold E  -  {Text}";
        public override float HoldTime => Seconds;

        public override void Interact(PlayerController player)
        {
            Noise.Emit(transform.position, NoiseRadius);
            player.Place(Destination, DestinationYaw);
        }
    }
}
