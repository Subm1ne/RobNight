// Written with Claude: in play mode, renders the game view from a free camera at pos looking at target (HUD hidden), for inspecting the build.
using System.Threading.Tasks; using UnityEngine; using RobNight;
public static class ViewShot {
  public static async Task<string> Run(float px, float py, float pz, float tx, float ty, float tz, float fov, string shot) {
    var gm = GameManager.I; if (gm.State != GameState.Playing) { if (gm.State == GameState.Menu) gm.StartRun(); await Task.Delay(800); }
    foreach (var c in Object.FindObjectsByType<Canvas>()) c.enabled = false;
    var main = Camera.main; var go = new GameObject("ViewShotCam"); var cam = go.AddComponent<Camera>(); cam.CopyFrom(main);
    var data = main.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(); if (data) { var d2 = go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(); d2.renderPostProcessing = data.renderPostProcessing; d2.antialiasing = data.antialiasing; }
    cam.depth = main.depth + 10; cam.fieldOfView = fov; cam.nearClipPlane = 0.05f; go.transform.position = new Vector3(px, py, pz); go.transform.LookAt(new Vector3(tx, ty, tz));
    await Task.Delay(600); ScreenCapture.CaptureScreenshot(".superpowers/shots/" + shot + ".png"); await Task.Delay(300);
    Object.Destroy(go); foreach (var c in Object.FindObjectsByType<Canvas>()) c.enabled = true; return "ok"; } }
