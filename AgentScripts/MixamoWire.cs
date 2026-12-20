// Written with Claude: puts the Mixamo X Bot arms on the pistol (grip point and body facing as arguments, pistol-model space).
using UnityEditor; using UnityEditor.Animations; using UnityEditor.SceneManagement; using UnityEngine; using RobNight;
public static class MixamoWire {
  public static string Run(float px, float py, float pz, float ex, float ey, float ez) {
    var p = Object.FindAnyObjectByType<Pistol>(FindObjectsInactive.Include);
    p.BodyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Characters/Mixamo/XBot.fbx");
    p.BodyController = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/_Project/Animation/AC_ViewArms_Mixamo.controller");
    p.HandsPrefab = null; p.BodyTint = new Color(0.09f, 0.09f, 0.1f); p.ArmsScale = 0.85f;
    p.GripRPos = new Vector3(px, py, pz); p.GripREuler = new Vector3(ex, ey, ez);
    EditorUtility.SetDirty(p); EditorSceneManager.MarkSceneDirty(p.gameObject.scene); EditorSceneManager.SaveOpenScenes();
    return "ok " + (p.BodyPrefab ? p.BodyPrefab.name : "no body"); } }
