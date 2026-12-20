// Written with Claude: darker night. Scales every house, garden and street light (not cameras, guards, the player or
// loot) and the ambient light by a factor. Run once per change; it multiplies what is there.
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using RobNight;
public static class DimLights {
  public static string Run(float k, float ambientK) {
    int n = 0;
    foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Include)) {
      if (l.GetComponentInParent<SecurityCamera>() || l.GetComponentInParent<GuardAI>() || l.GetComponentInParent<PlayerController>() || l.GetComponentInParent<Valuable>()) continue;
      if (l.name.StartsWith("Light_Flood") && Vector3.Distance(l.transform.position, Nearest(l.transform.position)) < 2f) continue;   // adopted by a camera at runtime
      Undo.RecordObject(l, "dim"); l.intensity *= k; n++; }
    RenderSettings.ambientSkyColor *= ambientK; RenderSettings.ambientEquatorColor *= ambientK; RenderSettings.ambientGroundColor *= ambientK;
    EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene()); EditorSceneManager.SaveOpenScenes();
    return n + " lights x" + k + ", ambient x" + ambientK; }
  static Vector3 Nearest(Vector3 p) { var best = Vector3.one * 1e6f; foreach (var c in Object.FindObjectsByType<SecurityCamera>()) if ((c.transform.position - p).sqrMagnitude < (best - p).sqrMagnitude) best = c.transform.position; return best; }
}
