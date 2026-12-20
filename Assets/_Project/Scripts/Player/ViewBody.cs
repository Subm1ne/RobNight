// AI-assisted: written with Claude (Anthropic) for Castamere Games, Dec 2026. Reviewed and play-tested in Unity.
// First-person arms. A Mixamo humanoid plays its "pistol idle" clip, which already holds the pistol with both hands and
// curled fingers. Each frame the whole body is moved rigidly so its right palm sits on the pistol grip and it faces the
// way the pistol points; head and legs are shrunk away. Because it rides on the pistol, recoil, aiming, reloading,
// walking bob and mouse sway move the arms with the gun.
using UnityEngine;

namespace RobNight
{
    [RequireComponent(typeof(Animator))]
    public class ViewBody : MonoBehaviour
    {
        /// <summary>Grip point on the pistol: where the right palm goes, and the body's facing (its local rotation).</summary>
        public Transform GripR;
        Animator anim; Transform hand, knuckle;

        void Awake()
        {
            anim = GetComponent<Animator>();
            hand = anim.GetBoneTransform(HumanBodyBones.RightHand);
            knuckle = anim.GetBoneTransform(HumanBodyBones.RightMiddleProximal);
            foreach (var b in new[] { HumanBodyBones.Head, HumanBodyBones.LeftUpperLeg, HumanBodyBones.RightUpperLeg })
            { var t = anim.GetBoneTransform(b); if (t) t.localScale = Vector3.one * 0.001f; }
        }

        void LateUpdate()
        {
            if (!GripR || !hand) return;
            transform.rotation = GripR.rotation;
            var palm = knuckle ? knuckle.position : hand.position;   // the middle knuckle sits against the grip
            transform.position += GripR.position - palm;
        }
    }
}
