// Written with Claude: tries a hip pose plus right/left grip rotations and screenshots the first-person view.
using System.Linq; using System.Threading.Tasks; using UnityEngine; using RobNight;
public static class GripShot {
  public static async Task<string> Run(float x, float y, float z, float rx, float ry, float rz, float lx, float ly, float lz, float curl, string shot) {
    var gm = GameManager.I; if (gm.State != GameState.Playing) { if (gm.State == GameState.Menu) gm.StartRun(); else gm.Restart(); await Task.Delay(900); gm = GameManager.I; }
    foreach (var g in GuardAI.All.ToArray()) g.gameObject.SetActive(false);
    gm.Player.Place(new Vector3(0f, 0f, 2f), 180f);
    var p = Object.FindAnyObjectByType<Pistol>(); p.HipPos = new Vector3(x, y, z); p.HipEuler = Vector3.zero;
    var vb = Object.FindAnyObjectByType<ViewBody>(); vb.GripR.localEulerAngles = new Vector3(rx, ry, rz); vb.GripL.localEulerAngles = new Vector3(lx, ly, lz); vb.GripCurl = curl; vb.SupportCurl = curl * 0.8f;
    var lg = new GameObject("DbgLight"); var l = lg.AddComponent<Light>(); l.type = LightType.Point; l.range = 2f; l.intensity = 3f; lg.transform.SetParent(Camera.main.transform, false); lg.transform.localPosition = new Vector3(0.2f, 0.3f, 0.1f);
    await Task.Delay(500);
    ScreenCapture.CaptureScreenshot(".superpowers/shots/" + shot + ".png"); await Task.Delay(200); Object.Destroy(lg); return "ok"; } }
