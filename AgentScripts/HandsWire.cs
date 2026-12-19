// Written with Claude: converts the hands material to URP Lit and gives the player's pistol the hands prefab.
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using RobNight;
public static class HandsWire {
  public static string Run() {
    var m = AssetDatabase.LoadAssetAtPath<Material>("Assets/WeaponsPack/modelsInFBX/texturesAndMaterials/handsMaterial.mat");
    var tex = m.GetTexture("_MainTex"); var col = m.HasProperty("_Color") ? m.GetColor("_Color") : Color.white;
    m.shader = Shader.Find("Universal Render Pipeline/Lit");
    m.SetTexture("_BaseMap", tex); m.SetColor("_BaseColor", col); m.SetFloat("_Smoothness", 0.25f); m.SetFloat("_Metallic", 0f);
    EditorUtility.SetDirty(m); AssetDatabase.SaveAssets();
    var p = Object.FindAnyObjectByType<Pistol>(FindObjectsInactive.Include);
    p.HandsPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/WeaponsPack/prefabs/HandsModelPrefab.prefab");
    EditorUtility.SetDirty(p); EditorSceneManager.MarkSceneDirty(p.gameObject.scene); EditorSceneManager.SaveOpenScenes();
    var cam = p.GetComponentInChildren<Camera>(true);
    return "tex=" + (tex ? tex.name : "none") + " col=" + col + " near=" + (cam ? cam.nearClipPlane : -1); } }
