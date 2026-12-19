// Written with Claude: the back door was watched by three cameras; keep one outside (and the service one inside),
// and give every camera a little longer before it raises the alarm.
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using RobNight;
public static class CamTune {
  public static string Run() {
    string s = "";
    foreach (var c in Object.FindObjectsByType<SecurityCamera>(FindObjectsInactive.Include)) {
      Undo.RecordObject(c, "cam"); c.DetectSeconds = 2.4f; EditorUtility.SetDirty(c);
      if (c.name == "Cam_Back_W") { c.gameObject.SetActive(false); s += "disabled " + c.name + "; "; }
      if (c.name == "Cam_Back_E") { c.SweepAngle = 45f; c.SweepSpeed = 0.45f; } }
    EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene()); EditorSceneManager.SaveOpenScenes(); return s + "ok"; } }
