// Written with Claude: holds right-mouse aim by setting the pistol's aim value and screenshots the sight picture.
using System.Reflection; using System.Threading.Tasks; using UnityEngine; using RobNight;
public static class AdsTry {
  public static async Task<string> Run(string shot) {
    var p = Object.FindAnyObjectByType<Pistol>(); var f = typeof(Pistol).GetProperty("Aim", BindingFlags.Public | BindingFlags.Instance);
    var fld = typeof(Pistol).GetField("aim", BindingFlags.NonPublic | BindingFlags.Instance) ?? typeof(Pistol).GetField("<Aim>k__BackingField", BindingFlags.NonPublic | BindingFlags.Instance);
    for (int i = 0; i < 40; i++) { fld?.SetValue(p, 1f); await Task.Delay(16); }
    ScreenCapture.CaptureScreenshot(".superpowers/shots/" + shot + ".png"); await Task.Delay(250); return "field=" + (fld != null ? fld.Name : "none"); } }
