// Written with Claude: stands below a hall camera, aims at it, fires the real pistol and screenshots the break.
using System.Linq; using System.Reflection; using System.Threading.Tasks; using UnityEngine; using RobNight;
public static class CamShoot {
  public static async Task<string> Run() {
    var gm = GameManager.I; if (gm.State != GameState.Playing) { if (gm.State == GameState.Menu) gm.StartRun(); else gm.Restart(); await Task.Delay(1000); gm = GameManager.I; }
    foreach (var g in GuardAI.All.ToArray()) g.gameObject.SetActive(false);
    var cam = Object.FindObjectsByType<SecurityCamera>(FindObjectsSortMode.None).First(c => c.name == "Cam_Hall_W");
    var stand = cam.transform.position + new Vector3(0f, 0f, -5f); stand.y = 0.05f;
    gm.Player.Place(stand, 0f); await Task.Delay(300);
    var eye = gm.Player.CamPivot.position; var to = cam.transform.position - eye;
    float yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, pitch = -Mathf.Asin(to.normalized.y) * Mathf.Rad2Deg;
    gm.Player.transform.rotation = Quaternion.Euler(0, yaw, 0);
    typeof(PlayerController).GetField("pitch", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(gm.Player, pitch);
    await Task.Delay(300);
    bool hits = Physics.Raycast(gm.Player.CamPivot.position, gm.Player.CamPivot.forward, out var h, 60f, ~0, QueryTriggerInteraction.Ignore);
    string s = $"ray hits {(hits ? h.collider.name : "nothing")}";
    var p = Object.FindAnyObjectByType<Pistol>(); typeof(Pistol).GetMethod("Fire", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(p, null);
    await Task.Delay(90); ScreenCapture.CaptureScreenshot(".superpowers/shots/cam1.png");
    await Task.Delay(900); ScreenCapture.CaptureScreenshot(".superpowers/shots/cam2.png"); await Task.Delay(200);
    return s + $" broken={cam.Broken}"; } }
