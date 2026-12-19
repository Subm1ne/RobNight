// Written with Claude: screenshot of a named guard from a few metres in front of him.
using System.Linq; using System.Threading.Tasks; using UnityEngine; using RobNight;
public static class GuardShot {
  public static async Task<string> Run(string guard, string file, float dist) {
    var gm = GameManager.I; if (gm.State == GameState.Menu) gm.StartRun();
    await Task.Delay(300);
    var g = GuardAI.All.First(x => x.GuardName == guard);
    g.GetComponent<UnityEngine.AI.NavMeshAgent>().isStopped = true;
    var at = g.transform.position + g.transform.forward * dist;
    UnityEngine.AI.NavMesh.SamplePosition(at, out var h, 2f, -1);
    var dir = g.transform.position - h.position; float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
    gm.Player.Place(h.position, yaw);
    typeof(PlayerController).GetField("pitch", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(gm.Player, 5f);
    await Task.Delay(500); ScreenCapture.CaptureScreenshot(".superpowers/shots/" + file + ".png"); await Task.Delay(300);
    return g.State + " anim=" + (g.GetComponentInChildren<Animator>() ? g.GetComponentInChildren<Animator>().avatar.name : "none"); } }
