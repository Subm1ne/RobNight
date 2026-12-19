// Written with Claude: drops the oak's billboard LOD (its texture renders cyan in URP) and keeps the mesh LODs.
using System.Linq; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;
public static class TreeLod {
  public static string Run() {
    string s = ""; int n = 0;
    foreach (var lg in GameObject.Find("Trees").GetComponentsInChildren<LODGroup>()) {
      var lods = lg.GetLODs(); if (n == 0) s += lg.name + ": " + string.Join(" | ", lods.Select(l => l.screenRelativeTransitionHeight.ToString("F3") + ":" + string.Join(",", l.renderers.Where(r => r).Select(r => r.name + "/" + r.sharedMaterial.name))));
      var keep = lods.Where(l => !l.renderers.Any(r => r && r.sharedMaterial && r.sharedMaterial.name.Contains("Billboard"))).ToArray();
      foreach (var l in lods.Except(keep)) foreach (var r in l.renderers) if (r) r.enabled = false;
      if (keep.Length > 0) { keep[keep.Length - 1].screenRelativeTransitionHeight = 0.005f; lg.SetLODs(keep); }
      n++; }
    EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene()); EditorSceneManager.SaveOpenScenes();
    return n + " groups. " + s; } }
