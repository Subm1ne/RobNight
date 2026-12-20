// Written with Claude: builds URP Lit materials for the Mixamo SWAT from its extracted textures (diffuse, normal,
// glossiness as smoothness) and remaps the FBX's two materials onto them; textures capped at 2048 to save memory.
using UnityEditor; using UnityEngine; using System.Linq;
public static class SwatMats {
  const string D = "Assets/_Project/Art/Characters/Mixamo/", T = D + "SWAT_Textures/", P = D + "SWAT.fbx";
  public static string Run() {
    foreach (var g in AssetDatabase.FindAssets("t:Texture2D", new[] { T.TrimEnd('/') })) {
      var path = AssetDatabase.GUIDToAssetPath(g); var ti = (TextureImporter)AssetImporter.GetAtPath(path);
      ti.maxTextureSize = 2048; ti.textureType = path.Contains("_Normal") ? TextureImporterType.NormalMap : TextureImporterType.Default;
      ti.sRGBTexture = path.Contains("_Diffuse") || path.Contains("_Emissive"); ti.SaveAndReimport(); }
    var mi = (ModelImporter)AssetImporter.GetAtPath(P); string s = "";
    foreach (var (src, set) in new[] { ("Ch15_body", "1001"), ("Ch15_body1", "1002") }) {
      var mp = D + $"M_SWAT_{set}.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(mp);
      if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, mp); }
      m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(T + $"Ch15_{set}_Diffuse.png"));
      var n = AssetDatabase.LoadAssetAtPath<Texture2D>(T + $"Ch15_{set}_Normal.png"); m.SetTexture("_BumpMap", n); m.EnableKeyword("_NORMALMAP");
      m.SetFloat("_Smoothness", 0.35f); m.color = Color.white; EditorUtility.SetDirty(m);
      mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), src), m); s += src + "->" + m.name + " "; }
    mi.SaveAndReimport(); AssetDatabase.SaveAssets(); return s; } }
