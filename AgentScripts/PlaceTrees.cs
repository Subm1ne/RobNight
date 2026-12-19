// Written with Claude: converts the Big Oak materials to URP and places oak / spruce models where the garden
// script planted trees (Assets/_Project/Data/trees.tsv), with trunk colliders.
using System.Globalization; using System.IO; using System.Linq; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.Rendering;
public static class PlaceTrees {
  const string Oak = "Assets/ALP_Assets/Big Oak Tree FREE/";
  static Texture2D T(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>(Oak + "Models/Textures/" + n);
  static void Normal(string n) { var ti = AssetImporter.GetAtPath(Oak + "Models/Textures/" + n) as TextureImporter; if (ti && ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; ti.SaveAndReimport(); } }
  public static string Run() {
    var lit = Shader.Find("Universal Render Pipeline/Lit");
    Normal("barkOak001_N.png"); Normal("BranchesOak001_N.png");
    var trunk = AssetDatabase.LoadAssetAtPath<Material>(Oak + "Models/Materials/Trunk01.mat");
    trunk.shader = lit; trunk.SetTexture("_BaseMap", T("barkOak001.png")); trunk.SetTexture("_BumpMap", T("barkOak001_N.png")); trunk.EnableKeyword("_NORMALMAP");
    trunk.SetTexture("_OcclusionMap", T("barkOak001_AO.png")); trunk.EnableKeyword("_OCCLUSIONMAP"); trunk.SetColor("_BaseColor", new Color(0.8f, 0.8f, 0.8f)); trunk.SetFloat("_Smoothness", 0.15f);
    foreach (var n in new[] { "Branches001", "BillboardBigOak01" }) {
      var m = AssetDatabase.LoadAssetAtPath<Material>(Oak + "Models/Materials/" + n + ".mat");
      var tex = n == "Branches001" ? T("BranchesOak001.tif") : T("BigOakBillboard01.tif");
      m.shader = lit; m.SetTexture("_BaseMap", tex); m.SetColor("_BaseColor", new Color(0.7f, 0.78f, 0.65f));
      if (n == "Branches001") { m.SetTexture("_BumpMap", T("BranchesOak001_N.png")); m.EnableKeyword("_NORMALMAP"); }
      m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", 0.45f); m.EnableKeyword("_ALPHATEST_ON"); m.renderQueue = (int)RenderQueue.AlphaTest;
      m.SetFloat("_Cull", 0f); m.SetFloat("_Smoothness", 0.1f); m.SetFloat("_Metallic", 0f); EditorUtility.SetDirty(m); }
    EditorUtility.SetDirty(trunk); AssetDatabase.SaveAssets();

    var oak = AssetDatabase.LoadAssetAtPath<GameObject>(Oak + "Prefabs/OakBigTree01_pr.prefab");
    var spruce = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Realistic Tree/Prefabs/URP/Spruce/Spruce 7.prefab");
    var old = GameObject.Find("Trees"); if (old) Object.DestroyImmediate(old);
    var root = new GameObject("Trees"); root.isStatic = true;
    var rng = new System.Random(11); int n2 = 0; float hOak = 0, hSp = 0;
    foreach (var line in File.ReadAllLines("Assets/_Project/Data/trees.tsv")) {
      var f = line.Split('\t'); if (f.Length < 4) continue;
      float x = float.Parse(f[1], CultureInfo.InvariantCulture), y = float.Parse(f[2], CultureInfo.InvariantCulture), z = float.Parse(f[3], CultureInfo.InvariantCulture);
      bool cone = f[0] == "cone"; var src = cone ? spruce : oak;
      var t = (GameObject)PrefabUtility.InstantiatePrefab(src, root.transform);
      t.transform.position = new Vector3(-x, z, -y); t.transform.rotation = Quaternion.Euler(0, (float)rng.NextDouble() * 360f, 0);
      var b = new Bounds(t.transform.position, Vector3.zero); foreach (var r in t.GetComponentsInChildren<Renderer>()) if (!r.name.ToLower().Contains("billboard")) b.Encapsulate(r.bounds);
      float target = cone ? 11f + (float)rng.NextDouble() * 3f : 9f + (float)rng.NextDouble() * 3f;
      t.transform.localScale = Vector3.one * (target / Mathf.Max(0.1f, b.size.y));
      if (cone) hSp = b.size.y; else hOak = b.size.y;
      foreach (var c in t.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
      var cap = t.AddComponent<CapsuleCollider>(); cap.radius = 0.45f / t.transform.localScale.x; cap.height = 4f / t.transform.localScale.x; cap.center = Vector3.up * cap.height * 0.5f;
      foreach (var r in t.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.On;
      n2++; }
    EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene()); EditorSceneManager.SaveOpenScenes();
    return "trees=" + n2 + " oakRawH=" + hOak.ToString("F1") + " spruceRawH=" + hSp.ToString("F1"); } }
