using UnityEditor; using UnityEngine; using System.Linq;
public static class Probe { public static string Run() {
  AssetDatabase.Refresh();
  var path = "Assets/Easy FPS/Model_Animations_Textures/main character/FPS_Character.fbx";
  var clips = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__"));
  var go = AssetDatabase.LoadAssetAtPath<GameObject>(path); string s = "clips: " + string.Join(", ", clips.Select(c => c.name + ":" + c.length.ToString("F2") + (c.legacy ? "L" : ""))) + "\n";
  var imp = (ModelImporter)AssetImporter.GetAtPath(path); s += "anim type=" + imp.animationType + " clipsDef=" + imp.clipAnimations.Length + " default=" + imp.defaultClipAnimations.Length + "\n";
  foreach (var c in imp.defaultClipAnimations) s += "  def " + c.name + " " + c.firstFrame + "-" + c.lastFrame + "\n";
  foreach (var t in go.GetComponentsInChildren<Transform>(true)) { var r = t.GetComponent<Renderer>(); if (r) s += t.name + " " + r.GetType().Name + " b=" + r.bounds.size.ToString("F2") + " mats=" + string.Join(",", r.sharedMaterials.Select(m => m ? m.name : "-")) + "\n"; }
  return s; } }
