// Written with Claude: lists volumes, their overrides, renderer features and soft-shadow support.
using UnityEngine; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal;
public static class PostInspect { public static string Run() {
  string s = "";
  foreach (var x in Object.FindObjectsByType<Volume>(FindObjectsInactive.Include)) {
    s += x.name + " global=" + x.isGlobal + " prio=" + x.priority + " profile=" + (x.sharedProfile ? x.sharedProfile.name : "null") + ": ";
    if (x.sharedProfile) foreach (var c in x.sharedProfile.components) s += c.GetType().Name + (c.active ? "" : "(off)") + ",";
    s += "\n"; }
  var rp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset; s += "rp=" + rp.name + " soft=" + rp.supportsSoftShadows + "\n";
  var list = rp.rendererDataList; for (int i = 0; i < list.Length; i++) { var d = list[i]; s += d.name + ": "; foreach (var f in d.rendererFeatures) s += f.name + "/" + f.GetType().Name + (f.isActive ? "" : "(off)") + ","; s += "\n"; }
  foreach (var q in QualitySettings.names) s += q + " "; s += " current=" + QualitySettings.GetQualityLevel();
  return s; } }
