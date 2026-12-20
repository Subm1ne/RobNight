// Written with Claude: stores the tuned first-person grip on the scene's Pistol.
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using RobNight;
public static class BodyFinal { public static string Run() {
  var p = Object.FindAnyObjectByType<Pistol>(FindObjectsInactive.Include);
  p.GripREuler = new Vector3(-70f, -90f, 0f); p.GripLEuler = new Vector3(-70f, 90f, 0f);
  p.HipPos = new Vector3(0.065f, -0.095f, 0.25f); p.HipEuler = Vector3.zero;
  EditorUtility.SetDirty(p); EditorSceneManager.MarkSceneDirty(p.gameObject.scene); EditorSceneManager.SaveOpenScenes(); return p.GripRPos + " " + p.GripLPos + " ads=" + p.AdsPos; } }
