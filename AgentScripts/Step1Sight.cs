using System.Linq; using System.Threading.Tasks; using UnityEngine; using RobNight;
public static class Step1Sight {
  public static async Task<string> Run(float dist, bool crouch, string room) {
    var gm = GameManager.I; if (gm.State == GameState.Menu) gm.StartRun();
    while (Time.time < gm.RunStartTime + 4.2f) await Task.Delay(100);
    var g = GuardAI.All.First(x => x.GuardName == "Doyle"); var p = gm.Player;
    var c = GameObject.Find("Anchor_Room_" + room).transform.position;
    UnityEngine.AI.NavMesh.SamplePosition(c, out var hp, 3f, -1); p.Place(hp.position, 0);
    UnityEngine.AI.NavMesh.SamplePosition(hp.position + Vector3.forward * dist, out var hg, 3f, -1);
    var ag = g.GetComponent<UnityEngine.AI.NavMeshAgent>(); ag.Warp(hg.position); ag.ResetPath();
    g.transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(hp.position - hg.position, Vector3.up));
    p.transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(hg.position - hp.position, Vector3.up));
    if (crouch) typeof(PlayerController).GetProperty("Crouching").SetValue(p, true);
    string s = $"d={Vector3.Distance(g.transform.position, p.transform.position):F1}\n"; float t0 = Time.time;
    for (int i = 0; i < 14; i++) { await Task.Delay(300); s += $"t={Time.time - t0:F1} {g.State} sus={g.Suspicion:F2} sees={g.SeesPlayer} light={LightMeter.Level:F2}\n"; if (g.State == GuardState.Challenge) break; }
    return s; } }
