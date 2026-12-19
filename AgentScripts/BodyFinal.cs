// Written with Claude: stores the tuned first-person grip on the scene's Pistol.
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using RobNight;
public static class BodyFinal { public static string Run(float hx, float hy, float hz, float ax, float ay, float az) {
  var p = Object.FindAnyObjectByType<Pistol>(FindObjectsInactive.Include);
  p.GripRPos = new Vector3(0f, -0.08f, -0.08f); p.GripREuler = new Vector3(-90f, 0f, 0f);
  p.GripLPos = new Vector3(-0.04f, -0.09f, -0.05f); p.GripLEuler = new Vector3(-17f, 11f, 90f);
  p.HipPos = new Vector3(hx, hy, hz); p.AdsPos = new Vector3(ax, ay, az); p.BodyTint = new Color(0.16f, 0.16f, 0.17f);
  EditorUtility.SetDirty(p); EditorSceneManager.MarkSceneDirty(p.gameObject.scene); EditorSceneManager.SaveOpenScenes(); return "ok"; } }
