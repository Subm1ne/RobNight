using System.Linq; using UnityEngine; using UnityEditor;
public static class Probe {
  public static string Bounds() {
    var mf = GameObject.Find("PF_Mansion").GetComponentsInChildren<MeshFilter>().First(m => m.name == "Windows");
    var path = AssetDatabase.GetAssetPath(mf.sharedMesh);
    var mi = (ModelImporter)AssetImporter.GetAtPath(path); bool r = mi.isReadable; mi.isReadable = true; mi.SaveAndReimport();
    mf = GameObject.Find("PF_Mansion").GetComponentsInChildren<MeshFilter>().First(m => m.name == "Windows");
    var tr = mf.transform; var far = mf.sharedMesh.vertices.Select(v => tr.TransformPoint(v)).Where(v => Mathf.Abs(v.x) > 21.5 || Mathf.Abs(v.z) > 16).Take(8).ToArray();
    mi.isReadable = r; mi.SaveAndReimport();
    return string.Join(" ", far);
  }
}
