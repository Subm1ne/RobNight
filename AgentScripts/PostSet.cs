// Written with Claude: night grade per the brief: ACES tonemapping, gentle bloom (0.4) and SSAO on the PC renderer.
using UnityEditor; using UnityEngine; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal;
public static class PostSet { public static string Run() {
  var vol = GameObject.Find("PostVolume").GetComponent<Volume>(); var p = vol.sharedProfile; string s = "";
  p.TryGet(out Tonemapping tm); s += "tonemap " + tm.mode.value + " -> ACES; "; tm.active = true; tm.mode.Override(TonemappingMode.ACES);
  p.TryGet(out Bloom bl); s += $"bloom {bl.intensity.value} -> 0.4; "; bl.active = true; bl.intensity.Override(0.4f);
  EditorUtility.SetDirty(p);
  var rp = (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline; var d = rp.rendererDataList[0];
  foreach (var f in d.rendererFeatures) if (f is ScreenSpaceAmbientOcclusion ao) {
    ao.SetActive(true); var so = new SerializedObject(ao); var set = so.FindProperty("m_Settings");
    s += $"ssao on intensity={set.FindPropertyRelative("Intensity").floatValue} radius={set.FindPropertyRelative("Radius").floatValue}; ";
    EditorUtility.SetDirty(ao); }
  EditorUtility.SetDirty(d); AssetDatabase.SaveAssets(); return s; } }
