// Written with Claude: stands a few metres from a valuable, looks at it and screenshots the loot marker.
using System.Linq; using System.Reflection; using System.Threading.Tasks; using UnityEngine; using RobNight;
public static class LootShot {
  public static async Task<string> Run(int i, float back, string shot) {
    var gm = GameManager.I; if (gm.State != GameState.Playing) { if (gm.State == GameState.Menu) gm.StartRun(); else gm.Restart(); await Task.Delay(1000); gm = GameManager.I; }
    foreach (var g in GuardAI.All.ToArray()) g.gameObject.SetActive(false);
    var v = Valuable.All.OrderBy(x => x.name).ElementAt(i);
    var flat = v.transform.position; flat.y = Mathf.Round(flat.y / 4f) * 4f;
    Vector3 stand = flat; float best = 0;
    foreach (var dir in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right }) {
      var start = flat + Vector3.up * 1.2f; float d = Physics.Raycast(start, dir, out var h, back) ? h.distance - 0.6f : back;
      if (d > best) { best = d; stand = flat + dir * d; } }
    gm.Player.Place(stand, 0f); await Task.Delay(200);
    var to = v.transform.position - gm.Player.CamPivot.position;
    gm.Player.transform.rotation = Quaternion.Euler(0, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, 0);
    typeof(PlayerController).GetField("pitch", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(gm.Player, -Mathf.Asin(to.normalized.y) * Mathf.Rad2Deg);
    await Task.Delay(500); ScreenCapture.CaptureScreenshot(".superpowers/shots/" + shot + ".png"); await Task.Delay(200);
    return v.DisplayName + " at " + best.ToString("F1") + " m"; } }
