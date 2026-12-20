// Written with Claude: live-tweaks the night grade on the post volume (play mode) so before/after shots can be compared.
using System.Linq; using UnityEngine; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal;
public static class GradeTry { public static string Run(float exposure, float contrast, float sat, float bloomThr, float bloomInt, float ambient) {
  var vol = GameObject.Find("PostVolume").GetComponent<Volume>(); var p = vol.sharedProfile;
  p.TryGet<ColorAdjustments>(out var ca); ca.postExposure.Override(exposure); ca.contrast.Override(contrast); ca.saturation.Override(sat);
  p.TryGet<Bloom>(out var bl); bl.threshold.Override(bloomThr); bl.intensity.Override(bloomInt);
  RenderSettings.ambientIntensity = ambient;
  return "ok"; } }
