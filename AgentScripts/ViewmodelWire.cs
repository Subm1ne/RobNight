// Written with Claude: adds the "Viewmodel" layer (9), removes the old capsule-and-sphere arms (FP_Arms) and clears
// the pistol's other hand rigs so only the gun shows until the new rigged arms are wired in.
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using RobNight;
public static class ViewmodelWire {
  public static string Run() {
    var tm = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
    tm.FindProperty("layers").GetArrayElementAtIndex(9).stringValue = "Viewmodel"; tm.ApplyModifiedProperties();
    var p = Object.FindAnyObjectByType<Pistol>(FindObjectsInactive.Include);
    p.BodyPrefab = null; p.HandsPrefab = null; p.HipPos = new Vector3(0.18f, -0.16f, 0.45f); p.AdsPos = new Vector3(0f, -0.075f, 0.42f);
    EditorUtility.SetDirty(p);
    string log = "";
    foreach (var a in new[] { "Assets/_Project/Art/Models/FP_Arms.obj", "Assets/_Project/Art/Models/FP_Arms.mtl" })
      log += a + " deleted=" + AssetDatabase.DeleteAsset(a) + "\n";
    EditorSceneManager.MarkSceneDirty(p.gameObject.scene); EditorSceneManager.SaveOpenScenes();
    return log + "layer9=" + LayerMask.LayerToName(9); }
}
