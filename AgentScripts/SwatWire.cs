// Written with Claude: swaps the first-person arms from the X Bot to the textured Mixamo SWAT (same clip, same grip).
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using RobNight;
public static class SwatWire {
  public static string Run(float scale) {
    var p = Object.FindAnyObjectByType<Pistol>(FindObjectsInactive.Include);
    p.BodyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Characters/Mixamo/SWAT.fbx");
    p.KeepBodyMaterials = true; p.ArmsScale = scale;
    EditorUtility.SetDirty(p); EditorSceneManager.MarkSceneDirty(p.gameObject.scene); EditorSceneManager.SaveOpenScenes();
    return "ok " + p.BodyPrefab.name; } }
