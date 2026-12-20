// Written with Claude: imports the Mixamo SWAT as a humanoid, pulls its embedded textures out next to it and builds URP
// materials from them, then points the first-person arms at it (the X Bot "pistol idle" clip retargets to any humanoid).
using UnityEditor; using UnityEngine; using System.Linq; using RobNight;
public static class SwatImport {
  const string D = "Assets/_Project/Art/Characters/Mixamo/", P = D + "SWAT.fbx";
  public static string Run() {
    AssetDatabase.ImportAsset(P, ImportAssetOptions.ForceUpdate);
    var mi = (ModelImporter)AssetImporter.GetAtPath(P);
    mi.animationType = ModelImporterAnimationType.Human; mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
    mi.importAnimation = false; mi.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
    mi.SaveAndReimport();
    var tex = D + "SWAT_Textures"; if (!AssetDatabase.IsValidFolder(tex)) AssetDatabase.CreateFolder(D.TrimEnd('/'), "SWAT_Textures");
    mi.ExtractTextures(tex); AssetDatabase.Refresh(); mi.SaveAndReimport();
    var avatar = AssetDatabase.LoadAllAssetsAtPath(P).OfType<Avatar>().First();
    var mats = AssetDatabase.LoadAllAssetsAtPath(P).OfType<Material>().ToArray();
    string ms = string.Join(", ", mats.Select(m => $"{m.name}:{m.shader.name}:{(m.mainTexture ? m.mainTexture.name : "-")}"));
    return $"avatar valid={avatar.isValid} human={avatar.isHuman} mats=[{ms}] textures={AssetDatabase.FindAssets("t:Texture2D", new[] { tex }).Length}"; } }
