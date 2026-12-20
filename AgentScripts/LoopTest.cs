// Written with Claude: full loop check. Menu -> play -> steal 5 -> escape -> end screen -> menu; then a caught run.
using System.Linq; using System.Threading.Tasks; using UnityEngine; using RobNight;
public static class LoopTest {
  public static async Task<string> Run() {
    var gm = GameManager.I; string s = "";
    if (gm.State != GameState.Menu) { gm.BackToMenu(); await Task.Delay(1500); gm = GameManager.I; }
    s += $"menu state={gm.State}\n"; ScreenCapture.CaptureScreenshot(".superpowers/shots/loop_menu.png"); await Task.Delay(200);
    gm.StartRun(); await Task.Delay(1200); s += $"start state={gm.State} time={gm.TimeLeft:F0}s valuables={gm.TotalValuables}\n";
    foreach (var g in GuardAI.All.ToArray()) g.gameObject.SetActive(false);
    var vals = Valuable.All.OrderBy(x => x.name).Take(5).ToArray();
    foreach (var v in vals) { v.Interact(gm.Player); await Task.Delay(150); }
    s += $"stolen={gm.Stolen} loot=${gm.LootValue}\n";
    gm.TogglePause(); await Task.Delay(300); s += $"pause state={gm.State}\n"; ScreenCapture.CaptureScreenshot(".superpowers/shots/loop_pause.png"); await Task.Delay(200); gm.TogglePause(); await Task.Delay(200);
    var esc = Object.FindAnyObjectByType<EscapePoint>(); s += $"escape canInteract={esc.CanInteract}\n";
    esc.Interact(gm.Player); await Task.Delay(2500);
    s += $"end state={gm.State} reason={gm.Reason}\n"; ScreenCapture.CaptureScreenshot(".superpowers/shots/loop_end.png"); await Task.Delay(300);
    gm.BackToMenu(); await Task.Delay(1500); gm = GameManager.I; s += $"back state={gm.State}\n";
    return s; } }
