// Written with Claude: swaps the low-poly ithappy guards for the realistic Bodyguard and Police officer models.
// Converts their materials to URP Lit, then rebuilds each Guard_* visual in place (GuardAI, agent and collider stay).
using System.Linq; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.Rendering;
public static class ReplaceGuards {
  static Shader Lit => Shader.Find("Universal Render Pipeline/Lit");
  static Texture2D T(string p) { var t = AssetDatabase.LoadAssetAtPath<Texture2D>(p); if (!t) Debug.LogWarning("missing " + p); return t; }
  static void Normal(string p) { var ti = AssetImporter.GetAtPath(p) as TextureImporter; if (ti && ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; ti.SaveAndReimport(); } }
  static void ToLit(Material m, Texture2D albedo, Texture2D normal, Texture2D metal, Texture2D ao, float smooth, bool twoSided, bool cutout = false) {
    m.shader = Lit; m.SetTexture("_BaseMap", albedo); m.SetColor("_BaseColor", Color.white);
    if (normal) { m.SetTexture("_BumpMap", normal); m.EnableKeyword("_NORMALMAP"); m.SetFloat("_BumpScale", 1f); }
    if (metal) { m.SetTexture("_MetallicGlossMap", metal); m.EnableKeyword("_METALLICSPECGLOSSMAP"); m.SetFloat("_Smoothness", 0.6f); }
    else { m.SetFloat("_Metallic", 0f); m.SetFloat("_Smoothness", smooth); }
    if (ao) { m.SetTexture("_OcclusionMap", ao); m.EnableKeyword("_OCCLUSIONMAP"); }
    m.SetFloat("_Cull", twoSided ? 0f : 2f);
    if (cutout) { m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", 0.4f); m.EnableKeyword("_ALPHATEST_ON"); m.renderQueue = (int)RenderQueue.AlphaTest; }
    EditorUtility.SetDirty(m); }

  public static string Materials() {
    const string bt = "Assets/BodyGuards/Textures/Boduguard_02_";
    Normal(bt + "N.tga");
    var bm = AssetDatabase.LoadAssetAtPath<Material>("Assets/BodyGuards/Meshes/Materials/Boduguard_02_D.mat");
    ToLit(bm, T(bt + "D.tga"), T(bt + "N.tga"), null, T(bt + "Ao.tga"), 0.25f, false);
    // the FBX's own material slot is blinn1: remap it to the textured material
    var mi = (ModelImporter)AssetImporter.GetAtPath("Assets/BodyGuards/Meshes/SkelMesh_Bodyguard_02.fbx");
    mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
    mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "blinn1"), bm); mi.SaveAndReimport();
    const string pt = "Assets/Police_officer/Texture/"; const string pm = "Assets/Police_officer/Materials/";
    foreach (var n in new[] { "M_policeofficer_pistolet_Normal.png", "T_policeofficer_Eye_Normal.tga", "T_policeofficer_hair_Normal.tga", "T_policeofficer_head_Normal.tga", "T_policeofficerl_cap_Normal.tga", "T_policeofficerl_leg_Normal.tga", "T_policeofficerl_torso_Normal.tga" }) Normal(pt + n);
    ToLit(AssetDatabase.LoadAssetAtPath<Material>(pm + "M_policeofficer_cap.mat"), T(pt + "T_policeofficer_cap_AlbedoTransparency.tga"), T(pt + "T_policeofficerl_cap_Normal.tga"), T(pt + "T_policeofficer_cap_MetallicSmoothness.tga"), null, 0.4f, true);
    ToLit(AssetDatabase.LoadAssetAtPath<Material>(pm + "M_policeofficer_hair.mat"), T(pt + "T_policeofficer_hair_AlbedoTransparency.tga"), T(pt + "T_policeofficer_hair_Normal.tga"), T(pt + "T_policeofficerl_hair_MetallicSmoothness.tga"), null, 0.4f, true, true);
    ToLit(AssetDatabase.LoadAssetAtPath<Material>(pm + "M_policeofficer_head.mat"), T(pt + "T_policeofficer_head_AlbedoTransparency.tga"), T(pt + "T_policeofficer_head_Normal.tga"), T(pt + "T_policeofficer_head_MetallicSmoothness.tga"), null, 0.4f, true);
    ToLit(AssetDatabase.LoadAssetAtPath<Material>(pm + "M_policeofficer_leg.mat"), T(pt + "T_policeofficer_leg_AlbedoTransparency.tga"), T(pt + "T_policeofficerl_leg_Normal.tga"), T(pt + "T_policeofficer_leg_MetallicSmoothness.tga"), null, 0.4f, false);
    ToLit(AssetDatabase.LoadAssetAtPath<Material>(pm + "M_policeofficer_torso.mat"), T(pt + "T_policeofficer_torso_AlbedoTransparency.tga"), T(pt + "T_policeofficerl_torso_Normal.tga"), T(pt + "T_policeofficerl_torso_MetallicSmoothness.tga"), null, 0.4f, true);
    ToLit(AssetDatabase.LoadAssetAtPath<Material>(pm + "M_policeofficerl_Eye.mat"), T(pt + "T_policeofficer_Eye_AlbedoTransparency.tga"), T(pt + "T_policeofficer_Eye_Normal.tga"), null, null, 0.8f, false);
    ToLit(AssetDatabase.LoadAssetAtPath<Material>(pm + "M_policeofficerl_pistolet.mat"), T(pt + "M_policeofficerl_pistolet_AlbedoTransparency.png"), T(pt + "M_policeofficer_pistolet_Normal.png"), T(pt + "M_policeofficer_pistolet_MetallicSmoothness.png"), null, 0.5f, false);
    AssetDatabase.SaveAssets(); return "materials ok"; }

  public static string Swap() {
    var ctrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/_Project/Animation/AC_Guard.controller");
    var body = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/BodyGuards/Meshes/SkelMesh_Bodyguard_02.fbx");
    var cop = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Police_officer/Base_mesh/police_officer.fbx");
    string s = "";
    foreach (var ai in Object.FindObjectsByType<RobNight.GuardAI>(FindObjectsSortMode.None)) {
      var g = ai.gameObject;
      if (PrefabUtility.IsPartOfPrefabInstance(g)) PrefabUtility.UnpackPrefabInstance(PrefabUtility.GetOutermostPrefabInstanceRoot(g), PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
      foreach (Transform c in g.transform.Cast<Transform>().ToArray()) Object.DestroyImmediate(c.gameObject);
      var rootAn = g.GetComponent<Animator>(); if (rootAn) Object.DestroyImmediate(rootAn);
      var src = ai.GuardName == "Harris" ? cop : body;
      var m = (GameObject)PrefabUtility.InstantiatePrefab(src, g.transform); m.name = "Model";
      m.transform.localPosition = Vector3.zero; m.transform.localRotation = Quaternion.identity; m.transform.localScale = Vector3.one;
      var b = new Bounds(m.transform.position, Vector3.zero); foreach (var r in m.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
      float k = 1.85f / Mathf.Max(0.01f, b.size.y); m.transform.localScale = Vector3.one * k;
      var an = m.GetComponent<Animator>() ?? m.AddComponent<Animator>(); an.runtimeAnimatorController = ctrl; an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
      foreach (var r in m.GetComponentsInChildren<SkinnedMeshRenderer>()) { r.updateWhenOffscreen = false; r.shadowCastingMode = ShadowCastingMode.On; }
      s += ai.GuardName + ":" + src.name + " h=" + b.size.y.ToString("F2") + " k=" + k.ToString("F2") + " avatar=" + (an.avatar ? an.avatar.name : "-") + "; "; }
    EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene()); EditorSceneManager.SaveOpenScenes();
    return s; } }
