// Written with Claude: writes the pistol mesh (and suppressor) in the "Pistol" model's local space to an OBJ, as a reference to model hands around in Blender.
using System.Linq; using System.Text; using System.Threading.Tasks; using UnityEngine; using RobNight;
public static class GunRef {
  public static async Task<string> Run() {
    var gm = GameManager.I; if (gm.State != GameState.Playing) { gm.StartRun(); await Task.Delay(800); }
    var model = gm.Player.GetComponentsInChildren<Transform>(true).First(t => t.name == "Pistol");
    var sb = new StringBuilder(); int baseIdx = 1; var min = Vector3.one * 99; var max = -min;
    foreach (var mf in model.GetComponentsInChildren<MeshFilter>()) {
      if (!mf.gameObject.activeInHierarchy) continue; var m = mf.sharedMesh;
      sb.AppendLine("o " + mf.name);
      foreach (var v in m.vertices) { var p = model.InverseTransformPoint(mf.transform.TransformPoint(v)); min = Vector3.Min(min, p); max = Vector3.Max(max, p); sb.AppendLine($"v {-p.x:F5} {p.y:F5} {p.z:F5}"); }
      var t = m.triangles; for (int i = 0; i < t.Length; i += 3) sb.AppendLine($"f {t[i]+baseIdx} {t[i+2]+baseIdx} {t[i+1]+baseIdx}");
      baseIdx += m.vertexCount; }
    System.IO.File.WriteAllText("Blender/ref/gun_ref.obj", sb.ToString());
    var cam = Camera.main.transform;
    return $"bounds {min:F3} .. {max:F3} modelScale={model.lossyScale.x:F3} modelInCam pos={cam.InverseTransformPoint(model.position):F3} rot={(Quaternion.Inverse(cam.rotation)*model.rotation).eulerAngles:F1}"; } }
