// AI-assisted: written with Claude (Anthropic) for Castamere Games, Dec 2026. Reviewed and play-tested in Unity.
// Draws the area a security camera can see right now onto the floor and walls (raycast fan, rebuilt every frame).
// Blue while calm, turning red as the camera fills up towards the alarm, so the player can read it at a glance.
using UnityEngine;

namespace RobNight
{
    [RequireComponent(typeof(SecurityCamera))]
    public class CameraFootprint : MonoBehaviour
    {
        const int Rings = 8, Segs = 36;
        const float DrawDistance = 40f;
        static readonly Color Calm = new(0.25f, 0.55f, 1f), Hot = new(1f, 0.1f, 0.05f);
        SecurityCamera cam; Mesh mesh; MeshRenderer mr; GameObject go;
        Vector3[] verts; Color[] cols; int[] tris; bool[] hitMask;

        void Start()
        {
            cam = GetComponent<SecurityCamera>();
            go = new GameObject(name + "_Footprint");
            mesh = new Mesh { name = "CamFootprint" }; mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = Resources.Load<Material>("M_CamFootprint");
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
            int n = 1 + Rings * Segs;
            verts = new Vector3[n]; cols = new Color[n]; hitMask = new bool[n];
            tris = new int[(Segs + (Rings - 1) * Segs * 2) * 3];
        }

        void OnDestroy() { if (go) Destroy(go); if (mesh) Destroy(mesh); }

        void LateUpdate()
        {
            var gm = GameManager.I;
            bool show = !cam.Broken && gm != null && gm.Player && gm.State != GameState.Menu
                        && (gm.Player.transform.position - transform.position).sqrMagnitude < DrawDistance * DrawDistance;
            mr.enabled = show; if (!show) return;
            if (((Time.frameCount + (int)(transform.position.x * 7f)) & 1) != 0) return;   // the fan is rebuilt every other frame

            float heat = gm.Alarm ? Mathf.Max(cam.Heat, 0.7f) : cam.Heat;
            float pulse = heat > 0.05f ? 0.8f + 0.2f * Mathf.Sin(Time.time * (8f + heat * 10f)) : 1f;
            var baseCol = Color.Lerp(Calm, Hot, heat);
            Vector3 o = transform.position; var rot = transform.rotation;
            float half = cam.ConeAngle * 0.5f * Mathf.Deg2Rad;
            var player = gm.Player.transform;

            Cast(0, o, rot * Vector3.forward, player);
            for (int r = 1; r <= Rings; r++)
            {
                float a = r == Rings ? half : half * 0.93f * r / (Rings - 1);   // last two rings form a thin bright rim
                for (int s = 0; s < Segs; s++)
                {
                    float p = s * Mathf.PI * 2f / Segs;
                    var d = rot * new Vector3(Mathf.Sin(a) * Mathf.Cos(p), Mathf.Sin(a) * Mathf.Sin(p), Mathf.Cos(a));
                    Cast(1 + (r - 1) * Segs + s, o, d, player);
                }
            }
            for (int i = 0; i < verts.Length; i++)
            {
                int ring = i == 0 ? 0 : 1 + (i - 1) / Segs;
                float rim = ring >= Rings - 1 ? 0.6f : 0.05f;
                float dist = (verts[i] - o).magnitude / cam.Range;
                float fade = hitMask[i] ? Mathf.Clamp01((1f - dist) * 4f) : 0f;   // fades out at the edge of its range
                var c = baseCol; c.a = rim * fade * pulse * (1f + heat * 0.6f); cols[i] = c;
            }
            int t = 0;
            for (int s = 0; s < Segs; s++) Tri(ref t, 0, 1 + s, 1 + (s + 1) % Segs);
            for (int r = 1; r < Rings; r++)
                for (int s = 0; s < Segs; s++)
                {
                    int a0 = 1 + (r - 1) * Segs + s, a1 = 1 + (r - 1) * Segs + (s + 1) % Segs;
                    int b0 = a0 + Segs, b1 = a1 + Segs;
                    Tri(ref t, a0, b0, b1); Tri(ref t, a0, b1, a1);
                }
            mesh.Clear(); mesh.vertices = verts; mesh.colors = cols; mesh.triangles = tris;
            mesh.RecalculateBounds();
        }

        void Cast(int i, Vector3 o, Vector3 d, Transform player)
        {
            float len = cam.Range; var from = o + d * 0.3f;
            for (int k = 0; k < 2; k++)
            {
                if (Physics.Raycast(from, d, out var h, len, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (h.collider.transform.IsChildOf(player)) { from = h.point + d * 0.8f; len -= h.distance + 0.8f; continue; }
                    verts[i] = h.point + h.normal * 0.02f; hitMask[i] = true; return;
                }
                break;
            }
            verts[i] = o + d * cam.Range; hitMask[i] = false;
        }

        void Tri(ref int t, int a, int b, int c)
        {
            // a triangle that spans a big jump (floor to a wall far behind) would smear across the room: collapse it
            bool ok = hitMask[a] && hitMask[b] && hitMask[c]
                      && (verts[a] - verts[b]).sqrMagnitude < 2.25f && (verts[b] - verts[c]).sqrMagnitude < 2.25f && (verts[a] - verts[c]).sqrMagnitude < 2.25f;
            tris[t++] = a; tris[t++] = ok ? b : a; tris[t++] = ok ? c : a;
        }
    }
}
