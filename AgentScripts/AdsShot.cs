// Written with Claude: holds the pistol's Aim at 1 for a moment and screenshots the aim-down-sights view.
using System.Threading.Tasks; using UnityEngine; using RobNight;
public static class AdsShot {
  public static async Task<string> Run(float ax, float ay, float az, string shot) {
    var p = Object.FindAnyObjectByType<Pistol>(); p.AdsPos = new Vector3(ax, ay, az);
    var set = typeof(Pistol).GetProperty("Aim").GetSetMethod(true);
    for (float t = 0; t < 0.8f; t += Time.deltaTime) { set.Invoke(null, new object[] { 1f }); await Task.Yield(); }
    set.Invoke(null, new object[] { 1f });
    ScreenCapture.CaptureScreenshot(".superpowers/shots/" + shot + ".png");
    for (float t = 0; t < 0.3f; t += Time.deltaTime) { set.Invoke(null, new object[] { 1f }); await Task.Yield(); }
    return "fov=" + Camera.main.fieldOfView.ToString("F1"); } }
