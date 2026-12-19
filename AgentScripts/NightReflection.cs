// Written with Claude: the scene has no skybox, so Unity fell back to a bright default sky for reflections and every
// glossy or metal surface reflected cyan. This bakes a small night cubemap (navy above, near black below, a warm
// band at the horizon from the house lights) and makes it the environment reflection.
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.Rendering;
public static class NightReflection {
  public static string Run() {
    const string path = "Assets/_Project/Settings/Night_Reflection.cubemap";
    int n = 64; var cm = new Cubemap(n, TextureFormat.RGBAHalf, true);
    Color top = new(0.05f, 0.065f, 0.12f), horizon = new(0.09f, 0.075f, 0.07f), bottom = new(0.02f, 0.02f, 0.025f);
    foreach (CubemapFace f in System.Enum.GetValues(typeof(CubemapFace))) {
      if (f == CubemapFace.Unknown) continue;
      var px = new Color[n * n];
      for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) {
        float u = (x + 0.5f) / n * 2 - 1, v = (y + 0.5f) / n * 2 - 1; Vector3 d;
        switch (f) { case CubemapFace.PositiveX: d = new Vector3(1, -v, -u); break; case CubemapFace.NegativeX: d = new Vector3(-1, -v, u); break;
          case CubemapFace.PositiveY: d = new Vector3(u, 1, v); break; case CubemapFace.NegativeY: d = new Vector3(u, -1, -v); break;
          case CubemapFace.PositiveZ: d = new Vector3(u, -v, 1); break; default: d = new Vector3(-u, -v, -1); break; }
        float h = d.normalized.y;
        px[y * n + x] = h >= 0 ? Color.Lerp(horizon, top, Mathf.Pow(h, 0.5f)) : Color.Lerp(horizon, bottom, Mathf.Pow(-h, 0.4f)); }
      cm.SetPixels(px, f); }
    cm.Apply(true);
    AssetDatabase.DeleteAsset(path); AssetDatabase.CreateAsset(cm, path);
    RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
    RenderSettings.customReflectionTexture = AssetDatabase.LoadAssetAtPath<Cubemap>(path);
    RenderSettings.reflectionIntensity = 1f;
    EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene()); EditorSceneManager.SaveOpenScenes();
    return "ok"; } }
