using System.Threading.Tasks; using UnityEngine; using RobNight;
public static class ShotAt {
  public static async Task<string> Run(string file, float x, float y, float z, float yaw, float pitch) {
    var gm = GameManager.I; if (gm.State == GameState.Menu) gm.StartRun();
    var p = gm.Player; UnityEngine.AI.NavMesh.SamplePosition(new Vector3(x, y, z), out var h, 3f, -1); p.Place(h.position, yaw);
    typeof(PlayerController).GetField("pitch", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(p, pitch);
    await Task.Delay(600); ScreenCapture.CaptureScreenshot(".superpowers/shots/" + file + ".png"); await Task.Delay(300); return "ok"; } }
