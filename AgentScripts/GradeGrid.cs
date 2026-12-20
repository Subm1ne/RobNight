// Written with Claude: clean run, no guards or cameras, same two views at several exposure/ambient settings.
using System.Linq; using System.Reflection; using System.Threading.Tasks; using UnityEngine; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal; using RobNight;
public static class GradeGrid {
  public static async Task<string> Run() {
    GameManager.I.Restart(); await Task.Delay(1500); var gm = GameManager.I;
    foreach (var g in GuardAI.All.ToArray()) g.gameObject.SetActive(false);
    foreach (var c in Object.FindObjectsByType<SecurityCamera>()) c.enabled = false;
    var p = GameObject.Find("PostVolume").GetComponent<Volume>().profile; p.TryGet<ColorAdjustments>(out var ca); p.TryGet<Bloom>(out var bl);
    float baseExp = ca.postExposure.value, baseAmb = RenderSettings.ambientIntensity;
    var sets = new[] { (0f, 1f, 0.95f, 0.55f), (0.45f, 1.4f, 0.85f, 0.7f), (0.8f, 1.8f, 0.8f, 0.8f) };
    var views = new[] { (new Vector3(0f, 0f, 2f), 180f, 0f), (new Vector3(0f, 0f, -6f), 0f, -8f) };
    int i = 0;
    foreach (var (dExp, amb, thr, inten) in sets) {
      ca.postExposure.Override(baseExp + dExp); RenderSettings.ambientIntensity = baseAmb * amb; bl.threshold.Override(thr); bl.intensity.Override(inten);
      int j = 0;
      foreach (var (pos, yaw, pitch) in views) {
        gm.Player.Place(pos, yaw); typeof(PlayerController).GetField("pitch", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(gm.Player, pitch);
        await Task.Delay(600); ScreenCapture.CaptureScreenshot($".superpowers/shots/gg_{i}_{j}.png"); await Task.Delay(150); j++; }
      i++; }
    ca.postExposure.Override(baseExp); RenderSettings.ambientIntensity = baseAmb; bl.threshold.Override(0.95f); bl.intensity.Override(0.55f);
    return "base exposure " + baseExp + " ambient " + baseAmb; } }
