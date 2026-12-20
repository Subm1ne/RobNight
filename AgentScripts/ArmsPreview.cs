// Written with Claude: renders the low-poly FPS arms prefab with one of its clips sampled, from the clip's own camera view.
using UnityEditor; using UnityEngine; using System.Linq;
public static class ArmsPreview {
  public static string Run(string clipName, float t, string shot) {
    var root = "Assets/GLASSOFCOINS - FPS low poly fps/pistol1/";
    var pf = AssetDatabase.LoadAssetAtPath<GameObject>(root + "pistol1_prefab/pistol1_prefab.prefab");
    var go = (GameObject)Object.Instantiate(pf); go.transform.position = new Vector3(0, 500, 0);
    var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(root + "pistol1_anim/pistol1_hands_" + clipName + "_pistol1.anim");
    if (clip) clip.SampleAnimation(go, t);
    string info = "children: " + string.Join(",", go.GetComponentsInChildren<Transform>().Take(12).Select(x => x.name)) + " | cams=" + go.GetComponentsInChildren<Camera>().Length
      + " | mats=" + string.Join(",", go.GetComponentsInChildren<Renderer>().SelectMany(r => r.sharedMaterials).Select(m => m ? m.name + ":" + m.shader.name : "null").Distinct());
    var camGo = new GameObject("PrevCam"); var cam = camGo.AddComponent<Camera>();
    var own = go.GetComponentInChildren<Camera>();
    if (own) { cam.transform.SetPositionAndRotation(own.transform.position, own.transform.rotation); cam.fieldOfView = own.fieldOfView; own.enabled = false; }
    else { var b = go.GetComponentsInChildren<Renderer>().Select(r => r.bounds).Aggregate((a, c) => { a.Encapsulate(c); return a; }); cam.transform.position = b.center - Vector3.forward * b.size.magnitude * 1.2f; cam.transform.LookAt(b.center); info += " bounds=" + b.size; }
    cam.nearClipPlane = 0.01f; cam.backgroundColor = new Color(0.25f, 0.25f, 0.28f); cam.clearFlags = CameraClearFlags.SolidColor;
    var lg = new GameObject("PrevLight"); var l = lg.AddComponent<Light>(); l.type = LightType.Directional; l.intensity = 1.5f; lg.transform.rotation = Quaternion.Euler(40, 30, 0);
    var rt = new RenderTexture(960, 540, 24); cam.targetTexture = rt; cam.Render();
    RenderTexture.active = rt; var tex = new Texture2D(960, 540, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 960, 540), 0, 0); tex.Apply(); RenderTexture.active = null;
    System.IO.File.WriteAllBytes(".superpowers/shots/" + shot + ".png", tex.EncodeToPNG());
    cam.targetTexture = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(camGo); Object.DestroyImmediate(lg); Object.DestroyImmediate(go);
    return info; } }
