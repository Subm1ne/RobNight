// Written with Claude: softer lit windows (a painted room glow instead of flat yellow), a dark room pane behind
// windows that have nothing behind them, tamer porch lights with soft shadows, and a baked reflection probe.
using System.Linq; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;
public static class WindowLook {
  const string Dir = "Assets/_Project/Art/Materials/";
  static float S(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3 - 2 * x); }
  public static string Run() {
    string s = "";
    // --- room glow texture. Pane UVs are metres: u = -w/2..w/2 across, v = 0..h up (kit.world_uv); the material tiling maps a 1.3 x 2.4 m window onto it
    const int W = 128, H = 256; var tex = new Texture2D(W, H, TextureFormat.RGBA32, true, false);
    var px = new Color[W * H];
    for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) {
      float u = (x + 0.5f) / W, v = (y + 0.5f) / H, cx = Mathf.Abs(u - 0.5f) * 2f;
      float lamp = Mathf.Exp(-(Mathf.Pow((u - 0.5f) * 2.2f, 2) + Mathf.Pow((v - 0.86f) * 3.2f, 2)));   // ceiling light near the top
      float wall = Mathf.Lerp(0.35f, 0.75f, S(0.0f, 0.9f, v));                                          // floor darker than the ceiling
      float curtain = Mathf.Lerp(1f, 0.32f, S(0.62f, 0.9f, cx));                                         // drawn curtains at the sides
      float sill = Mathf.Lerp(0.55f, 1f, S(0.0f, 0.18f, v));
      float k = Mathf.Clamp01((wall + lamp * 0.55f) * curtain * sill);
      var warm = new Color(1f, 0.66f, 0.34f); var curt = new Color(0.55f, 0.2f, 0.12f);
      var c = Color.Lerp(curt, warm, S(0.4f, 0.75f, curtain)) * k; c.a = 1f; px[y * W + x] = c; }
    tex.SetPixels(px); tex.Apply();
    System.IO.File.WriteAllBytes(Dir + "T_WindowRoomGlow.png", tex.EncodeToPNG()); AssetDatabase.ImportAsset(Dir + "T_WindowRoomGlow.png");
    var ti = (TextureImporter)AssetImporter.GetAtPath(Dir + "T_WindowRoomGlow.png"); ti.wrapMode = TextureWrapMode.Clamp; ti.sRGBTexture = true; ti.SaveAndReimport();
    var glow = AssetDatabase.LoadAssetAtPath<Texture2D>(Dir + "T_WindowRoomGlow.png");
    var lit = AssetDatabase.LoadAssetAtPath<Material>(Dir + "M_WindowLitWarm.mat");
    foreach (var prop in new[] { "_BaseMap", "_EmissionMap" }) { lit.SetTexture(prop, glow); lit.SetTextureScale(prop, new Vector2(1f / 1.3f, 1f / 2.4f)); lit.SetTextureOffset(prop, new Vector2(0.5f, 0f)); }
    lit.SetColor("_BaseColor", new Color(0.35f, 0.3f, 0.26f)); lit.EnableKeyword("_EMISSION"); lit.SetColor("_EmissionColor", new Color(1f, 0.82f, 0.62f) * 0.85f);
    lit.SetFloat("_Smoothness", 0.2f); EditorUtility.SetDirty(lit); s += "lit window: room glow, emission 0.85 (was 1.3 flat); ";
    // --- dark room pane for windows with no room behind them
    var dark = AssetDatabase.LoadAssetAtPath<Material>(Dir + "M_WindowInterior.mat");
    if (!dark) { dark = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "M_WindowInterior" }; AssetDatabase.CreateAsset(dark, Dir + "M_WindowInterior.mat"); }
    foreach (var prop in new[] { "_BaseMap", "_EmissionMap" }) { dark.SetTexture(prop, glow); dark.SetTextureScale(prop, new Vector2(1f / 1.3f, 1f / 2.4f)); dark.SetTextureOffset(prop, new Vector2(0.5f, 0f)); }
    dark.SetColor("_BaseColor", new Color(0.05f, 0.045f, 0.04f)); dark.EnableKeyword("_EMISSION"); dark.SetColor("_EmissionColor", new Color(0.08f, 0.07f, 0.09f)); dark.SetFloat("_Smoothness", 0.1f);
    EditorUtility.SetDirty(dark); AssetDatabase.SaveAssets();
    // --- reimport the shell so the new pane picks up M_WindowInterior
    var mi = (ModelImporter)AssetImporter.GetAtPath("Assets/_Project/Art/Models/Mansion/Mansion_Shell.fbx");
    mi.SearchAndRemapMaterials(ModelImporterMaterialName.BasedOnMaterialName, ModelImporterMaterialSearch.Everywhere); mi.SaveAndReimport();
    var wr = GameObject.Find("Windows").GetComponent<MeshRenderer>(); s += "window mats=" + string.Join(",", wr.sharedMaterials.Select(m => m ? m.name : "null")) + "; ";
    // --- porch lights: no blow-out, soft shadows
    foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Include)) {
      var p = l.transform.position; if (!(p.z > 10.5f && p.z < 17f && Mathf.Abs(p.x) < 9f) || l.type == LightType.Directional) continue;
      float before = l.intensity;
      if (l.name.StartsWith("Light_Flood")) l.intensity = 8f; else if (l.name == "DoorLantern") l.intensity = 2.6f; else if (l.name == "PorchLight") l.intensity = 1.6f;
      l.shadows = LightShadows.Soft; l.shadowStrength = 0.85f; EditorUtility.SetDirty(l); s += $"{l.name} {before}->{l.intensity} soft; "; }
    // --- reflection probes: hall and front of the house, baked
    foreach (var (name, pos, size) in new[] { ("RP_Hall", new Vector3(0f, 3.5f, -2f), new Vector3(12f, 8f, 16f)), ("RP_Front", new Vector3(0f, 3f, 18f), new Vector3(40f, 12f, 16f)) }) {
      var go = GameObject.Find(name); if (!go) go = new GameObject(name); go.transform.position = pos;
      var rp = go.GetComponent<ReflectionProbe>(); if (!rp) rp = go.AddComponent<ReflectionProbe>();
      rp.mode = UnityEngine.Rendering.ReflectionProbeMode.Baked; rp.size = size; rp.boxProjection = true; rp.resolution = 256; rp.hdr = true; rp.intensity = 1f; rp.importance = 2;
      var lighting = GameObject.Find("Lighting"); if (lighting) go.transform.SetParent(lighting.transform, true);
      EditorUtility.SetDirty(rp); }
    EditorSceneManager.MarkSceneDirty(wr.gameObject.scene); EditorSceneManager.SaveOpenScenes();
    var scenePath = System.IO.Path.ChangeExtension(EditorSceneManager.GetActiveScene().path, null); System.IO.Directory.CreateDirectory(scenePath);
    foreach (var n in new[] { "RP_Hall", "RP_Front" }) { var rp = GameObject.Find(n).GetComponent<ReflectionProbe>();
      bool ok = UnityEditor.Lightmapping.BakeReflectionProbe(rp, scenePath + "/" + n + ".exr"); AssetDatabase.Refresh();
      rp.bakedTexture = AssetDatabase.LoadAssetAtPath<Texture>(scenePath + "/" + n + ".exr"); EditorUtility.SetDirty(rp); s += $"{n} baked={ok}; "; }
    EditorSceneManager.MarkSceneDirty(wr.gameObject.scene); EditorSceneManager.SaveOpenScenes();
    return s; } }
