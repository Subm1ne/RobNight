// Written with Claude: builds URP Lit materials from Poly Haven textures. UVs from Blender are in metres,
// so tiling = 1 / tile size in metres.
using System.Collections.Generic; using UnityEditor; using UnityEngine;

public static class BuildMaterials
{
    const string Tex = "Assets/_Project/Art/Textures/PolyHaven/";
    const string Out = "Assets/_Project/Art/Materials/";

    public static string All()
    {
        FixImports();
        var made = new List<string>();
        made.Add(Textured("M_Brick", "red_brick_03", 2.0f, Color.white));
        made.Add(Textured("M_TrimWhite", "painted_plaster_wall", 2.0f, new Color(0.93f, 0.92f, 0.89f)));
        made.Add(Textured("M_RoofSlate", "roof_slates_03", 2.0f, new Color(0.55f, 0.55f, 0.6f)));
        made.Add(Textured("M_WoodDark", "dark_wood", 1.5f, new Color(0.55f, 0.42f, 0.36f)));
        made.Add(Textured("M_FloorParquet", "rectangular_parquet", 2.0f, new Color(0.55f, 0.4f, 0.3f)));
        made.Add(Textured("M_FloorHerringbone", "herringbone_parquet", 1.5f, new Color(0.7f, 0.55f, 0.45f)));
        made.Add(Textured("M_Wallpaper", "quatrefoil_jacquard_fabric", 0.6f, new Color(0.6f, 0.35f, 0.35f)));
        made.Add(Textured("M_PlasterSage", "painted_plaster_wall", 2.0f, new Color(0.55f, 0.63f, 0.5f)));
        made.Add(Textured("M_PlasterCream", "painted_plaster_wall", 2.0f, new Color(0.92f, 0.84f, 0.68f)));
        made.Add(Textured("M_PlasterBlue", "painted_plaster_wall", 2.0f, new Color(0.46f, 0.54f, 0.66f)));
        made.Add(Textured("M_PlasterGreen", "painted_plaster_wall", 2.0f, new Color(0.2f, 0.32f, 0.24f)));
        made.Add(Textured("M_StoneGrey", "painted_plaster_wall", 1.2f, new Color(0.55f, 0.54f, 0.52f)));
        made.Add(Textured("M_Carpet", "quatrefoil_jacquard_fabric", 1.2f, new Color(0.75f, 0.45f, 0.4f)));
        made.Add(Textured("M_Velvet", "velour_velvet", 1.0f, Color.white));
        made.Add(Textured("M_PathBrick", "herringbone_pavement", 2.0f, new Color(0.9f, 0.7f, 0.6f)));
        made.Add(Textured("M_Grass", "leafy_grass", 3.0f, Color.white));
        made.Add(Textured("M_Gravel", "gravel_floor", 2.0f, Color.white));
        made.Add(Textured("M_Marble", "marble_tiles", 2.0f, Color.white));
        made.Add(Textured("M_FireMarble", "marble_01", 1.2f, new Color(0.62f, 0.6f, 0.58f)));   // fireplace surround: veined stone, not shiny tiles
        made.Add(Plain("M_IronBlack", new Color(0.03f, 0.03f, 0.035f), 1f, 0.45f));
        made.Add(Plain("M_Brass", new Color(0.78f, 0.57f, 0.25f), 1f, 0.75f));
        made.Add(Plain("M_Crystal", new Color(0.95f, 0.95f, 1f), 0f, 0.98f));
        made.Add(Glass("M_GlassWindow", new Color(0.55f, 0.65f, 0.75f, 0.3f)));
        made.Add(Plain("M_BookRed", new Color(0.36f, 0.06f, 0.05f), 0f, 0.3f));
        made.Add(Plain("M_BookGreen", new Color(0.07f, 0.2f, 0.11f), 0f, 0.3f));
        made.Add(Plain("M_BookBlue", new Color(0.07f, 0.1f, 0.24f), 0f, 0.3f));
        made.Add(Plain("M_BookBrown", new Color(0.27f, 0.14f, 0.06f), 0f, 0.3f));
        made.Add(Plain("M_BookBlack", new Color(0.05f, 0.045f, 0.04f), 0f, 0.35f));
        made.Add(Plain("M_Felt", new Color(0.04f, 0.26f, 0.13f), 0f, 0.08f));
        made.Add(Plain("M_Leather", new Color(0.12f, 0.2f, 0.12f), 0f, 0.45f));
        made.Add(Plain("M_PianoBlack", new Color(0.015f, 0.015f, 0.018f), 0f, 0.92f));
        made.Add(Textured("M_Asphalt", "gravel_floor", 1.5f, new Color(0.22f, 0.22f, 0.24f)));
        made.Add(Textured("M_Hedge", "leafy_grass", 0.8f, new Color(0.28f, 0.42f, 0.24f)));
        made.Add(Plain("M_Water", new Color(0.02f, 0.05f, 0.07f), 0f, 0.97f));
        made.Add(Emissive("M_Ember", new Color(1f, 0.32f, 0.06f), 4f));
        made.Add(Emissive("M_ScreenCCTV", new Color(0.5f, 0.66f, 0.72f), 1.6f));
        made.Add(Emissive("M_WindowLitWarm", new Color(1f, 0.55f, 0.22f), 1.3f));
        made.Add(Emissive("M_LampBulb", new Color(1f, 0.8f, 0.55f), 6f));
        made.Add(Emissive("M_LedRed", new Color(1f, 0.05f, 0.05f), 4f));
        AssetDatabase.SaveAssets();
        return string.Join(", ", made);
    }

    static void FixImports()
    {
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Tex }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            bool changed = false;
            if (path.EndsWith("_normal.jpg") && ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; changed = true; }
            if ((path.EndsWith("_ms.png") || path.EndsWith("_ao.jpg")) && ti.sRGBTexture) { ti.sRGBTexture = false; changed = true; }
            if (ti.maxTextureSize != 2048) { ti.maxTextureSize = 2048; changed = true; }
            if (changed) ti.SaveAndReimport();
        }
    }

    static Material Get(string name)
    {
        var path = Out + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
        return m;
    }

    static T Load<T>(string p) where T : Object => AssetDatabase.LoadAssetAtPath<T>(p);

    static string Textured(string name, string id, float tileMetres, Color tint)
    {
        var m = Get(name); var b = Tex + id + "/" + id;
        var albedo = Load<Texture2D>(b + "_albedo.jpg");
        m.SetTexture("_BaseMap", albedo); m.SetColor("_BaseColor", tint);
        var n = Load<Texture2D>(b + "_normal.jpg");
        if (n) { m.SetTexture("_BumpMap", n); m.EnableKeyword("_NORMALMAP"); }
        var ms = Load<Texture2D>(b + "_ms.png");
        if (ms) { m.SetTexture("_MetallicGlossMap", ms); m.EnableKeyword("_METALLICSPECGLOSSMAP"); m.SetFloat("_Smoothness", 1f); }
        var ao = Load<Texture2D>(b + "_ao.jpg");
        if (ao) { m.SetTexture("_OcclusionMap", ao); m.EnableKeyword("_OCCLUSIONMAP"); }
        var s = Vector2.one / tileMetres;
        foreach (var t in new[] { "_BaseMap", "_BumpMap", "_MetallicGlossMap", "_OcclusionMap" }) m.SetTextureScale(t, s);
        EditorUtility.SetDirty(m);
        if (!albedo) throw new System.Exception("missing albedo for " + id);
        return name;
    }

    static string Plain(string name, Color c, float metal, float smooth)
    {
        var m = Get(name); m.SetColor("_BaseColor", c); m.SetFloat("_Metallic", metal); m.SetFloat("_Smoothness", smooth);
        EditorUtility.SetDirty(m); return name;
    }

    static string Glass(string name, Color c)
    {
        var m = Get(name); m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", 0.95f);
        m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0);
        m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = 3000;
        m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        EditorUtility.SetDirty(m); return name;
    }

    static string Emissive(string name, Color c, float intensity)
    {
        var m = Get(name); m.SetColor("_BaseColor", c * 0.5f);
        m.SetColor("_EmissionColor", c * intensity); m.EnableKeyword("_EMISSION");
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
        EditorUtility.SetDirty(m); return name;
    }
}
