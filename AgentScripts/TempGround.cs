using UnityEditor; using UnityEngine;
public static class TempGround {
  public static string Make() {
    var old = GameObject.Find("Ground_Temp"); if (old) Object.DestroyImmediate(old);
    var g = GameObject.CreatePrimitive(PrimitiveType.Plane); g.name = "Ground_Temp"; g.transform.localScale = new Vector3(16, 1, 16);
    var src = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/M_Grass.mat");
    var m = new Material(src); m.name = "M_Grass_TempPlane";
    foreach (var t in new[]{"_BaseMap","_BumpMap","_MetallicGlossMap","_OcclusionMap"}) m.SetTextureScale(t, new Vector2(40, 40));
    m.SetColor("_BaseColor", new Color(0.6f, 0.7f, 0.55f));
    g.GetComponent<Renderer>().sharedMaterial = m; g.transform.position = new Vector3(0, -0.55f, 0);
    return "ok";
  }
}
