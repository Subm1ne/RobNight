// Written with Claude: logs when the player's CharacterController is disabled during play.
using System.Threading.Tasks; using UnityEngine; using RobNight;
public static class CcProbe {
  public static async Task<string> Run() {
    var gm = GameManager.I; string s = "";
    if (gm.State != GameState.Menu) { gm.BackToMenu(); await Task.Delay(1500); gm = GameManager.I; }
    var cc = gm.Player.GetComponent<CharacterController>(); s += $"menu cc={cc.enabled}\n";
    gm.StartRun(); for (int i = 0; i < 20; i++) { await Task.Delay(100); s += $"{i}:{gm.State}/{cc.enabled}/{gm.Player.InTransit} "; }
    return s; } }
