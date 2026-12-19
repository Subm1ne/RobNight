// Written with Claude: makes the particle and bullet-hole materials the gun effects load from Resources.
using UnityEditor; using UnityEngine;
public static class FxMaterials {
  static Texture2D Tex(string path, System.Func<float, float, Color> f) {
    int n = 64; var t = new Texture2D(n, n, TextureFormat.RGBA32, true);
    for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) t.SetPixel(x, y, f((x + 0.5f) / n * 2 - 1, (y + 0.5f) / n * 2 - 1));
    t.Apply(); System.IO.File.WriteAllBytes(path, t.EncodeToPNG()); AssetDatabase.ImportAsset(path);
    var ti = (TextureImporter)AssetImporter.GetAtPath(path); ti.alphaIsTransparency = true; ti.wrapMode = TextureWrapMode.Clamp; ti.SaveAndReimport();
    return AssetDatabase.LoadAssetAtPath<Texture2D>(path); }
  static Material Particle(string name, Texture2D tex, bool additive) {
    var m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
    m.SetTexture("_BaseMap", tex); m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", additive ? 2f : 0f);
    m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = 3000;
    m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
    m.SetFloat("_DstBlend", (float)(additive ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
    m.SetFloat("_ZWrite", 0f); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); if (additive) m.EnableKeyword("_BLENDMODE_ADD");
    AssetDatabase.DeleteAsset("Assets/_Project/Resources/" + name + ".mat"); AssetDatabase.CreateAsset(m, "Assets/_Project/Resources/" + name + ".mat"); return m; }
  public static string Run() {
    var soft = Tex("Assets/_Project/Art/Textures/T_FX_Soft.png", (u, v) => { float d = Mathf.Clamp01(1 - Mathf.Sqrt(u * u + v * v)); return new Color(1, 1, 1, d * d); });
    var hole = Tex("Assets/_Project/Art/Textures/T_FX_Hole.png", (u, v) => { float d = Mathf.Sqrt(u * u + v * v); float a = d < 0.25f ? 1f : Mathf.Clamp01(1 - (d - 0.25f) / 0.75f) * 0.7f; float k = d < 0.25f ? 0.02f : 0.12f; return new Color(k, k * 0.95f, k * 0.9f, a); });
    Particle("M_FX_Additive", soft, true); Particle("M_FX_Alpha", soft, false);
    var s = new Material(Shader.Find("Universal Render Pipeline/Unlit")); s.SetTexture("_BaseMap", hole); s.SetFloat("_Surface", 1f); s.SetFloat("_Blend", 0f);
    s.SetOverrideTag("RenderType", "Transparent"); s.renderQueue = 2990; s.SetFloat("_SrcBlend", 5f); s.SetFloat("_DstBlend", 10f); s.SetFloat("_ZWrite", 0f); s.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
    AssetDatabase.DeleteAsset("Assets/_Project/Resources/M_FX_Scorch.mat"); AssetDatabase.CreateAsset(s, "Assets/_Project/Resources/M_FX_Scorch.mat");
    AssetDatabase.SaveAssets(); return "ok"; } }
