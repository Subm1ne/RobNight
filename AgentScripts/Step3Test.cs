using System.Linq; using System.Threading.Tasks; using UnityEngine; using RobNight;
public static class Step3Test {
  public static async Task<string> Run() {
    var gm = GameManager.I; if (gm.State == GameState.Menu) gm.StartRun(); string s = "";
    var p = gm.Player;
    await Task.Delay(500);
    // locked back door blocks, then opens
    var door = Object.FindObjectsByType<LockedDoor>().First(d => d.Label == "back door");
    p.Place(new Vector3(0, -0.45f, -12.5f), 0); await Task.Delay(300);
    var cc = p.GetComponent<CharacterController>(); for (int i = 0; i < 40; i++) { cc.Move(Vector3.forward * 0.1f); await Task.Delay(10); }
    s += $"blocked z={p.transform.position.z:F2} (door at -9.91)\n";
    door.Open(); await Task.Delay(1200);
    for (int i = 0; i < 40; i++) { cc.Move(Vector3.forward * 0.1f); await Task.Delay(10); }
    s += $"after open z={p.transform.position.z:F2}\n";
    // passages
    foreach (var ps in Object.FindObjectsByType<Passage>().OrderBy(x => x.name)) { ps.Interact(p); await Task.Delay(150); s += $"{ps.name} -> {p.transform.position:F1} grounded={cc.isGrounded}\n"; }
    // hide in front of a guard
    var g = GuardAI.All.First(x => x.GuardName == "Doyle");
    var hs = Object.FindObjectsByType<HideSpot>().Where(h => h.Label != "curtains" && Mathf.Abs(h.Inside.y) < 1f).OrderBy(h => (h.Inside - g.transform.position).sqrMagnitude).First();
    hs.Interact(p); await Task.Delay(250); ScreenCapture.CaptureScreenshot(".superpowers/shots/hide_mid.png"); await Task.Delay(900); ScreenCapture.CaptureScreenshot(".superpowers/shots/hide_in.png"); await Task.Delay(150);
    s += $"hidden={p.Hidden} in {hs.name}; guard sees={g.SeesPlayer}\n";
    hs.Exit(p); await Task.Delay(700); s += $"after exit hidden={p.Hidden} pos={p.transform.position:F1}\n";
    // shoot a guard
    var w = GuardAI.All.First(x => x.GuardName == "Whitlock"); var ag = w.GetComponent<UnityEngine.AI.NavMeshAgent>();
    var wp = w.transform.position; UnityEngine.AI.NavMesh.SamplePosition(wp - w.transform.forward * 4f, out var hh, 2f, -1);
    p.Place(hh.position, Quaternion.LookRotation(Vector3.ProjectOnPlane(wp - hh.position, Vector3.up)).eulerAngles.y); await Task.Delay(200);
    typeof(Pistol).GetMethod("Fire", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(p.GetComponent<Pistol>(), null);
    await Task.Delay(800); s += $"Whitlock state={w.State} ammo={p.GetComponent<Pistol>().Ammo} down={gm.GuardsDown}\n";
    s += $"layer XRay={LayerMask.NameToLayer("XRay")}";
    return s; } }
