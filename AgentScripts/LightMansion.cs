// Written with Claude: night lighting for SC_Mansion: moon, ambient, fog, warm interior lights from room anchors,
// exterior lamps and a post-processing volume. Re-runnable: rebuilds the "Lighting" root each time.
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal;

public static class LightMansion
{
    static Transform root;
    public static string Build()
    {
        var old = GameObject.Find("Lighting"); if (old) Object.DestroyImmediate(old);
        root = new GameObject("Lighting").transform;
        foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) if (!l.transform.IsChildOf(root)) Object.DestroyImmediate(l.gameObject);

        var moon = Make("Moon", LightType.Directional, new Color(0.55f, 0.66f, 1f), 0.45f, 0);
        moon.transform.rotation = Quaternion.Euler(38, 145, 0); moon.shadows = LightShadows.Soft; moon.shadowStrength = 0.85f;

        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.09f, 0.11f, 0.18f);
        RenderSettings.ambientEquatorColor = new Color(0.06f, 0.065f, 0.09f);
        RenderSettings.ambientGroundColor = new Color(0.03f, 0.03f, 0.035f);
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogDensity = 0.012f;
        RenderSettings.fogColor = new Color(0.07f, 0.09f, 0.14f);
        RenderSettings.skybox = null;
        var cam = Camera.main; if (cam) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.03f, 0.04f, 0.075f); }

        var warm = new Color(1f, 0.72f, 0.45f);
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            if (!t.name.StartsWith("Anchor_Room_")) continue;
            var room = t.name.Substring(12);
            if (room == "Hall") continue;
            var l = Make("Lamp_" + room, LightType.Point, warm, room == "Corridor" ? 3.5f : 5f, 9f);
            l.transform.position = t.position + Vector3.up * 2.6f; l.shadows = LightShadows.Soft;
        }
        var hall = GameObject.Find("Anchor_Room_Hall").transform.position;
        var ch = Make("Chandelier", LightType.Point, warm, 18f, 20f); ch.transform.position = GameObject.Find("Anchor_ChandelierLight").transform.position; ch.shadows = LightShadows.Soft;
        var gal = Make("GalleryLamp", LightType.Point, warm, 5f, 9f); gal.transform.position = GameObject.Find("Anchor_Room_Gallery").transform.position + Vector3.up * 2.6f;
        // exterior: porch lanterns, door light; Unity front is the side the FBX front faces
        var mansion = GameObject.Find("PF_Mansion").transform;
        var front = FrontDir(mansion);
        var doorPos = GameObject.Find("Anchor_FrontDoor").transform.position + Vector3.up * 3.0f;
        var d = Make("DoorLantern", LightType.Point, warm, 6f, 10f); d.transform.position = doorPos; d.shadows = LightShadows.Soft;
        foreach (var sx in new[] { -5f, 5f })
        {
            var p = Make("PorchLight", LightType.Point, warm, 3f, 7f);
            p.transform.position = doorPos + Vector3.right * sx;
        }
        Volume();
        EditorSceneManager.MarkSceneDirty(root.gameObject.scene); EditorSceneManager.SaveOpenScenes();
        return "lights=" + root.GetComponentsInChildren<Light>().Length + " front=" + front;
    }

    public static Vector3 FrontDir(Transform mansion)
    {
        var door = mansion.Find("Doors") ?? FindDeep(mansion, "Doors");
        var b = door.GetComponent<Renderer>().bounds.center - mansion.position; b.y = 0;
        return Mathf.Abs(b.z) > Mathf.Abs(b.x) ? new Vector3(0, 0, Mathf.Sign(b.z)) : new Vector3(Mathf.Sign(b.x), 0, 0);
    }

    static Transform FindDeep(Transform t, string n) { foreach (var c in t.GetComponentsInChildren<Transform>()) if (c.name == n) return c; return null; }

    static Light Make(string name, LightType type, Color c, float intensity, float range)
    {
        var go = new GameObject(name); go.transform.SetParent(root);
        var l = go.AddComponent<Light>(); l.type = type; l.color = c; l.intensity = intensity; if (range > 0) l.range = range;
        return l;
    }

    static void Volume()
    {
        const string path = "Assets/_Project/Settings/VP_Night.asset";
        var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
        if (!profile) { profile = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(profile, path); }
        T Get<T>() where T : VolumeComponent { if (!profile.TryGet<T>(out var c)) c = profile.Add<T>(true); c.active = true; return c; }
        var tm = Get<Tonemapping>(); tm.mode.Override(TonemappingMode.ACES);
        var bloom = Get<Bloom>(); bloom.intensity.Override(0.6f); bloom.threshold.Override(1.0f); bloom.scatter.Override(0.65f);
        var ca = Get<ColorAdjustments>(); ca.postExposure.Override(0.6f); ca.contrast.Override(12f); ca.saturation.Override(-5f);
        var wb = Get<WhiteBalance>(); wb.temperature.Override(-6f);
        var sm = Get<ShadowsMidtonesHighlights>(); sm.shadows.Override(new Vector4(0.9f, 0.95f, 1.1f, 0f)); sm.highlights.Override(new Vector4(1.05f, 1.0f, 0.92f, 0f));
        var vig = Get<Vignette>(); vig.intensity.Override(0.28f); vig.smoothness.Override(0.45f);
        EditorUtility.SetDirty(profile); AssetDatabase.SaveAssets();
        var go = new GameObject("PostVolume"); go.transform.SetParent(root);
        var v = go.AddComponent<Volume>(); v.isGlobal = true; v.sharedProfile = profile; v.priority = 10;
        var cam = Camera.main; if (cam) cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
    }
}
