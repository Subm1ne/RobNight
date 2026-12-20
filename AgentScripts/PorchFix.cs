// Written with Claude: after the porch rebuild, drops the old free-standing Unity drainpipe (the pipe is now part of the
// mansion mesh, against the corner column), moves the climb trigger to it and rebakes the NavMesh.
using System.Linq; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;
public static class PorchFix { public static string Run() {
  string s = "";
  var old = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include).FirstOrDefault(t => t.name == "Drainpipe" && t.GetComponent<MeshFilter>() && t.parent && t.parent.name == "Gameplay_Extras");
  if (old) { Object.DestroyImmediate(old.gameObject); s += "old pipe removed; "; }
  var up = Object.FindObjectsByType<RobNight.Passage>(FindObjectsInactive.Include).FirstOrDefault(p => p.name == "Pipe_Up");
  if (up) { up.transform.position = new Vector3(-7.3f, 0.6f, 15.2f); s += "Pipe_Up moved; "; }
  var nav = Object.FindAnyObjectByType<Unity.AI.Navigation.NavMeshSurface>(); nav.BuildNavMesh();
  EditorSceneManager.MarkSceneDirty(nav.gameObject.scene); EditorSceneManager.SaveOpenScenes();
  var ok = UnityEngine.AI.NavMesh.SamplePosition(new Vector3(-6.2f, 3.95f, 11.0f), out var h, 0.5f, -1);
  return s + $"navmesh rebuilt; balcony wing walkable={ok} at {h.position:F2}"; } }
