using System.Linq; using System.Threading.Tasks; using UnityEngine; using RobNight;
public static class Step1Test {
  public static async Task<string> Lights() {
    var gm = GameManager.I; if (gm.State == GameState.Menu) gm.StartRun();
    var p = gm.Player; string s = "";
    var spots = new (string, Vector3)[] { ("spawn", new Vector3(-16,-0.49f,-36)), ("backgarden mid", new Vector3(0,-0.49f,-24)), ("under back flood", new Vector3(-6.2f,-0.49f,-13.5f)),
      ("hall", GameObject.Find("Anchor_Room_Hall")?.transform.position ?? Vector3.zero), ("salon", GameObject.Find("Anchor_Room_Salon")?.transform.position ?? Vector3.zero),
      ("corridor", GameObject.Find("Anchor_Room_Corridor")?.transform.position ?? Vector3.zero), ("library", GameObject.Find("Anchor_Room_Library")?.transform.position ?? Vector3.zero),
      ("front street", new Vector3(0,-0.49f,34)) };
    foreach (var (n, pos) in spots) { UnityEngine.AI.NavMesh.SamplePosition(pos, out var h, 3f, -1); p.Place(h.position, 0); await Task.Delay(900); s += $"{n}: {LightMeter.Level:F2}\n"; }
    var t0 = Time.frameCount; var r0 = Time.realtimeSinceStartup; await Task.Delay(2000);
    s += $"fps={(Time.frameCount - t0) / (Time.realtimeSinceStartup - r0):F0}";
    return s; } }
