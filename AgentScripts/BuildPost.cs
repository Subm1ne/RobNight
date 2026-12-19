// Written with Claude: rebuilds the night post-processing profile (components stored as sub-assets so they survive),
// turns on anti-aliasing on both cameras and tunes SSAO.
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal;
public static class BuildPost {
  public static string Run() {
    const string path = "Assets/_Project/Settings/VP_Night.asset";
    var old = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
    if (old) AssetDatabase.DeleteAsset(path);
    var p = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(p, path);
    T Add<T>() where T : VolumeComponent { var c = p.Add<T>(true); c.name = typeof(T).Name; c.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy; AssetDatabase.AddObjectToAsset(c, p); return c; }

    var tm = Add<Tonemapping>(); tm.mode.Override(TonemappingMode.ACES);
    var ca = Add<ColorAdjustments>(); ca.postExposure.Override(1.05f); ca.contrast.Override(16f); ca.saturation.Override(10f);
    var wb = Add<WhiteBalance>(); wb.temperature.Override(-6f); wb.tint.Override(2f);
    var st = Add<SplitToning>(); st.shadows.Override(new Color(0.38f, 0.45f, 0.62f)); st.highlights.Override(new Color(0.75f, 0.6f, 0.42f)); st.balance.Override(10f);
    var smh = Add<ShadowsMidtonesHighlights>(); smh.shadows.Override(new Vector4(0.95f, 0.98f, 1.06f, -0.04f)); smh.highlights.Override(new Vector4(1.05f, 1f, 0.92f, 0.04f));
    var bl = Add<Bloom>(); bl.threshold.Override(0.95f); bl.intensity.Override(0.55f); bl.scatter.Override(0.68f); bl.highQualityFiltering.Override(true);
    var vg = Add<Vignette>(); vg.intensity.Override(0.32f); vg.smoothness.Override(0.42f); vg.color.Override(new Color(0.02f, 0.02f, 0.04f));
    var fg = Add<FilmGrain>(); fg.type.Override(FilmGrainLookup.Thin2); fg.intensity.Override(0.18f); fg.response.Override(0.85f);
    var cab = Add<ChromaticAberration>(); cab.intensity.Override(0.06f);
    EditorUtility.SetDirty(p); AssetDatabase.SaveAssets();

    var vol = GameObject.Find("PostVolume").GetComponent<Volume>(); vol.sharedProfile = p; EditorUtility.SetDirty(vol);
    foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include)) {
      var d = cam.GetUniversalAdditionalCameraData(); d.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; d.antialiasingQuality = AntialiasingQuality.High;
      d.renderPostProcessing = true; EditorUtility.SetDirty(d); }

    var rd = AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Settings/PC_Renderer.asset");
    foreach (var f in rd.rendererFeatures) if (f && f.GetType().Name == "ScreenSpaceAmbientOcclusion") {
      var so = new SerializedObject(f); so.FindProperty("m_Settings.Intensity").floatValue = 0.9f; so.FindProperty("m_Settings.Radius").floatValue = 0.45f;
      so.FindProperty("m_Settings.DirectLightingStrength").floatValue = 0.35f; so.FindProperty("m_Settings.Samples").intValue = 0; so.FindProperty("m_Settings.BlurQuality").intValue = 0; so.ApplyModifiedProperties(); }
    var rp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
    var rso = new SerializedObject(rp); rso.FindProperty("m_ColorGradingMode").intValue = 1; rso.FindProperty("m_ColorGradingLutSize").intValue = 64; rso.FindProperty("m_HDRColorBufferPrecision").intValue = 0; rso.ApplyModifiedProperties();
    AssetDatabase.SaveAssets();
    EditorSceneManager.SaveScene(vol.gameObject.scene);
    return "components=" + p.components.Count; } }
