// Written with Claude: measures frame time at a few spots and reports light/shadow counts and URP settings.
using System.Linq; using System.Threading.Tasks; using UnityEngine; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal; using RobNight;
public static class FpsProbe {
  public static async Task<string> Run() {
    var gm = GameManager.I; if (gm.State != GameState.Playing) { if (gm.State == GameState.Menu) gm.StartRun(); else gm.Restart(); await Task.Delay(1000); gm = GameManager.I; }
    QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1;
    var lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
    string s = $"lights={lights.Length} enabled={lights.Count(l => l.enabled && l.gameObject.activeInHierarchy)} shadowed={lights.Count(l => l.shadows != LightShadows.None && l.enabled)} renderers={Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Length}\n";
    var urp = (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
    s += $"urp={urp.name} renderScale={urp.renderScale} msaa={urp.msaaSampleCount} hdr={urp.supportsHDR} addShadows={urp.supportsAdditionalLightShadows} shadowRes={urp.additionalLightsShadowmapResolution} mainShadowDist={urp.shadowDistance} cascades={urp.shadowCascadeCount} q={QualitySettings.GetQualityLevel()}\n";
    var spots = new[] { (new Vector3(-16f, 0f, -36f), 0f, "garden start"), (new Vector3(0f, 0f, 2f), 180f, "hall"), (new Vector3(-6.5f, 4f, 9.3f), 180f, "upstairs") };
    foreach (var (pos, yaw, name) in spots) {
      gm.Player.Place(pos, yaw); await Task.Delay(700);
      float t = 0; int n = 0; float worst = 0; float t0 = Time.realtimeSinceStartup;
      while (Time.realtimeSinceStartup - t0 < 2.5f) { await Task.Yield(); float dt = Time.unscaledDeltaTime; t += dt; n++; worst = Mathf.Max(worst, dt); }
      s += $"{name}: avg {1000f * t / n:F1} ms ({n / t:F0} fps) worst {worst * 1000f:F0} ms\n"; }
    QualitySettings.vSyncCount = 1; return s; } }
