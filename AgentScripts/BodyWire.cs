// Written with Claude: builds the first-person arms controller (idle + IK pass) and switches the pistol to the body.
using UnityEditor; using UnityEditor.Animations; using UnityEditor.SceneManagement; using UnityEngine; using RobNight;
public static class BodyWire {
  public static string Run(float viewScale, float hx, float hy, float hz, float ax, float ay, float az) {
    const string path = "Assets/_Project/Animation/AC_ViewArms.controller";
    var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
    if (!ac) {
      ac = AnimatorController.CreateAnimatorControllerAtPath(path);
      var layers = ac.layers; layers[0].iKPass = true; ac.layers = layers;
      var st = ac.layers[0].stateMachine.AddState("Idle");
      st.motion = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/ithappy/Apocalypse_Free/Animations/Adult_Animations/AC_Adult_Idle_Relaxed.anim");
    }
    var p = Object.FindAnyObjectByType<Pistol>(FindObjectsInactive.Include);
    p.BodyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/BodyGuards/Meshes/SkelMesh_Bodyguard_02.fbx");
    p.BodyController = ac; p.HandsPrefab = null; p.ViewScale = viewScale;
    p.HipPos = new Vector3(hx, hy, hz); p.AdsPos = new Vector3(ax, ay, az);
    EditorUtility.SetDirty(p); EditorSceneManager.MarkSceneDirty(p.gameObject.scene); EditorSceneManager.SaveOpenScenes();
    return "ok ik=" + ac.layers[0].iKPass; } }
