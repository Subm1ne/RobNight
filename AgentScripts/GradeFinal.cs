// Written with Claude: brighter night grade (exposure +0.45, warmer bloom) and stronger ambient, saved to the assets.
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal;
public static class GradeFinal { public static string Run() {
  var p = GameObject.Find("PostVolume").GetComponent<Volume>().sharedProfile;
  p.TryGet<ColorAdjustments>(out var ca); ca.postExposure.Override(1.5f);
  p.TryGet<Bloom>(out var bl); bl.threshold.Override(0.85f); bl.intensity.Override(0.7f);
  EditorUtility.SetDirty(p);
  RenderSettings.ambientSkyColor *= 1.4f; RenderSettings.ambientEquatorColor *= 1.4f; RenderSettings.ambientGroundColor *= 1.4f;
  EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene()); EditorSceneManager.SaveOpenScenes(); AssetDatabase.SaveAssets();
  return "exposure " + ca.postExposure.value + " sky " + RenderSettings.ambientSkyColor; } }
