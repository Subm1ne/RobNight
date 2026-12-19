// Renders a camera to a PNG at a fixed resolution (independent of the Game view size).
using UnityEngine;
public static class Shot {
  public static string Take(string path, float px, float py, float pz, float rx, float ry, float fov = 60f, int w = 1600, int h = 900) {
    var go = new GameObject("ShotCam"); var cam = go.AddComponent<Camera>();
    var main = Camera.main; if (main) cam.CopyFrom(main);
    go.transform.position = new Vector3(px, py, pz); go.transform.rotation = Quaternion.Euler(rx, ry, 0); cam.fieldOfView = fov;
    var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
    cam.targetTexture = rt; cam.Render();
    RenderTexture.active = rt; var tex = new Texture2D(w, h, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
    System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
    RenderTexture.active = null; cam.targetTexture = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(tex); Object.DestroyImmediate(go);
    return path;
  }
}
