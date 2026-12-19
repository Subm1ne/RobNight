// Written with Claude: converts Easy FPS materials to URP and renders the arms in a few poses for a look.
using UnityEditor; using UnityEngine; using System.Linq;
public static class EasyFpsLook {
  static void Lit(string p, string albedo, string normal, string ao, string emis, float smooth) {
    var m = AssetDatabase.LoadAssetAtPath<Material>(p); if (!m) return;
    T(albedo, out var a); T(normal, out var n); T(ao, out var o); T(emis, out var e);
    m.shader = Shader.Find("Universal Render Pipeline/Lit");
    if (a) m.SetTexture("_BaseMap", a); m.SetColor("_BaseColor", Color.white);
    if (n) { m.SetTexture("_BumpMap", n); m.EnableKeyword("_NORMALMAP"); }
    if (o) { m.SetTexture("_OcclusionMap", o); m.EnableKeyword("_OCCLUSIONMAP"); }
    if (e) { m.SetTexture("_EmissionMap", e); m.SetColor("_EmissionColor", Color.white * 0.6f); m.EnableKeyword("_EMISSION"); }
    m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", 0f); EditorUtility.SetDirty(m); }
  static void T(string p, out Texture2D t) { t = p == null ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(p);
    if (t && p.Contains("Normal")) { var ti = (TextureImporter)AssetImporter.GetAtPath(p); if (ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; ti.SaveAndReimport(); } t = AssetDatabase.LoadAssetAtPath<Texture2D>(p); } }
  public static string Run(string clip, float time, string shot, bool side) {
    const string B = "Assets/Easy FPS/Model_Animations_Textures/main character/";
    Lit(B + "Materials/Hands_Material.mat", B + "Textures/Hands_Albedo.png", B + "Textures/Hands_Normal.png", B + "Textures/Hands_AO.png", null, 0.3f);
    Lit(B + "Materials/Gun_Material.mat", B + "Textures/Weapon_Albedo.png", B + "Textures/Weapon_Normal.png", B + "Textures/Weapon_AO.png", B + "Textures/Weapon_Emission.png", 0.45f);
    AssetDatabase.SaveAssets();
    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(B + "FPS_Character_prefab.prefab");
    var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab); go.transform.position = new Vector3(0, 50, 0);
    var c = AssetDatabase.LoadAllAssetsAtPath(B + "FPS_Character.fbx").OfType<AnimationClip>().First(x => x.name == clip);
    var anim = go.GetComponentInChildren<Animator>(); var root = anim ? anim.gameObject : go;
    c.SampleAnimation(root, time);
    string info = "children: " + string.Join(",", go.GetComponentsInChildren<Transform>().Take(6).Select(t => t.name + t.localPosition.ToString("F2"))) + " cams=" + go.GetComponentsInChildren<Camera>(true).Length;
    var cgo = new GameObject("c"); var cam = cgo.AddComponent<Camera>(); cam.nearClipPlane = 0.01f; cam.fieldOfView = 60f;
    var camInPrefab = go.GetComponentInChildren<Camera>(true);
    var head = go.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name.ToLower().Contains("head") && !t.name.ToLower().Contains("end"));
    info += " head=" + (head ? head.name + head.position.ToString("F2") : "none");
    var bones = go.GetComponentsInChildren<Transform>().Where(t => t.name.Contains("Hand") || t.name.Contains("Arm") || t.name.Contains("Neck") || t.name.Contains("Head") || t.name.Contains("Spine")).Select(t => t.name + t.position.ToString("F2"));
    info += "\n" + string.Join("\n", bones.Take(16));
    Vector3 eye = head ? head.position + new Vector3(0, 0.08f, 0.05f) : go.transform.position + Vector3.up * 1.6f;
    if (side) { cgo.transform.position = eye + new Vector3(1.2f, 0.1f, 0.3f); cgo.transform.LookAt(eye + new Vector3(0, -0.2f, 0.3f)); }
    else { cgo.transform.position = eye; cgo.transform.rotation = Quaternion.LookRotation(go.transform.forward); }
    cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.3f, 0.32f, 0.36f);
    var lgo = new GameObject("l"); var li = lgo.AddComponent<Light>(); li.type = LightType.Directional; lgo.transform.rotation = Quaternion.Euler(40, 30, 0); li.intensity = 1.5f;
    var rt = new RenderTexture(900, 500, 24); cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
    var tex = new Texture2D(900, 500, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 900, 500), 0, 0); tex.Apply();
    System.IO.File.WriteAllBytes(".superpowers/shots/" + shot + ".png", tex.EncodeToPNG());
    RenderTexture.active = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(cgo); Object.DestroyImmediate(lgo); Object.DestroyImmediate(go);
    return info; } }
