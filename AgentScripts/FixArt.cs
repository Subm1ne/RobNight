// Written with Claude: puts oil-painting canvases in every photo/poster frame so the art fits a Victorian house.
using System.Linq; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;
public static class FixArt {
  public static string Run() {
    var paint = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r => r.name.StartsWith("fancy_picture_frame_0") && r.name.Contains("canvas"))
      .Select(r => r.sharedMaterial).Where(m => m).Distinct().ToArray();
    int n = 0, i = 0;
    foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) {
      var mats = r.sharedMaterials; bool ch = false;
      for (int k = 0; k < mats.Length; k++) if (mats[k] && mats[k].name.Contains("_artwork")) { mats[k] = paint[i++ % paint.Length]; ch = true; }
      if (ch) { Undo.RecordObject(r, "art"); r.sharedMaterials = mats; n++; } }
    EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene()); EditorSceneManager.SaveOpenScenes();
    return "paintings=" + paint.Length + " frames=" + n; } }
