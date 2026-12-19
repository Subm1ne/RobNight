// Written with Claude: adds the XRayMark pass before XRayGuards and makes XRayGuards skip stencil-marked pixels.
using System.Linq; using UnityEditor; using UnityEngine; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal;
public static class XRayStencil {
  public static string Run() {
    AssetDatabase.Refresh();
    var rd = AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Settings/PC_Renderer.asset");
    const string mp = "Assets/_Project/Art/Materials/M_XRayMark.mat";
    var mat = AssetDatabase.LoadAssetAtPath<Material>(mp);
    if (!mat) { mat = new Material(Shader.Find("Hidden/RobNight/XRayMark")); AssetDatabase.CreateAsset(mat, mp); }
    var guards = rd.rendererFeatures.OfType<RenderObjects>().First(f => f.name == "XRayGuards");
    var mark = rd.rendererFeatures.OfType<RenderObjects>().FirstOrDefault(f => f.name == "XRayMark");
    var so = new SerializedObject(rd); var list = so.FindProperty("m_RendererFeatures"); var map = so.FindProperty("m_RendererFeatureMap");
    if (!mark) {
      mark = ScriptableObject.CreateInstance<RenderObjects>(); mark.name = "XRayMark"; AssetDatabase.AddObjectToAsset(mark, rd);
      AssetDatabase.TryGetGUIDAndLocalFileIdentifier(mark, out string _, out long lid);
      int at = rd.rendererFeatures.IndexOf(guards);
      list.InsertArrayElementAtIndex(at); list.GetArrayElementAtIndex(at).objectReferenceValue = mark;
      map.InsertArrayElementAtIndex(at); map.GetArrayElementAtIndex(at).longValue = lid;
      so.ApplyModifiedProperties(); }
    var m = mark.settings; m.Event = RenderPassEvent.AfterRenderingOpaques;
    m.filterSettings.RenderQueueType = RenderQueueType.Opaque; m.filterSettings.LayerMask = 1 << 8; m.overrideMaterial = mat; m.overrideMaterialPassIndex = 0;
    var g = guards.settings; g.stencilSettings.overrideStencilState = true; g.stencilSettings.stencilReference = 1;
    g.stencilSettings.stencilCompareFunction = CompareFunction.NotEqual; g.stencilSettings.passOperation = StencilOp.Keep;
    g.stencilSettings.failOperation = StencilOp.Keep; g.stencilSettings.zFailOperation = StencilOp.Keep;
    mark.Create(); guards.Create(); EditorUtility.SetDirty(mark); EditorUtility.SetDirty(guards); EditorUtility.SetDirty(rd); AssetDatabase.SaveAssets();
    return string.Join(",", rd.rendererFeatures.Select(f => f.name)); } }
