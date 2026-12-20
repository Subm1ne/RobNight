// Written with Claude: puts the thief in the hall, waits, and screenshots the hip-fire view (gun bottom right).
using System.Threading.Tasks; using UnityEngine; using RobNight;
public static class HipShot {
  public static async Task<string> Run(string shot) {
    var gm = GameManager.I; if (gm.State == GameState.Menu) gm.StartRun();
    var pc = gm.Player; var cc = pc.GetComponent<CharacterController>(); cc.enabled = false;
    pc.transform.SetPositionAndRotation(new Vector3(0f, 0.05f, -3f), Quaternion.Euler(0f, 0f, 0f)); cc.enabled = true;
    for (float t = 0; t < 1.2f; t += Time.deltaTime) await Task.Yield();
    ScreenCapture.CaptureScreenshot(".superpowers/shots/" + shot + ".png");
    await Task.Yield(); await Task.Yield();
    var vc = GameObject.Find("ViewmodelCamera"); var main = Camera.main;
    return "vm=" + (vc ? vc.GetComponent<Camera>().fieldOfView.ToString() : "none") + " main fov=" + main.fieldOfView.ToString("F1") + " mask has vm=" + ((main.cullingMask & (1 << 9)) != 0); } }
