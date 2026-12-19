// Written with Claude: imports Mansion_Props.fbx (procedural furniture, curtains, anchors) and places the Poly Haven
// glTF models listed in ph_layout.tsv / ph_garden.tsv (Blender coordinates) into SC_Mansion under PH_Props / PH_Garden.
using System; using System.Collections.Generic; using System.Linq; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;

public static class AssembleProps
{
    const string Fbx = "Assets/_Project/Art/Models/Mansion/Mansion_Props.fbx";
    const string PhDir = "Assets/_Project/Art/Models/PolyHaven/";
    [Serializable] class Item { public string id; public float x, y, z, face, s; public string mode; public bool col; public int on; }
    [Serializable] class Layout { public Item[] items; }

    static Vector3 U(float x, float y, float z) => new Vector3(-x, z, -y);   // Blender (Z up, -Y front) -> Unity

    public static string Build() => Place(Fbx, "Mansion_Props", "Props_Solid", "Assets/_Project/Data/ph_layout.tsv", "PH_Props");
    public static string Garden() => Place("Assets/_Project/Art/Models/Mansion/Mansion_Garden.fbx", "Mansion_Garden", "Garden_Solid", "Assets/_Project/Data/ph_garden.tsv", "PH_Garden");

    static string Place(string Fbx, string rootName, string solidName, string tsv, string phRoot)
    {
        AssetDatabase.Refresh();
        var mi = (ModelImporter)AssetImporter.GetAtPath(Fbx);
        mi.globalScale = 1; mi.useFileScale = true; mi.generateSecondaryUV = false; mi.importAnimation = false; mi.importCameras = false; mi.importLights = false;
        mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard; mi.materialLocation = ModelImporterMaterialLocation.InPrefab;
        mi.SaveAndReimport();
        mi.SearchAndRemapMaterials(ModelImporterMaterialName.BasedOnMaterialName, ModelImporterMaterialSearch.Everywhere);
        mi.SaveAndReimport();
        var old = GameObject.Find(rootName); if (old) UnityEngine.Object.DestroyImmediate(old);
        var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Fbx));
        go.name = rootName;
        foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
        {
            GameObjectUtility.SetStaticEditorFlags(mf.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
            if (mf.name == solidName) mf.gameObject.AddComponent<MeshCollider>();
        }
        var missingMats = go.GetComponentsInChildren<Renderer>().SelectMany(r => r.sharedMaterials)
            .Where(m => m == null || !AssetDatabase.GetAssetPath(m).StartsWith("Assets/_Project/Art/Materials")).Select(m => m ? m.name : "null").Distinct().ToArray();
        string ph = PlacePolyHaven(tsv, phRoot);
        EditorSceneManager.MarkSceneDirty(go.scene); EditorSceneManager.SaveOpenScenes();
        return $"unmapped=[{string.Join(",", missingMats)}] {ph}";
    }

    static Bounds WorldBounds(GameObject g)
    {
        var rs = g.GetComponentsInChildren<Renderer>();
        var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b;
    }

    static IEnumerable<Vector3> Corners(Bounds b)
    {
        for (int i = 0; i < 8; i++)
            yield return new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
    }

    static string PlacePolyHaven(string tsv, string phRoot)
    {
        // JsonUtility cannot see types in a script-run assembly, so the layout is read as tab-separated text.
        var layout = new Layout { items = System.IO.File.ReadAllLines(tsv).Where(l => l.Length > 0).Select(l =>
        {
            var f = l.Split('\t'); var c = System.Globalization.CultureInfo.InvariantCulture;
            return new Item { id = f[0], x = float.Parse(f[1], c), y = float.Parse(f[2], c), z = float.Parse(f[3], c), face = float.Parse(f[4], c),
                              mode = f[5], s = float.Parse(f[6], c), col = f[7] == "1", on = int.Parse(f[8]) };
        }).ToArray() };
        var old = GameObject.Find(phRoot); if (old) UnityEngine.Object.DestroyImmediate(old);
        var root = new GameObject(phRoot).transform;
        var placed = new List<GameObject>(); var missing = new HashSet<string>();
        int idx = -1;
        foreach (var it in layout.items)
        { idx++; try {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PhDir}{it.id}/{it.id}_1k.gltf");
            if (!prefab) { missing.Add(it.id); placed.Add(null); continue; }
            var g = PrefabUtility.InstantiatePrefab(prefab, root) as GameObject;
            if (!g) g = UnityEngine.Object.Instantiate(prefab, root);
            if (!g || g.GetComponentsInChildren<Renderer>().Length == 0) { missing.Add(it.id + "(norender)"); if (g) UnityEngine.Object.DestroyImmediate(g); placed.Add(null); continue; }
            g.name = it.id;
            float fr = it.face * Mathf.Deg2Rad;
            var n = new Vector3(-Mathf.Cos(fr), 0, -Mathf.Sin(fr));          // the way the front should look, in Unity
            g.transform.rotation = Quaternion.LookRotation(n, Vector3.up);
            g.transform.localScale = Vector3.one * (it.s <= 0 ? 1f : it.s);
            var p = U(it.x, it.y, it.z);
            if (it.mode == "on" && it.on >= 0 && placed[it.on])
            {
                var pb = WorldBounds(placed[it.on]); p = new Vector3(pb.center.x, pb.max.y, pb.center.z);
            }
            g.transform.position = p;
            var b = WorldBounds(g);
            var shift = new Vector3(p.x - b.center.x, 0, p.z - b.center.z);
            shift.y = it.mode == "hang" ? p.y - b.max.y : it.mode == "wall" ? p.y - b.center.y : p.y - b.min.y;
            if (it.mode == "wall" || it.mode == "wallfloor")
            {
                var t = new Vector3(n.z, 0, -n.x);
                shift = Vector3.Dot(shift, t) * t + Vector3.up * shift.y;
                float back = Corners(b).Min(c => Vector3.Dot(c - p, n));
                shift += -back * n + n * 0.005f;
            }
            g.transform.position += shift;
            foreach (var r in g.GetComponentsInChildren<Renderer>())
            {
                GameObjectUtility.SetStaticEditorFlags(r.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
                if (it.col && r.GetComponent<MeshFilter>()) r.gameObject.AddComponent<BoxCollider>();
                if (it.id.StartsWith("Chandelier") || it.id == "Lantern_01") r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            placed.Add(g);
        } catch (Exception e) { throw new Exception($"item {idx} {it.id} mode={it.mode} on={it.on}: {e.Message} {e.StackTrace}"); } }
        return $"ph_placed={placed.Count(x => x)} missing=[{string.Join(",", missing)}]";
    }
}
