using UnityEditor; using UnityEngine;
public static class MatPreview {
  public static string Show() {
    var old = GameObject.Find("MatPreview"); if (old) Object.DestroyImmediate(old);
    var root = new GameObject("MatPreview");
    var guids = AssetDatabase.FindAssets("t:Material", new[]{"Assets/_Project/Art/Materials"});
    int i = 0;
    foreach (var g in guids) {
      var s = GameObject.CreatePrimitive(PrimitiveType.Sphere); s.transform.SetParent(root.transform);
      s.transform.localScale = Vector3.one * 2f;
      s.transform.position = new Vector3((i % 7) * 2.4f - 7.2f, 2.6f - (i / 7) * 2.4f, 10f);
      s.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g)); i++;
    }
    var cam = Camera.main; cam.transform.position = new Vector3(0, 0.2f, -1); cam.transform.rotation = Quaternion.identity;
    return i + " spheres";
  }
  public static string Clear() { var o = GameObject.Find("MatPreview"); if (o) Object.DestroyImmediate(o); return "cleared"; }
}
