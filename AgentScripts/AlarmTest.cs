// Written with Claude: walks the thief from the spawn to the back door and reports camera heat / alarm; also tests jump.
using System.Linq; using System.Threading.Tasks; using UnityEngine; using RobNight;
public static class AlarmTest {
  public static async Task<string> Walk(bool crouch, float speed) {
    var gm = GameManager.I; if (gm.State == GameState.Menu) gm.StartRun(); else gm.Restart();
    await Task.Delay(1500); gm = GameManager.I; var p = gm.Player;
    foreach (var g in GuardAI.All.ToArray()) g.gameObject.SetActive(false);   // cameras only
    var f = typeof(PlayerController).GetProperty("Crouching"); f.SetValue(p, crouch);
    Vector3 a = new(-16f, -0.49f, -36f), b = new(0f, -0.49f, -10.6f); float d = Vector3.Distance(a, b), t = 0, maxHeat = 0;
    while (t * speed < d) { var pos = Vector3.Lerp(a, b, t * speed / d); p.Place(pos, 30f); f.SetValue(p, crouch);
      foreach (var c in Object.FindObjectsByType<SecurityCamera>()) maxHeat = Mathf.Max(maxHeat, c.Heat);
      if (gm.Alarm) return $"crouch={crouch} ALARM at {pos:F1} heat={maxHeat:F2}"; await Task.Yield(); t += Time.deltaTime; }
    for (float w = 0; w < 4f; w += Time.deltaTime) { if (gm.Alarm) return $"crouch={crouch} ALARM while picking"; await Task.Yield(); }
    return $"crouch={crouch} reached door, no alarm, maxHeat={maxHeat:F2}"; }
  public static async Task<string> Jump() {
    var st = UnityEngine.InputSystem.InputSystem.settings; var old = st.editorInputBehaviorInPlayMode; var oldBg = st.backgroundBehavior; st.backgroundBehavior = UnityEngine.InputSystem.InputSettings.BackgroundBehavior.IgnoreFocus;
    st.editorInputBehaviorInPlayMode = UnityEngine.InputSystem.InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
    try {
    var gm = GameManager.I; var p = gm.Player; p.Place(new Vector3(-16f, -0.49f, -30f), 0f); for (int i = 0; i < 20; i++) await Task.Yield();
    var cc = p.GetComponent<CharacterController>(); string g0 = "grounded=" + cc.isGrounded; float y0 = p.transform.position.y, top = y0;
    var kb = UnityEngine.InputSystem.Keyboard.current;
    bool ok = p.TryJump(cc.isGrounded); g0 += " jumped=" + ok;
    for (float t = 0; t < 1f; t += Time.deltaTime) { top = Mathf.Max(top, p.transform.position.y); await Task.Yield(); }
    return g0 + $" jump height={top - y0:F2}"; } finally { st.editorInputBehaviorInPlayMode = old; st.backgroundBehavior = oldBg; } } }
