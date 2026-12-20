// Written with Claude: checks that a camera sees the thief exactly when he stands in its lit pool: feet placed on the floor
// just inside and just outside the light's cone edge, and in the middle of the pool.
using System.Linq; using System.Reflection; using System.Threading.Tasks; using UnityEngine; using RobNight;
public static class PoolMatchTest {
  public static async Task<string> Run(string camName) {
    var gm = GameManager.I; if (gm.State != GameState.Playing) { gm.StartRun(); for (int i = 0; i < 30; i++) await Task.Yield(); }
    foreach (var g in GuardAI.All.ToArray()) if (g) g.enabled = false;
    var c = Object.FindObjectsByType<SecurityCamera>().First(x => x.name == camName); c.enabled = false;   // freeze the sweep
    var cone = c.transform.Find("Cone").GetComponent<Light>();
    var sees = typeof(SecurityCamera).GetMethod("Sees", BindingFlags.NonPublic | BindingFlags.Instance);
    var p = gm.Player; var cc = p.GetComponent<CharacterController>(); string s = $"{camName} angle={cone.spotAngle} range={cone.range:F1}\n";
    foreach (var (label, off) in new[] { ("centre", 0f), ("inside edge", cone.spotAngle * 0.5f - 3f), ("outside edge", cone.spotAngle * 0.5f + 3f) })
      foreach (var side in new[] { 1f, -1f }) {
        if (off == 0f && side < 0) continue;
        var dir = Quaternion.AngleAxis(off * side, c.transform.up) * c.transform.forward;
        if (!Physics.Raycast(c.transform.position + dir * 0.6f, dir, out var h, 40f, ~0, QueryTriggerInteraction.Ignore)) { s += label + ": no floor\n"; continue; }
        cc.enabled = false; p.transform.position = h.point + h.normal * 0.02f; cc.enabled = true; await Task.Yield();
        var feet = p.transform.position + Vector3.up * 0.1f; Physics.Linecast(c.transform.position + (feet - c.transform.position).normalized * 0.4f, feet, out var lh, ~0, QueryTriggerInteraction.Ignore);
        s += $"{label}{(side < 0 ? " (other side)" : "")}: sees={sees.Invoke(c, new object[] { p })} dist={(feet - c.transform.position).magnitude:F1} block={(lh.collider ? lh.collider.name : "-")}\n"; }
    return s; } }
