// Written with Claude: points the bluff service at a dead port to prove the game keeps going with no model (fallback, no freeze).
using System.Threading.Tasks; using UnityEngine; using RobNight;
public static class OfflineTest {
  public static async Task<string> Run() {
    var svc = Object.FindAnyObjectByType<BluffService>(); var old = svc.Settings.endpoint; svc.Settings.endpoint = "http://127.0.0.1:1/api/chat";
    var ctx = new BluffContext { GuardName = "Doyle", Room = "library", Clock = "01:10", Round = 1 };
    BluffResult r = default; bool done = false; float t0 = Time.realtimeSinceStartup; int frames = Time.frameCount;
    svc.StartCoroutine(svc.Judge("I'm the plumber", ctx, x => { r = x; done = true; }));
    while (!done) await Task.Yield();
    svc.Settings.endpoint = old;
    return $"verdict={r.Verdict} fallback={r.Fallback} note={r.Note} line=\"{r.Line}\" wait={(Time.realtimeSinceStartup - t0):F2}s framesDuring={Time.frameCount - frames}"; } }
