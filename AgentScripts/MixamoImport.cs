// Written with Claude: imports the Mixamo X Bot as a humanoid, its "pistol idle" clip on the same avatar (looping,
// root baked in place), and builds a one-state animator controller for the first-person arms.
using UnityEditor; using UnityEditor.Animations; using UnityEngine; using System.Linq;
public static class MixamoImport {
  const string D = "Assets/_Project/Art/Characters/Mixamo/";
  public static string Run() {
    AssetDatabase.ImportAsset(D + "XBot.fbx", ImportAssetOptions.ForceUpdate);
    var mi = (ModelImporter)AssetImporter.GetAtPath(D + "XBot.fbx");
    mi.animationType = ModelImporterAnimationType.Human; mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
    mi.importAnimation = false; mi.materialImportMode = ModelImporterMaterialImportMode.None; mi.SaveAndReimport();
    var avatar = AssetDatabase.LoadAllAssetsAtPath(D + "XBot.fbx").OfType<Avatar>().First();
    AssetDatabase.ImportAsset(D + "Pistol_Idle.fbx", ImportAssetOptions.ForceUpdate);
    var ai = (ModelImporter)AssetImporter.GetAtPath(D + "Pistol_Idle.fbx");
    ai.animationType = ModelImporterAnimationType.Human; ai.avatarSetup = ModelImporterAvatarSetup.CopyFromOther; ai.sourceAvatar = avatar;
    ai.materialImportMode = ModelImporterMaterialImportMode.None;
    var clips = ai.defaultClipAnimations;
    foreach (var c in clips) { c.name = "Pistol_Idle"; c.loopTime = true; c.lockRootRotation = true; c.lockRootHeightY = true; c.lockRootPositionXZ = true; c.keepOriginalOrientation = true; c.keepOriginalPositionY = true; c.keepOriginalPositionXZ = true; }
    ai.clipAnimations = clips; ai.SaveAndReimport();
    var clip = AssetDatabase.LoadAllAssetsAtPath(D + "Pistol_Idle.fbx").OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview"));
    const string cp = "Assets/_Project/Animation/AC_ViewArms_Mixamo.controller";
    AssetDatabase.DeleteAsset(cp);
    var ac = AnimatorController.CreateAnimatorControllerAtPath(cp);
    ac.layers[0].stateMachine.AddState("Pistol_Idle").motion = clip;
    AssetDatabase.SaveAssets();
    return $"avatar valid={avatar.isValid} human={avatar.isHuman} clip={clip.name} len={clip.length:F2}"; } }
