// Written with Claude: stands 4 m in front of a camera, looks at it and screenshots the model and its light.
using System.Linq; using System.Reflection; using System.Threading.Tasks; using UnityEngine; using RobNight;
public static class CamLook {
  public static async Task<string> Run(string name, float back, float side, string shot) {
    var gm = GameManager.I; if (gm.State != GameState.Playing) { if (gm.State == GameState.Menu) gm.StartRun(); else gm.Restart(); await Task.Delay(1000); gm = GameManager.I; }
    foreach (var g in GuardAI.All.ToArray()) g.gameObject.SetActive(false);
    var cam = Object.FindObjectsByType<SecurityCamera>().First(c => c.name == name);
    var f = Quaternion.Euler(0, cam.BaseYaw, 0) * Vector3.forward; var r = Quaternion.Euler(0, cam.BaseYaw, 0) * Vector3.right;
    var stand = cam.transform.position + f * back + r * side; stand.y = Mathf.Floor(cam.transform.position.y / 3.9f) * 4f + 0.05f;
    gm.Player.Place(stand, 0f); await Task.Delay(200);
    var to = cam.transform.position - gm.Player.CamPivot.position;
    gm.Player.transform.rotation = Quaternion.Euler(0, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, 0);
    typeof(PlayerController).GetField("pitch", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(gm.Player, -Mathf.Asin(to.normalized.y) * Mathf.Rad2Deg + 18f);
    await Task.Delay(700); ScreenCapture.CaptureScreenshot(".superpowers/shots/" + shot + ".png"); await Task.Delay(200); return "ok " + stand; } }
