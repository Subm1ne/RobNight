// Written with Claude: tries a hip-fire pistol pose and screenshots the first-person view.
using System.Linq; using System.Threading.Tasks; using UnityEngine; using RobNight;
public static class HipShot {
  public static async Task<string> Run(float x, float y, float z, float ex, float ey, float ez, string shot) {
    var gm = GameManager.I; if (gm.State == GameState.Menu) gm.StartRun(); else if (gm.State != GameState.Playing) gm.Restart();
    await Task.Delay(900); gm = GameManager.I;
    foreach (var g in GuardAI.All.ToArray()) g.gameObject.SetActive(false);
    gm.Player.Place(new Vector3(0f, 0f, 2f), 180f);
    var p = Object.FindAnyObjectByType<Pistol>(); p.HipPos = new Vector3(x, y, z); p.HipEuler = new Vector3(ex, ey, ez);
    await Task.Delay(700);
    ScreenCapture.CaptureScreenshot(".superpowers/shots/" + shot + ".png"); await Task.Delay(200); return "ok"; } }
