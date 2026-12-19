// AI-assisted: written with Claude (Anthropic) for Castamere Games, Dec 2026. Reviewed and play-tested in Unity.
// A bush you can crouch inside. While crouched in it, guards only notice you when they almost step on you.
using System.Collections.Generic;
using UnityEngine;

namespace RobNight
{
    public class Bush : MonoBehaviour
    {
        static readonly List<Bush> all = new();
        public float Radius = 1.1f;

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        public static bool Contains(Vector3 p)
        {
            foreach (var b in all)
            {
                var d = p - b.transform.position; d.y = 0f;
                if (d.sqrMagnitude < b.Radius * b.Radius) return true;
            }
            return false;
        }
    }
}
