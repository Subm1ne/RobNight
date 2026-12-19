// Written with Claude: gives the player's pistol the SG226 mesh and tunes how it sits in view.
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using RobNight;
public static class PistolWire {
  public static string Run(float ox, float oy, float oz, float ex, float ey, float ez, float scale, float sy) {
    var p = Object.FindAnyObjectByType<Pistol>(FindObjectsInactive.Include);
    p.ModelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Poly Bebop/Prefabs/SG226_mesh.prefab");
    p.ModelOffset = new Vector3(ox, oy, oz); p.ModelEuler = new Vector3(ex, ey, ez); p.ModelScale = scale;
    p.SuppressorPos = new Vector3(0f, sy, 0.2f); p.MuzzlePos = new Vector3(0f, sy, 0.3f);
    EditorUtility.SetDirty(p); EditorSceneManager.MarkSceneDirty(p.gameObject.scene); EditorSceneManager.SaveOpenScenes(); return "ok"; } }
