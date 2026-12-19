// Written with Claude: drives the lock-picking minigame by hand (perfect presses, then a miss) and screenshots it.
using System.Linq; using System.Reflection; using System.Threading.Tasks; using UnityEngine; using RobNight;
public static class LockTest {
  static T F<T>(object o, string n) => (T)o.GetType().GetField(n, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(o);
  static void Call(object o, string n) => o.GetType().GetMethod(n, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(o, null);
  public static async Task<string> Run() {
    var gm = GameManager.I; if (gm.State == GameState.Menu) gm.StartRun(); else if (gm.State != GameState.Playing) gm.Restart();
    await Task.Delay(1200); gm = GameManager.I;
    foreach (var g in GuardAI.All.ToArray()) g.gameObject.SetActive(false);
    var door = Object.FindObjectsByType<LockedDoor>().First(d => d.Label == "back door");
    door.Interact(gm.Player); await Task.Delay(600);
    string s = $"active={LockpickGame.Active} pins={F<int>(LockpickGame.I, "pins")}";
    ScreenCapture.CaptureScreenshot(".superpowers/shots/lock1.png"); await Task.Delay(200);
    Call(LockpickGame.I, "Set"); await Task.Delay(150); Call(LockpickGame.I, "Miss"); await Task.Delay(60);
    s += $" afterSetMiss current={F<int>(LockpickGame.I, "current")}";
    await Task.Delay(300); Call(LockpickGame.I, "Set"); await Task.Delay(200);
    ScreenCapture.CaptureScreenshot(".superpowers/shots/lock2.png"); await Task.Delay(200);
    int guard = 0; while (LockpickGame.Active && guard++ < 10) { Call(LockpickGame.I, "Set"); await Task.Delay(150); }
    await Task.Delay(1000);
    return s + $" done active={LockpickGame.Active} open={door.IsOpen}"; } }
