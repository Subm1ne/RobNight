// Written with Claude: copies the pistol's code defaults for the hands and aim pose onto the scene's Pistol.
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using RobNight;
public static class PistolDefaults { public static string Run() {
  var p = Object.FindAnyObjectByType<Pistol>(FindObjectsInactive.Include); var tmp = new GameObject("tmp").AddComponent<Pistol>();
  p.AdsPos = tmp.AdsPos; p.HipPos = tmp.HipPos; p.HipEuler = tmp.HipEuler; p.HandsRoot = tmp.HandsRoot; p.HandsScale = tmp.HandsScale;
  p.GripRPos = tmp.GripRPos; p.GripREuler = tmp.GripREuler; p.GripLPos = tmp.GripLPos; p.GripLEuler = tmp.GripLEuler;
  Object.DestroyImmediate(tmp.gameObject);
  EditorUtility.SetDirty(p); EditorSceneManager.MarkSceneDirty(p.gameObject.scene); EditorSceneManager.SaveOpenScenes(); return "ok " + p.GripREuler; } }
