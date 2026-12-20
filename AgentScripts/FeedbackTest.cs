// Written with Claude: checks this round's fixes in play mode: Esc read twice in one frame keeps the pause,
// a won bluff gives 15 s in which no guard or camera reacts, and the brass casing has a material.
using System.Linq; using System.Threading.Tasks; using UnityEngine; using RobNight;
public static class FeedbackTest {
  public static async Task<string> Run() {
    var gm = GameManager.I; if (gm.State == GameState.Menu) gm.StartRun();
    for (float t = 0; t < 0.5f; t += Time.deltaTime) await Task.Yield();
    string s = "";
    gm.TogglePause(); gm.TogglePause(); s += "esc twice same frame -> " + gm.State + "\n";
    await Task.Yield(); gm.TogglePause(); s += "esc next frame -> " + gm.State + "\n";
    var g = GuardAI.All.First(x => x.State != GuardState.Down);
    gm.BeginBluff(); g.ResolveBluff(BluffVerdict.Believe); gm.EndBluff();
    s += $"grace={gm.InGrace} left={(gm.GraceUntil - Time.time):F1}s states={string.Join(",", GuardAI.All.Select(x => x.State))}\n";
    var pc = gm.Player; var cc = pc.GetComponent<CharacterController>(); cc.enabled = false;
    pc.transform.position = g.transform.position + g.transform.forward * 3f; cc.enabled = true;
    for (float t = 0; t < 2f; t += Time.deltaTime) await Task.Yield();
    s += $"player in front of {g.GuardName} for 2 s: suspicion={g.Suspicion:F2} state={g.State}\n";
    var p = pc.GetComponent<Pistol>(); typeof(Pistol).GetMethod("Fire", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(p, null);
    await Task.Yield();
    var casing = GameObject.Find("Casing"); var mat = casing ? casing.GetComponent<Renderer>().sharedMaterial : null;
    s += "casing material=" + (mat ? mat.shader.name : "NONE") + "\n";
    return s; } }
