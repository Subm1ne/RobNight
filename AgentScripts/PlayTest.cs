using System.Linq; using UnityEngine; using RobNight;
public static class PlayTest {
  public static string State() {
    var gm = GameManager.I; var s = $"state={gm.State} vals={gm.TotalValuables} time={gm.TimeLeft:F0}\n";
    foreach (var g in GuardAI.All) s += $"{g.GuardName} {g.State} sus={g.Suspicion:F2} pos={g.transform.position} vel={g.GetComponent<UnityEngine.AI.NavMeshAgent>().velocity.magnitude:F2} onMesh={g.GetComponent<UnityEngine.AI.NavMeshAgent>().isOnNavMesh}\n";
    return s; }
  public static string Start() { GameManager.I.StartRun(); return State(); }
  public static string Shot(string path) {
    var cam = Object.FindObjectsByType<Camera>().First(c => c.isActiveAndEnabled);
    var rt = new RenderTexture(1280, 720, 24); cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
    var t = new Texture2D(1280, 720, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0,0,1280,720),0,0); t.Apply();
    System.IO.File.WriteAllBytes(path, t.EncodeToPNG()); cam.targetTexture = null; RenderTexture.active = null; return path; }
}
public static class BluffTest {
  public static async System.Threading.Tasks.Task<string> Run(string excuse, int items) {
    var svc = Object.FindAnyObjectByType<BluffService>(); BluffResult res = default; bool done = false;
    var ctx = new BluffContext { GuardName = "Doyle", Room = "library", Clock = "01:40", ItemsCarried = items, Alarm = false };
    svc.StartCoroutine(svc.Judge(excuse, ctx, r => { res = r; done = true; }));
    while (!done) await System.Threading.Tasks.Task.Delay(100);
    return $"{res.Verdict} fb={res.Fallback} {res.Milliseconds}ms note={res.Note} line=\"{res.Line}\"";
  }
}
public static class FlowTest {
  public static string Confront() {
    var g = GuardAI.All.First(x => x.GuardName == "Doyle"); var p = GameManager.I.Player;
    var pos = g.transform.position + g.transform.forward * 4f; UnityEngine.AI.NavMesh.SamplePosition(pos, out var h, 2f, -1);
    p.Place(h.position, g.transform.eulerAngles.y + 180f); return PlayTest.State() + " player=" + p.transform.position; }
  public static string Submit(string s) { BluffDirector.I.Submit(s); return "ok"; }
  public static string Steal(int i) { var v = Object.FindObjectsByType<Valuable>().OrderBy(x => x.name).ElementAt(i); v.Interact(GameManager.I.Player); return v.DisplayName + " stolen=" + GameManager.I.Stolen; }
}
public static class EscapeTest {
  public static string Run() {
    for (int i = 0; i < 5; i++) FlowTest.Steal(i);
    var esc = Object.FindAnyObjectByType<EscapePoint>(); var p = GameManager.I.Player;
    p.Place(esc.transform.position + new Vector3(0, 0.05f, 1.5f), 180f);
    return $"stolen={GameManager.I.Stolen} canEscape={esc.CanInteract} prompt={esc.Prompt}"; }
  public static string Finish() { Object.FindAnyObjectByType<EscapePoint>().Interact(GameManager.I.Player); return GameManager.I.State + " " + GameManager.I.Reason; }
}
