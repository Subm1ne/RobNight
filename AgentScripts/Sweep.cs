using System.Linq; using System.Threading.Tasks; using UnityEngine; using RobNight;
public static class Sweep {
  public static async Task<string> Run(string tag) {
    var gm = GameManager.I; if (gm.State == GameState.Menu) gm.StartRun();
    foreach (var g in GuardAI.All.ToArray()) g.gameObject.SetActive(false);
    var p = gm.Player; var f = typeof(PlayerController).GetField("pitch", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
    var views = new (Vector3, float, float)[] {
      (new Vector3(-16,-0.5f,-36), 20, -5), (new Vector3(0,-0.5f,-20), 0, -12), (new Vector3(18,-0.5f,-18), -40, -10), (new Vector3(-24,-0.5f,0), 90, -10),
      (new Vector3(0,-0.5f,26), 180, -10), (new Vector3(20,-0.5f,30), 210, -8), (new Vector3(0,0,-4), 180, -10), (new Vector3(0,4,-8), 0, 10),
      (GameObject.Find("Anchor_Room_Kitchen").transform.position, 0, 0), (GameObject.Find("Anchor_Room_Dining").transform.position, 90, 5),
      (GameObject.Find("Anchor_Room_MasterBedroom").transform.position, 0, 5), (GameObject.Find("Anchor_Room_Office").transform.position, 270, 5) };
    int i = 0;
    foreach (var (pos, yaw, pitch) in views) {
      UnityEngine.AI.NavMesh.SamplePosition(pos, out var h, 3f, -1); p.Place(h.position, yaw); f.SetValue(p, pitch);
      await Task.Delay(600); ScreenCapture.CaptureScreenshot($".superpowers/shots/{tag}_{i++:00}.png"); await Task.Delay(300); }
    return "ok"; } }
