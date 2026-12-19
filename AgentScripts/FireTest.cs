// Written with Claude: fires the pistol at a wall, screenshots the shot, then reloads and reports ammo.
using System.Linq; using System.Threading.Tasks; using UnityEngine; using RobNight;
public static class FireTest {
  public static async Task<string> Run() {
    var gm = GameManager.I; if (gm.State == GameState.Menu) gm.StartRun(); else if (gm.State != GameState.Playing) gm.Restart();
    await Task.Delay(1200); gm = GameManager.I;
    foreach (var g in GuardAI.All.ToArray()) g.gameObject.SetActive(false);
    gm.Player.Place(new Vector3(0f, 0f, 2f), 180f); await Task.Delay(400);
    var p = Object.FindAnyObjectByType<Pistol>(); var fire = typeof(Pistol).GetMethod("Fire", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
    fire.Invoke(p, null); await Task.Delay(30);
    ScreenCapture.CaptureScreenshot(".superpowers/shots/fire1.png"); await Task.Delay(300);
    fire.Invoke(p, null); await Task.Delay(120);
    ScreenCapture.CaptureScreenshot(".superpowers/shots/fire2.png"); await Task.Delay(1500);
    string a = $"after 2 shots ammo={p.Ammo}/{p.Reserve}";
    var rl = typeof(Pistol).GetMethod("StartReload", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance); rl.Invoke(p, null);
    await Task.Delay(500); ScreenCapture.CaptureScreenshot(".superpowers/shots/reload.png"); await Task.Delay(1400);
    int holes = Object.FindObjectsByType<Transform>().Count(t => t.name == "BulletHole"), casings = Object.FindObjectsByType<Transform>().Count(t => t.name == "Casing");
    return a + $" after reload ammo={p.Ammo}/{p.Reserve} holes={holes} casings={casings}"; } }
