// Written with Claude: lighter shadow settings and the LightCuller on the GameManager.
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal; using RobNight;
public static class PerfSetup { public static string Run() {
  var urp = (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
  urp.shadowCascadeCount = 2; urp.shadowDistance = 40f; urp.additionalLightsShadowmapResolution = 2048; EditorUtility.SetDirty(urp);
  var gm = Object.FindAnyObjectByType<GameManager>(FindObjectsInactive.Include);
  if (!gm.GetComponent<LightCuller>()) gm.gameObject.AddComponent<LightCuller>();
  EditorSceneManager.MarkSceneDirty(gm.gameObject.scene); EditorSceneManager.SaveOpenScenes(); AssetDatabase.SaveAssets();
  return urp.name + " cascades=" + urp.shadowCascadeCount; } }
