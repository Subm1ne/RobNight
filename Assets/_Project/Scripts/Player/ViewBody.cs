// AI-assisted: written with Claude (Anthropic) for Castamere Games, Dec 2026. Reviewed and play-tested in Unity.
// First-person arms. A full humanoid body (the same realistic model family as the guards) hangs under the camera with
// its head shrunk away; Unity's humanoid IK puts both hands on grip points on the pistol and the fingers are bent
// around it. Because the grips ride on the pistol, recoil, aiming and reloading move the arms naturally.
using UnityEngine;

namespace RobNight
{
    [RequireComponent(typeof(Animator))]
    public class ViewBody : MonoBehaviour
    {
        public Transform GripR, GripL;
        public Vector3 HeadOffset = new(0f, -0.07f, -0.16f);   // where the head bone should sit, in the parent camera's space
        public float GripCurl = 75f, TriggerCurl = 20f, SupportCurl = 60f, ThumbCurl = 25f, CurlSign = -1f;
        Animator anim; Transform head;

        static readonly HumanBodyBones[][] RightFingers =
        {
            new[] { HumanBodyBones.RightMiddleProximal, HumanBodyBones.RightMiddleIntermediate, HumanBodyBones.RightMiddleDistal },
            new[] { HumanBodyBones.RightRingProximal, HumanBodyBones.RightRingIntermediate, HumanBodyBones.RightRingDistal },
            new[] { HumanBodyBones.RightLittleProximal, HumanBodyBones.RightLittleIntermediate, HumanBodyBones.RightLittleDistal },
        };
        static readonly HumanBodyBones[] RightIndex = { HumanBodyBones.RightIndexProximal, HumanBodyBones.RightIndexIntermediate, HumanBodyBones.RightIndexDistal };
        static readonly HumanBodyBones[][] LeftFingers =
        {
            new[] { HumanBodyBones.LeftIndexProximal, HumanBodyBones.LeftIndexIntermediate, HumanBodyBones.LeftIndexDistal },
            new[] { HumanBodyBones.LeftMiddleProximal, HumanBodyBones.LeftMiddleIntermediate, HumanBodyBones.LeftMiddleDistal },
            new[] { HumanBodyBones.LeftRingProximal, HumanBodyBones.LeftRingIntermediate, HumanBodyBones.LeftRingDistal },
            new[] { HumanBodyBones.LeftLittleProximal, HumanBodyBones.LeftLittleIntermediate, HumanBodyBones.LeftLittleDistal },
        };

        void Awake() { anim = GetComponent<Animator>(); head = anim.GetBoneTransform(HumanBodyBones.Head); }

        void OnAnimatorIK(int layer)
        {
            if (!GripR || !GripL) return;
            anim.SetIKPositionWeight(AvatarIKGoal.RightHand, 1f); anim.SetIKRotationWeight(AvatarIKGoal.RightHand, 1f);
            anim.SetIKPosition(AvatarIKGoal.RightHand, GripR.position); anim.SetIKRotation(AvatarIKGoal.RightHand, GripR.rotation);
            anim.SetIKPositionWeight(AvatarIKGoal.LeftHand, 1f); anim.SetIKRotationWeight(AvatarIKGoal.LeftHand, 1f);
            anim.SetIKPosition(AvatarIKGoal.LeftHand, GripL.position); anim.SetIKRotation(AvatarIKGoal.LeftHand, GripL.rotation);
            var up = transform.up; var right = transform.right;
            anim.SetIKHintPositionWeight(AvatarIKHint.RightElbow, 0.7f); anim.SetIKHintPositionWeight(AvatarIKHint.LeftElbow, 0.7f);
            anim.SetIKHintPosition(AvatarIKHint.RightElbow, anim.GetBoneTransform(HumanBodyBones.RightUpperArm).position + right * 0.25f - up * 0.3f);
            anim.SetIKHintPosition(AvatarIKHint.LeftElbow, anim.GetBoneTransform(HumanBodyBones.LeftUpperArm).position - right * 0.25f - up * 0.3f);
        }

        void LateUpdate()
        {
            if (head)
            {
                // keep the animated head just behind the eye, so the arms hang where a real body's would
                var cur = transform.parent.InverseTransformPoint(head.position);
                transform.localPosition += (HeadOffset - cur) * 0.5f;
                head.localScale = Vector3.one * 0.001f;   // no head (or sunglasses) in front of the camera
            }
            Curl(HumanBodyBones.RightHand, RightFingers, GripCurl, 1f);
            Curl(HumanBodyBones.RightHand, new[] { RightIndex }, TriggerCurl, 1f);
            Curl(HumanBodyBones.LeftHand, LeftFingers, SupportCurl, -1f);
            Thumb(HumanBodyBones.RightThumbProximal, HumanBodyBones.RightHand, 1f);
            Thumb(HumanBodyBones.LeftThumbProximal, HumanBodyBones.LeftHand, -1f);
        }

        // bend each finger joint about the knuckle line (index to little), towards the palm
        void Curl(HumanBodyBones hand, HumanBodyBones[][] fingers, float deg, float side)
        {
            var h = anim.GetBoneTransform(hand);
            var idx = anim.GetBoneTransform(side > 0 ? HumanBodyBones.RightIndexProximal : HumanBodyBones.LeftIndexProximal);
            var lit = anim.GetBoneTransform(side > 0 ? HumanBodyBones.RightLittleProximal : HumanBodyBones.LeftLittleProximal);
            if (!h || !idx || !lit) return;
            Vector3 axis = (idx.position - lit.position).normalized * side * CurlSign;
            foreach (var f in fingers)
                foreach (var b in f) { var t = anim.GetBoneTransform(b); if (t) t.rotation = Quaternion.AngleAxis(deg, axis) * t.rotation; }
        }

        void Thumb(HumanBodyBones thumb, HumanBodyBones hand, float side)
        {
            var t = anim.GetBoneTransform(thumb); var h = anim.GetBoneTransform(hand); if (!t || !h) return;
            var mid = anim.GetBoneTransform(side > 0 ? HumanBodyBones.RightMiddleProximal : HumanBodyBones.LeftMiddleProximal);
            if (!mid) return;
            Vector3 axis = (mid.position - h.position).normalized * side * CurlSign;
            t.rotation = Quaternion.AngleAxis(ThumbCurl, axis) * t.rotation;
        }
    }
}
