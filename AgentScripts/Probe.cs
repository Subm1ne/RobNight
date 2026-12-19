using System.Linq; using UnityEditor; using UnityEngine;
public static class Probe {
  public static string Run() {
    AssetDatabase.Refresh();
    var dir="Assets/ithappy/Apocalypse_Free/Animations/Adult_Animations/"; var s="";
    foreach (var n in new[]{"AC_Adult_Idle_Relaxed","AC_Adult_Walk_Forward","AC_Adult_Run_Forward"}) { var c=AssetDatabase.LoadAssetAtPath<AnimationClip>(dir+n+".anim"); s+=n+" human="+(c?c.isHumanMotion.ToString():"null")+"; "; }
    foreach (var p in new[]{"Assets/BodyGuards/Meshes/SkelMesh_Bodyguard_02.fbx","Assets/Police_officer/Base_mesh/police_officer.fbx","Assets/ithappy/Casino_Free/Prefabs/Ready_Characters/77_Security.prefab"}) {
      var mi = AssetImporter.GetAtPath(p) as ModelImporter; s += "\n" + p + " rig=" + (mi ? mi.animationType.ToString() : "prefab");
      var go = AssetDatabase.LoadAssetAtPath<GameObject>(p); if (!go) { s += " NULL"; continue; }
      var an = go.GetComponentInChildren<Animator>(); s += " avatar=" + (an && an.avatar ? an.avatar.name + "/human=" + an.avatar.isHuman : "-");
      foreach (var r in go.GetComponentsInChildren<Renderer>()) s += "\n   " + r.name + " " + r.bounds.size.ToString("F2") + " " + string.Join(",", r.sharedMaterials.Select(m => m ? m.name + "(" + m.shader.name + ")" : "null")); }
    return s; } }
