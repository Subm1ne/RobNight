// Written with Claude: imports Mansion_Shell.fbx with project materials, colliders and static flags,
// saves PF_Mansion and places it in SC_Mansion.
using System.Linq; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;

public static class AssembleMansion
{
    const string Fbx = "Assets/_Project/Art/Models/Mansion/Mansion_Shell.fbx";
    const string Prefab = "Assets/_Project/Prefabs/PF_Mansion.prefab";
    static readonly string[] NoCollider = { "Ceiling", "Roof", "Trim_Exterior", "Trim_Facade", "Trim_Interior", "Turret", "Hall_Deco", "Doors" };   // door leaves get their own colliders when doors become interactive

    public static string Build()
    {
        AssetDatabase.Refresh();
        var mi = (ModelImporter)AssetImporter.GetAtPath(Fbx);
        mi.globalScale = 1; mi.useFileScale = true; mi.generateSecondaryUV = true; mi.secondaryUVHardAngle = 70;
        mi.isReadable = false; mi.addCollider = false; mi.importAnimation = false; mi.importCameras = false; mi.importLights = false;
        mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        mi.materialLocation = ModelImporterMaterialLocation.InPrefab;
        mi.SaveAndReimport();
        mi.SearchAndRemapMaterials(ModelImporterMaterialName.BasedOnMaterialName, ModelImporterMaterialSearch.Everywhere);
        mi.SaveAndReimport();

        var model = AssetDatabase.LoadAssetAtPath<GameObject>(Fbx);
        var go = (GameObject)PrefabUtility.InstantiatePrefab(model);
        go.name = "PF_Mansion";
        int colliders = 0;
        foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
        {
            var t = mf.transform; var n = t.name;
            GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.ContributeGI | StaticEditorFlags.OccluderStatic |
                StaticEditorFlags.OccludeeStatic | StaticEditorFlags.BatchingStatic | StaticEditorFlags.ReflectionProbeStatic);
            if (n.EndsWith("_RampCollider"))
            {
                t.GetComponent<MeshRenderer>().enabled = false;
                t.gameObject.AddComponent<MeshCollider>(); colliders++;
                continue;
            }
            if (n == "Chandelier") t.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (n.StartsWith("Stairs_") || NoCollider.Contains(n) || n == "Chandelier") continue;
            t.gameObject.AddComponent<MeshCollider>(); colliders++;
        }
        var old = GameObject.Find("PF_Mansion"); if (old && old != go) Object.DestroyImmediate(old);
        var prefab = PrefabUtility.SaveAsPrefabAssetAndConnect(go, Prefab, InteractionMode.AutomatedAction);
        EditorSceneManager.MarkSceneDirty(go.scene); EditorSceneManager.SaveOpenScenes();
        var missing = go.GetComponentsInChildren<Renderer>().SelectMany(r => r.sharedMaterials).Where(m => m == null || !AssetDatabase.GetAssetPath(m).StartsWith("Assets/_Project/Art/Materials")).Select(m => m ? m.name : "null").Distinct().ToArray();
        return $"colliders={colliders} unmapped=[{string.Join(",", missing)}] bounds={go.GetComponentsInChildren<Renderer>().Select(r => r.bounds).Aggregate((a, b) => { a.Encapsulate(b); return a; })}";
    }
}
