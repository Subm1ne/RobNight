using UnityEditor; using UnityEngine; using System.Linq;
public static class Probe { public static string Run() {
  var go = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/WeaponsPack/prefabs/HandsModelPrefab.prefab");
  var smr = go.GetComponentInChildren<SkinnedMeshRenderer>();
  string s = "bones=" + smr.bones.Length + " root=" + (smr.rootBone ? smr.rootBone.name : "-") + "\n";
  void Walk(Transform t, int d) { s += new string(' ', d * 2) + t.name + " p=" + t.position.ToString("F3") + "\n"; foreach (Transform c in t) Walk(c, d + 1); }
  Walk(go.transform.Find("finalHands"), 0);
  return s; } }
