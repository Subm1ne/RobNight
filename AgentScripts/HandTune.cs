// Written with Claude: live-tunes the first-person hands in Play Mode and grabs a cropped screenshot.
using System.Linq; using System.Threading.Tasks; using UnityEngine; using RobNight;
public static class HandTune {
  public static async Task<string> Run(float scale, float rx, float ry, float rz,
      float gx, float gy, float gz, float gex, float gey, float gez,
      float lx, float ly, float lz, float lex, float ley, float lez, float curl, float sign, string shot) {
    var gm = GameManager.I; if (gm.State == GameState.Menu) gm.StartRun(); else if (gm.State != GameState.Playing) gm.Restart();
    await Task.Delay(1200); gm = GameManager.I;
    foreach (var g in GuardAI.All.ToArray()) g.gameObject.SetActive(false);
    gm.Player.Place(new Vector3(0f, 0f, 6f), 180f); await Task.Delay(200);
    var pistol = Object.FindAnyObjectByType<Pistol>(); var vh = Object.FindAnyObjectByType<ViewHands>();
    var rig = vh.transform; rig.localScale = Vector3.one * scale; rig.localPosition = new Vector3(rx, ry, rz);
    vh.GripR.localPosition = new Vector3(gx, gy, gz); vh.GripR.localRotation = Quaternion.Euler(gex, gey, gez);
    vh.GripL.localPosition = new Vector3(lx, ly, lz); vh.GripL.localRotation = Quaternion.Euler(lex, ley, lez);
    vh.FingerCurlR = curl; vh.FingerCurlL = curl * 0.8f; vh.CurlSign = sign;
    await Task.Delay(300);
    ScreenCapture.CaptureScreenshot(".superpowers/shots/" + shot + ".png"); await Task.Delay(400);
    // side and top views of the viewmodel from a temporary camera
    var camT = pistol.GetComponentInChildren<Camera>().transform;
    var go = new GameObject("DbgCam"); var c = go.AddComponent<Camera>(); c.nearClipPlane = 0.01f; c.fieldOfView = 40f;
    c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = new Color(0.25f, 0.3f, 0.35f);
    var lgo = new GameObject("DbgLight"); var li = lgo.AddComponent<Light>(); li.type = LightType.Point; li.range = 3f; li.intensity = 3f;
    lgo.transform.position = camT.TransformPoint(new Vector3(0.3f, 0.3f, 0f));
    var rt = new RenderTexture(900, 600, 24); c.targetTexture = rt;
    Vector3 focus = camT.TransformPoint(new Vector3(0.06f, -0.12f, 0.12f));
    foreach (var (name, off) in new[] { ("side", new Vector3(0.55f, 0f, 0.1f)), ("top", new Vector3(0.05f, 0.6f, 0.1f)), ("front", new Vector3(0.05f, -0.05f, 0.75f)) }) {
      go.transform.position = camT.TransformPoint(off); go.transform.LookAt(focus, camT.up);
      c.Render(); RenderTexture.active = rt; var tex = new Texture2D(900, 600, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 900, 600), 0, 0); tex.Apply();
      System.IO.File.WriteAllBytes(".superpowers/shots/" + shot + "_" + name + ".png", tex.EncodeToPNG()); Object.Destroy(tex); }
    RenderTexture.active = null; c.targetTexture = null; Object.Destroy(rt); Object.Destroy(go); Object.Destroy(lgo);
    return "ok"; } }
