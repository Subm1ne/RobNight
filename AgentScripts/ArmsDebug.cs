// Written with Claude: debugging aid for the first-person arms: light grey tint, a dark backdrop, a screenshot,
// and the palm/left-hand positions in camera space.
using System.Linq; using System.Threading.Tasks; using UnityEngine; using RobNight;
public static class ArmsDebug {
  static void Side(Transform cam, Vector3 target, Vector3 from, string name) {
    var go = new GameObject("DebugCam"); var c = go.AddComponent<Camera>();
    go.transform.position = from; go.transform.LookAt(target, cam.up);
    c.cullingMask = 1 << 9; c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = new Color(0.35f, 0.4f, 0.45f);
    c.fieldOfView = 35f; c.nearClipPlane = 0.01f;
    var rt = new RenderTexture(700, 500, 24); c.targetTexture = rt; c.Render();
    RenderTexture.active = rt; var tex = new Texture2D(700, 500, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 700, 500), 0, 0); tex.Apply();
    System.IO.File.WriteAllBytes(".superpowers/shots/" + name + ".png", tex.EncodeToPNG());
    RenderTexture.active = null; c.targetTexture = null; Object.Destroy(rt); Object.Destroy(go); }

  public static async Task<string> Run(float px, float py, float pz, float ex, float ey, float ez, string shot) {
    var gm = GameManager.I; if (gm.State != GameState.Playing) { gm.StartRun(); for (int i = 0; i < 30; i++) await Task.Yield(); }
    gm.GraceUntil = Time.time + 999f; foreach (var g in GuardAI.All.ToArray()) if (g) g.enabled = false;
    var pc = gm.Player; var cc = pc.GetComponent<CharacterController>(); cc.enabled = false;
    pc.transform.SetPositionAndRotation(new Vector3(-16f, -0.45f, -33f), Quaternion.Euler(0f, 160f, 0f)); cc.enabled = true;
    var vb = Object.FindAnyObjectByType<ViewBody>(FindObjectsInactive.Include); if (!vb) return "no ViewBody, state=" + GameManager.I.State; var an = vb.GetComponent<Animator>();
    vb.GripR.localPosition = new Vector3(px, py, pz); vb.transform.localScale = Vector3.one * 0.85f; vb.GripR.localRotation = Quaternion.Euler(ex, ey, ez);
    foreach (var r in vb.GetComponentsInChildren<Renderer>()) foreach (var m in r.materials) m.color = new Color(1.6f, 1.6f, 1.6f);   // instances: never tint the shared asset
    for (int i = 0; i < 20; i++) await Task.Yield();
    ScreenCapture.CaptureScreenshot(".superpowers/shots/" + shot + ".png"); await Task.Yield(); await Task.Yield();
    var cam = Camera.main.transform;
    var holder = GameObject.Find("WeaponHolder").transform;
    Side(cam, holder.position, cam.TransformPoint(new Vector3(0.75f, -0.1f, 0.35f)), shot + "_side");
    Side(cam, holder.position, cam.TransformPoint(new Vector3(0.1f, 0.6f, 0.3f)), shot + "_top");
    Side(cam, holder.position, cam.TransformPoint(new Vector3(0.18f, -0.1f, 1.2f)), shot + "_front");
    string P(HumanBodyBones b) => cam.InverseTransformPoint(an.GetBoneTransform(b).position).ToString("F3");
    return "R hand " + P(HumanBodyBones.RightHand) + " L hand " + P(HumanBodyBones.LeftHand) + " R shoulder " + P(HumanBodyBones.RightUpperArm) + " chest " + P(HumanBodyBones.Chest) + " R elbow " + P(HumanBodyBones.RightLowerArm); } }
