// Written with Claude: A/B frame-time test at the garden start with one feature switched off at a time.
using System.Linq; using Object = UnityEngine.Object; using System.Threading.Tasks; using UnityEngine; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal; using RobNight;
public static class FpsAB {
  static async Task<float> Measure() { await Task.Delay(400); float t = 0; int n = 0; float t0 = Time.realtimeSinceStartup; while (Time.realtimeSinceStartup - t0 < 2f) { await Task.Yield(); t += Time.unscaledDeltaTime; n++; } return 1000f * t / n; }
  public static async Task<string> Run(float x, float z, float yaw) {
    var gm = GameManager.I; QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1;
    gm.Player.Place(new Vector3(x, 0f, z), yaw);
    var urp = (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
    string s = $"base {await Measure():F1}\n";
    int cas = urp.shadowCascadeCount; float dist = urp.shadowDistance; urp.shadowCascadeCount = 1; urp.shadowDistance = 30f; s += $"1 cascade 30m {await Measure():F1}\n"; urp.shadowCascadeCount = cas; urp.shadowDistance = dist;
    var trees = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r => r.name.ToLower().Contains("tree") || r.name.ToLower().Contains("oak") || r.name.ToLower().Contains("spruce") || (r.transform.parent && (r.transform.parent.name.ToLower().Contains("tree")))).ToArray();
    foreach (var r in trees) r.enabled = false; s += $"trees off ({trees.Length}) {await Measure():F1}\n"; foreach (var r in trees) r.enabled = true;
    var fps2 = Object.FindObjectsByType<CameraFootprint>(FindObjectsSortMode.None); foreach (var f in fps2) f.enabled = false; s += $"footprints off {await Measure():F1}\n"; foreach (var f in fps2) f.enabled = true;
    var ls = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l => l.type != LightType.Directional && l.enabled).ToArray(); var far = ls.Where(l => Vector3.Distance(l.transform.position, gm.Player.transform.position) > 25f).ToArray();
    foreach (var l in far) l.enabled = false; s += $"lights >25m off ({far.Length}/{ls.Length}) {await Measure():F1}\n"; foreach (var l in far) l.enabled = true;
    var sh = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r => r.shadowCastingMode != ShadowCastingMode.Off).ToArray(); var keep = sh.Select(r => r.shadowCastingMode).ToArray();
    foreach (var r in sh) r.shadowCastingMode = ShadowCastingMode.Off; s += $"no shadow casters ({sh.Length}) {await Measure():F1}\n"; for (int i = 0; i < sh.Length; i++) sh[i].shadowCastingMode = keep[i];
    var data = urp.GetType().GetProperty("rendererDataList", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.GetValue(urp) as ScriptableRendererData[];
    var ssao = data?[0].rendererFeatures.FirstOrDefault(f => f.name.Contains("SSAO") || f.GetType().Name.Contains("Occlusion"));
    if (ssao) { ssao.SetActive(false); s += $"ssao off {await Measure():F1}\n"; ssao.SetActive(true); }
    var c = Camera.main.GetUniversalAdditionalCameraData(); var aa = c.antialiasing; c.antialiasing = AntialiasingMode.FastApproximateAntialiasing; s += $"fxaa instead of {aa} {await Measure():F1}\n"; c.antialiasing = aa;
    QualitySettings.vSyncCount = 1; return s; } }
