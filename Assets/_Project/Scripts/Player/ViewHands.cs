// AI-assisted: written with Claude (Anthropic) for Castamere Games, Dec 2026. Reviewed and play-tested in Unity.
// First-person hands holding the pistol. The hand model ships as a bare T-pose rig with no animations, so the pose
// is made here every frame: two-bone IK pulls each arm onto a grip point on the pistol, the palm is turned to face
// the grip, and the fingers are curled. Because the grip points ride on the pistol, recoil and aiming move the hands too.
using UnityEngine;

namespace RobNight
{
    public class ViewHands : MonoBehaviour
    {
        public Transform GripR, GripL;          // targets on the pistol: position = wrist, forward = knuckles, up = back of hand
        public float FingerCurlR = 75f, FingerCurlL = 60f, IndexCurlR = 25f, ThumbCurl = 20f, CurlSign = 1f;
        public Vector3 ElbowHintR = new(0.45f, -0.6f, -0.2f), ElbowHintL = new(-0.45f, -0.6f, -0.2f);

        class Arm
        {
            public Transform Upper, Fore, Palm; public float L1, L2;
            public Quaternion UpperBind, ForeBind, PalmBind;
            public Vector3 PalmFingerLocal, PalmBackLocal;        // directions in the palm's own space (bind pose)
            public Transform[] Fingers; public Quaternion[] FingerBind; public Vector3[] FingerAxis; public bool[] IsIndex, IsThumb;
        }
        Arm r, l;

        public void Init(Transform rigRoot)
        {
            r = Build(rigRoot, "R"); l = Build(rigRoot, "L");
        }

        Arm Build(Transform root, string side)
        {
            Transform F(string n) { foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (t.name == n) return t; return null; }
            var a = new Arm { Upper = F("bicep." + side), Fore = F("foreArm." + side), Palm = F("palm." + side) };
            a.L1 = Vector3.Distance(a.Upper.position, a.Fore.position); a.L2 = Vector3.Distance(a.Fore.position, a.Palm.position);
            a.UpperBind = a.Upper.localRotation; a.ForeBind = a.Fore.localRotation; a.PalmBind = a.Palm.localRotation;
            var mid = F("middleFinger1." + side);
            a.PalmFingerLocal = a.Palm.InverseTransformDirection((mid.position - a.Palm.position).normalized);
            a.PalmBackLocal = a.Palm.InverseTransformDirection(root.up);                       // T-pose: palms down, backs of the hands up
            var list = new System.Collections.Generic.List<Transform>();
            foreach (var t in a.Palm.GetComponentsInChildren<Transform>(true)) if (t != a.Palm) list.Add(t);
            a.Fingers = list.ToArray(); int n = a.Fingers.Length;
            a.FingerBind = new Quaternion[n]; a.FingerAxis = new Vector3[n]; a.IsIndex = new bool[n]; a.IsThumb = new bool[n];
            for (int i = 0; i < n; i++)
            {
                var t = a.Fingers[i];
                a.FingerBind[i] = t.localRotation;
                a.IsIndex[i] = t.name.StartsWith("index"); a.IsThumb[i] = t.name.StartsWith("thumb");
                // curl axis: the rig's forward axis, so fingers bend down towards the palm
                a.FingerAxis[i] = t.InverseTransformDirection(root.forward) * (side == "R" ? -1f : 1f);
            }
            return a;
        }

        void LateUpdate()
        {
            if (r == null || !GripR || !GripL) return;
            Solve(r, GripR, ElbowHintR, FingerCurlR, IndexCurlR);
            Solve(l, GripL, ElbowHintL, FingerCurlL, FingerCurlL);
        }

        void Solve(Arm a, Transform target, Vector3 hintLocal, float curl, float indexCurl)
        {
            a.Upper.localRotation = a.UpperBind; a.Fore.localRotation = a.ForeBind; a.Palm.localRotation = a.PalmBind;
            a.L1 = Vector3.Distance(a.Upper.position, a.Fore.position); a.L2 = Vector3.Distance(a.Fore.position, a.Palm.position);   // follows rig scale
            Vector3 A = a.Upper.position, T = target.position;
            float d = Mathf.Clamp(Vector3.Distance(A, T), 0.01f, (a.L1 + a.L2) * 0.999f);
            Vector3 dir = (T - A).normalized;
            Vector3 hint = transform.TransformDirection(hintLocal);
            Vector3 bend = Vector3.ProjectOnPlane(hint, dir).normalized;
            float cosA = Mathf.Clamp((a.L1 * a.L1 + d * d - a.L2 * a.L2) / (2f * a.L1 * d), -1f, 1f);
            Vector3 E = A + dir * (a.L1 * cosA) + bend * (a.L1 * Mathf.Sqrt(1f - cosA * cosA));
            a.Upper.rotation = Quaternion.FromToRotation(a.Fore.position - A, E - A) * a.Upper.rotation;
            a.Fore.rotation = Quaternion.FromToRotation(a.Palm.position - a.Fore.position, A + (T - A).normalized * d - a.Fore.position) * a.Fore.rotation;
            // palm: knuckles along target.forward, back of the hand along target.up
            var have = Quaternion.LookRotation(a.PalmFingerLocal, a.PalmBackLocal);
            a.Palm.rotation = Quaternion.LookRotation(target.forward, target.up) * Quaternion.Inverse(have);
            for (int i = 0; i < a.Fingers.Length; i++)
            {
                float c = a.IsThumb[i] ? ThumbCurl : a.IsIndex[i] ? indexCurl : curl;
                a.Fingers[i].localRotation = a.FingerBind[i] * Quaternion.AngleAxis(c * CurlSign, a.FingerAxis[i]);
            }
        }
    }
}
