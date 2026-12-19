// Written with Claude: tames over-glossy surfaces. Several packed Poly Haven roughness maps read as near-mirror at
// night (parquet ~0.9 smoothness, grass 0.3), which made floors mirror-like and furniture sparkle under the lamps.
using UnityEditor; using UnityEngine;
public static class Gloss {
  public static string Run() {
    var scale = new System.Collections.Generic.Dictionary<string, float> {
      {"M_FloorHerringbone",0.55f},{"M_FloorParquet",0.6f},{"M_WoodDark",0.75f},{"M_Grass",0.3f},{"M_Hedge",0.3f},{"M_PathBrick",0.6f},
      {"M_Carpet",0.3f},{"M_Velvet",0.4f},{"M_Brick",0.55f},{"M_StoneGrey",0.6f},{"M_RoofSlate",0.6f},{"M_Wallpaper",0.6f},
      {"M_PlasterCream",0.6f},{"M_PlasterGreen",0.6f},{"M_PlasterSage",0.6f},{"M_PlasterBlue",0.6f},{"M_TrimWhite",0.7f},{"M_Marble",0.85f},{"M_FireMarble",0.85f} };
    string s = "";
    foreach (var kv in scale) {
      foreach (var id in AssetDatabase.FindAssets(kv.Key + " t:Material")) { var p = AssetDatabase.GUIDToAssetPath(id);
        if (System.IO.Path.GetFileNameWithoutExtension(p) != kv.Key) continue;
        var m = AssetDatabase.LoadAssetAtPath<Material>(p); m.SetFloat("_Smoothness", kv.Value); EditorUtility.SetDirty(m); s += kv.Key + " "; } }
    int g = 0;
    foreach (var id in AssetDatabase.FindAssets("t:Material")) { var m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(id));
      if (!m || !m.shader.name.StartsWith("Shader Graphs/glTF") || !m.HasProperty("roughnessFactor")) continue;
      if (m.name.ToLower().Contains("glass")) continue;
      // glTF: roughness = factor * map. A floor on the factor keeps the map's detail but stops mirror-like props
      if (m.GetFloat("roughnessFactor") < 1f) { m.SetFloat("roughnessFactor", Mathf.Max(m.GetFloat("roughnessFactor"), 0.6f)); EditorUtility.SetDirty(m); g++; } }
    AssetDatabase.SaveAssets(); return s + " | gltf raised=" + g; } }
