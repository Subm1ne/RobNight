// Written with Claude: renders one preview per room from Blender-space camera/target pairs.
using UnityEngine;
public static class RoomShots
{
    static readonly (string n, float cx, float cy, float cz, float tx, float ty, float tz)[] Views =
    {
        ("salon", -12.6f, -1.0f, 1.7f, -18f, -7f, 0.9f), ("library", -12.6f, 0.6f, 1.7f, -18f, 8f, 1.0f), ("billiard", -6.6f, 9.4f, 1.8f, -10f, 2f, 0.8f),
        ("parlor", -6.5f, -0.6f, 1.7f, -11f, -8f, 0.8f), ("dining", 12.6f, -0.6f, 1.7f, 18f, -8f, 0.8f), ("lounge", 11.5f, -0.6f, 1.7f, 7f, -8f, 0.8f),
        ("kitchen", 12.6f, 0.6f, 1.7f, 18f, 8f, 0.9f), ("security", 11.4f, 0.6f, 1.7f, 7f, 8f, 1.0f),
        ("master", -12.6f, -0.6f, 5.7f, -18f, -8f, 4.8f), ("office", 12.6f, -0.6f, 5.7f, 18f, -8f, 4.8f), ("artroom", 9f, -0.6f, 5.7f, 9f, -9f, 5.4f),
        ("trophy", -6.6f, 5.4f, 5.7f, -11f, 0.6f, 5.0f), ("guestE", 12.6f, 0.6f, 5.7f, 18f, 5f, 4.9f), ("corridor", -19f, 8f, 5.7f, 0f, 8f, 5.4f),
        ("hall", 0f, 5.2f, 5.6f, 0f, -11f, 1.0f), ("dressing", -6.6f, -0.6f, 5.7f, -11f, -8f, 4.8f),
        ("street", -14f, -44f, 1.8f, 0f, -14f, 3.0f), ("gate", 0f, -30.5f, 1.7f, 0f, -14f, 3.5f), ("aerial", -40f, -62f, 26f, 0f, 0f, 0f),
        ("backgarden", 6f, 36f, 2.4f, 0f, 10f, 2.5f), ("side", 31f, -20f, 1.8f, 24f, 10f, 1.5f),
    };
    public static string All(string only)
    {
        var s = "";
        foreach (var v in Views)
        {
            if (only != "all" && !only.Contains(v.n)) continue;
            var p = new Vector3(-v.cx, v.cz, -v.cy); var t = new Vector3(-v.tx, v.tz, -v.ty); var d = t - p;
            float ry = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, rx = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
            s += Shot.Take($".superpowers/shots/{v.n}.png", p.x, p.y, p.z, rx, ry, 72f, 1280, 720) + " ";
        }
        return s;
    }
}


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
