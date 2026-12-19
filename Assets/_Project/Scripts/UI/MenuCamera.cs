// AI-assisted: written with Claude (Anthropic) for Castamere Games, Dec 2026. Reviewed and play-tested in Unity.
// Slow cinematic drift in front of the mansion behind the main menu.
using UnityEngine;

namespace RobNight
{
    public class MenuCamera : MonoBehaviour
    {
        public Vector3 Target = new(0f, 4f, 0f);
        public float Radius = 46f, Height = 7f, Arc = 38f, Speed = 0.05f;

        void Update()
        {
            float a = Mathf.Sin(Time.unscaledTime * Speed) * Arc * Mathf.Deg2Rad;
            transform.position = Target + new Vector3(Mathf.Sin(a) * Radius, Height, Mathf.Cos(a) * Radius);
            transform.rotation = Quaternion.LookRotation(Target + Vector3.up * 1.5f - transform.position);
        }
    }
}
