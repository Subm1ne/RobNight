// Written with Claude: removes the baked CCTV camera meshes from Props_Soft (triangles of the camera materials near
// every camera anchor, active or not) and saves the result as a new mesh asset; runtime models replace them.
using System.Collections.Generic; using System.Linq; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using RobNight;
public static class StripCams { public static string Run() {
  var mr = GameObject.Find("Props_Soft").GetComponent<MeshRenderer>(); var mf = mr.GetComponent<MeshFilter>();
  var src = mf.sharedMesh; var m = Object.Instantiate(src); m.name = "Props_Soft_NoCams";
  var anchors = Object.FindObjectsByType<SecurityCamera>(FindObjectsInactive.Include).Select(c => mr.transform.InverseTransformPoint(c.transform.position)).ToArray();
  var verts = m.vertices; var mats = mr.sharedMaterials; int removed = 0;
  var camMats = new HashSet<string> { "M_TrimWhite", "M_IronBlack", "M_LedRed" };
  for (int sub = 0; sub < m.subMeshCount; sub++) {
    if (sub >= mats.Length || !mats[sub] || !camMats.Contains(mats[sub].name)) continue;
    var tris = m.GetTriangles(sub); var keep = new List<int>(tris.Length);
    for (int t = 0; t < tris.Length; t += 3) {
      var a = verts[tris[t]]; var b = verts[tris[t + 1]]; var c = verts[tris[t + 2]];
      bool cam = anchors.Any(p => (a - p).magnitude < 0.62f && (b - p).magnitude < 0.62f && (c - p).magnitude < 0.62f);
      if (cam) removed++; else { keep.Add(tris[t]); keep.Add(tris[t + 1]); keep.Add(tris[t + 2]); } }
    m.SetTriangles(keep, sub); }
  AssetDatabase.CreateAsset(m, "Assets/_Project/Art/Models/Props_Soft_NoCams.asset");
  mf.sharedMesh = m; EditorUtility.SetDirty(mf); EditorSceneManager.MarkSceneDirty(mr.gameObject.scene); EditorSceneManager.SaveOpenScenes(); AssetDatabase.SaveAssets();
  return $"anchors={anchors.Length} trianglesRemoved={removed} mats=" + string.Join(",", mats.Select(x => x ? x.name : "null")); } }
