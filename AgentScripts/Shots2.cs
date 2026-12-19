using System.Threading.Tasks; using UnityEngine; using RobNight;
public static class Shots2 {
  public static async Task<string> Run(string tag) {
    var gm = GameManager.I; if (gm.State == GameState.Menu) gm.StartRun();
    var p = gm.Player; var pivot = p.CamPivot;
    var views = new (string, Vector3, float, float)[] { ("front", new Vector3(3,-0.49f,22), 180, 4), ("porch", new Vector3(0,-0.49f,15.5f), 180, -22), ("library", GameObject.Find("Anchor_Room_Library").transform.position + new Vector3(0,0,-2), 0, 4), ("salon", GameObject.Find("Anchor_Room_Salon").transform.position, 90, 6) };
    foreach (var (n, pos, yaw, pitch) in views) {
      UnityEngine.AI.NavMesh.SamplePosition(pos, out var h, 3f, -1); p.Place(h.position, yaw);
      typeof(PlayerController).GetField("pitch", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(p, pitch);
      await Task.Delay(700);
      ScreenCapture.CaptureScreenshot($".superpowers/shots/{tag}_{n}.png"); await Task.Delay(400); }
    return "ok"; } }
