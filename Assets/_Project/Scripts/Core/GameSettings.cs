// AI-assisted: written with Claude (Anthropic) for Castamere Games, Dec 2026. Reviewed and play-tested in Unity.
// Player-facing settings kept in PlayerPrefs and applied at runtime: difficulty, graphics quality (SSAO, shadows,
// render scale), anti-aliasing, screen mode and resolution, brightness, field of view, mouse and volume.
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace RobNight
{
    public enum Difficulty { Easy, Normal, Hard }

    public static class GameSettings
    {
        public static readonly string[] QualityNames = { "Low", "Medium", "High" };
        // no TAA: URP turns it off on a camera with a stack, and the gun is drawn by a stacked viewmodel camera
        public static readonly string[] AANames = { "Off", "FXAA", "SMAA" };

        static int GetI(string k, int d) => PlayerPrefs.GetInt(k, d);
        static float GetF(string k, float d) => PlayerPrefs.GetFloat(k, d);
        static void SetI(string k, int v) { PlayerPrefs.SetInt(k, v); PlayerPrefs.Save(); }
        static void SetF(string k, float v) { PlayerPrefs.SetFloat(k, v); PlayerPrefs.Save(); }

        public static Difficulty Difficulty { get => (Difficulty)GetI("rn.difficulty", 1); set => SetI("rn.difficulty", (int)value); }
        public static float MouseScale { get => GetF("rn.mouse", 1f); set => SetF("rn.mouse", value); }
        public static int Quality { get => GetI("rn.quality", 2); set { SetI("rn.quality", value); Apply(); } }
        public static int AntiAliasing { get => Mathf.Min(GetI("rn.aa", 2), 2); set { SetI("rn.aa", value); Apply(); } }
        public static bool Fullscreen { get => GetI("rn.full", 1) == 1; set { SetI("rn.full", value ? 1 : 0); ApplyScreen(); } }
        public static int ResolutionIndex { get => GetI("rn.res", -1); set { SetI("rn.res", value); ApplyScreen(); } }
        public static float Fov { get => GetF("rn.fov", 72f); set { SetF("rn.fov", value); Apply(); } }
        public static float Volume { get => GetF("rn.volume", 0.9f); set { SetF("rn.volume", value); AudioListener.volume = value; } }
        public static float Brightness { get => GetF("rn.bright", 0f); set { SetF("rn.bright", value); Apply(); } }

        /// <summary>Multiplies guard view distance.</summary>
        public static float SightScale => Difficulty switch { Difficulty.Easy => 0.8f, Difficulty.Hard => 1.15f, _ => 1f };
        /// <summary>Multiplies how fast suspicion and camera detection build up.</summary>
        public static float AwarenessScale => Difficulty switch { Difficulty.Easy => 0.6f, Difficulty.Hard => 1.35f, _ => 1f };

        public static List<Resolution> Resolutions =>
            Screen.resolutions.GroupBy(r => (r.width, r.height)).Select(g => g.Last()).Where(r => r.width >= 1024).ToList();

        static float baseExposure = float.NaN;

        /// <summary>Push every setting into the running game (call on start and after a change).</summary>
        public static void Apply()
        {
            AudioListener.volume = Volume;
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
            {
                urp.renderScale = Quality == 0 ? 0.8f : 1f;
                urp.shadowDistance = Quality == 0 ? 30f : Quality == 1 ? 40f : 50f;
                // SSAO is a renderer feature: on for Medium and High
                var list = typeof(UniversalRenderPipelineAsset).GetField("m_RendererDataList", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.GetValue(urp) as ScriptableRendererData[];
                if (list != null)
                    foreach (var rd in list)
                        if (rd) foreach (var f in rd.rendererFeatures) if (f && f.GetType().Name == "ScreenSpaceAmbientOcclusion") f.SetActive(Quality >= 1);
            }
            foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var d = cam.GetUniversalAdditionalCameraData(); if (!d) continue;
                d.antialiasing = AntiAliasing switch { 1 => AntialiasingMode.FastApproximateAntialiasing, 2 => AntialiasingMode.SubpixelMorphologicalAntiAliasing, _ => AntialiasingMode.None };
                d.antialiasingQuality = AntialiasingQuality.High;
            }
            // brightness: shift post exposure of the night grade (on an instance, never the asset)
            foreach (var v in Object.FindObjectsByType<Volume>(FindObjectsSortMode.None))
            {
                if (v.name != "PostVolume" || !v.sharedProfile) continue;
                if (!v.profile.TryGet<ColorAdjustments>(out var ca)) continue;
                if (float.IsNaN(baseExposure)) baseExposure = ca.postExposure.value;
                ca.postExposure.Override(baseExposure + Brightness);
            }
        }

        public static void ApplyScreen()
        {
            var list = Resolutions;
            var mode = Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
            if (ResolutionIndex >= 0 && ResolutionIndex < list.Count) Screen.SetResolution(list[ResolutionIndex].width, list[ResolutionIndex].height, mode);
            else Screen.fullScreenMode = mode;
        }
    }
}
