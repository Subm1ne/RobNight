// Written with Claude: tries hip positions for the pistol and arms and screenshots each.
using System.Threading.Tasks; using UnityEngine; using RobNight;
public static class HipTry {
  public static async Task<string> Run(float x, float y, float z, float pitch, string shot) {
    var p = Object.FindAnyObjectByType<Pistol>(); p.HipPos = new Vector3(x, y, z); p.HipEuler = new Vector3(pitch, 0, 0);
    await Task.Delay(700); ScreenCapture.CaptureScreenshot(".superpowers/shots/" + shot + ".png"); await Task.Delay(250); return "ok"; } }
