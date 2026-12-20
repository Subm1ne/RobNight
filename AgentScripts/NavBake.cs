// Written with Claude: bakes the NavMesh into SC_Mansion_NavMesh.asset (replacing the old asset cleanly) and reloads it.
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using Unity.AI.Navigation;
public static class NavBake { public static string Run() {
  const string path = "Assets/_Project/Scenes/SC_Mansion_NavMesh.asset";
  var s = Object.FindAnyObjectByType<NavMeshSurface>(); s.RemoveData();
  // doors carve the mesh at runtime (NavMeshObstacle), so the bake must see their openings: switch their colliders off meanwhile
  var doors = System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Where(System.Linq.Enumerable.Select(Object.FindObjectsByType<UnityEngine.AI.NavMeshObstacle>(), o => o.GetComponent<Collider>()), c => c && c.enabled));
  foreach (var c in doors) c.enabled = false;
  try { s.BuildNavMesh(); } finally { foreach (var c in doors) c.enabled = true; }
  var data = s.navMeshData; if (AssetDatabase.Contains(data)) return "already an asset?";
  AssetDatabase.DeleteAsset(path); AssetDatabase.CreateAsset(data, path); AssetDatabase.SaveAssets();
  s.navMeshData = AssetDatabase.LoadAssetAtPath<UnityEngine.AI.NavMeshData>(path); s.RemoveData(); s.AddData();
  EditorUtility.SetDirty(s); EditorSceneManager.MarkSceneDirty(s.gameObject.scene); EditorSceneManager.SaveOpenScenes();
  return "verts=" + UnityEngine.AI.NavMesh.CalculateTriangulation().vertices.Length; } }
