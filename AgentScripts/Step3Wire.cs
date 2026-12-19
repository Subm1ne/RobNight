// Written with Claude: wires step 3 of the feedback pass into SC_Mansion: XRay layer + Render Objects pass, pistol and
// listen on the player, locked exterior doors, an unlatched kitchen window, a drainpipe to the front balcony,
// wardrobes/curtains to hide in, bushes to crouch in.
using System.Linq; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.AI;
using UnityEngine.Rendering; using UnityEngine.Rendering.Universal; using RobNight;
public static class Step3Wire {
  static Vector3 U(float bx, float by, float bz) => new Vector3(-bx, bz, -by);   // Blender -> Unity
  static Vector3 Nav(Vector3 p, float r = 2f) => NavMesh.SamplePosition(p, out var h, r, -1) ? h.position : p;
  static GameObject Root() { var r = GameObject.Find("Gameplay_Extras"); if (r) Object.DestroyImmediate(r); return new GameObject("Gameplay_Extras"); }

  public static string Run() {
    string log = "";
    // ---- XRay layer
    var tm = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
    var layers = tm.FindProperty("layers"); layers.GetArrayElementAtIndex(8).stringValue = "XRay"; tm.ApplyModifiedProperties();
    int xray = 8;
    // ---- XRay material + Render Objects pass
    const string mp = "Assets/_Project/Art/Materials/M_XRay.mat";
    var mat = AssetDatabase.LoadAssetAtPath<Material>(mp);
    if (!mat) { mat = new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(mat, mp); }
    mat.SetColor("_BaseColor", new Color(1f, 0.42f, 0.12f)); EditorUtility.SetDirty(mat);
    var rd = AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Settings/PC_Renderer.asset");
    var feat = rd.rendererFeatures.OfType<RenderObjects>().FirstOrDefault(f => f.name == "XRayGuards");
    if (!feat) {
      feat = ScriptableObject.CreateInstance<RenderObjects>(); feat.name = "XRayGuards";
      AssetDatabase.AddObjectToAsset(feat, rd);
      var so = new SerializedObject(rd);
      var list = so.FindProperty("m_RendererFeatures"); list.arraySize++; list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = feat;
      AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feat, out string _, out long lid);
      var map = so.FindProperty("m_RendererFeatureMap"); map.arraySize++; map.GetArrayElementAtIndex(map.arraySize - 1).longValue = lid;
      so.ApplyModifiedProperties(); }
    var st = feat.settings; st.Event = RenderPassEvent.AfterRenderingOpaques;
    st.filterSettings.RenderQueueType = RenderQueueType.Opaque; st.filterSettings.LayerMask = 1 << xray;
    st.overrideMaterial = mat; st.overrideDepthState = true; st.depthCompareFunction = CompareFunction.Greater; st.enableWrite = false;
    feat.Create(); EditorUtility.SetDirty(feat); EditorUtility.SetDirty(rd); AssetDatabase.SaveAssets();

    // ---- player gear
    var player = Object.FindAnyObjectByType<PlayerController>(FindObjectsInactive.Include);
    if (!player.GetComponent<Pistol>()) player.gameObject.AddComponent<Pistol>();
    if (!player.GetComponent<FocusVision>()) player.gameObject.AddComponent<FocusVision>();

    var root = Root();
    var wood = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/M_WoodDark.mat");
    var iron = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/M_IronBlack.mat");
    var brass = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/M_Brass.mat");

    // ---- locked exterior doors (the merged door mesh is hidden; these leaves swing)
    foreach (var r in Object.FindObjectsByType<MeshRenderer>()) if (r.name == "Doors") { r.enabled = false; EditorUtility.SetDirty(r); }
    Door(root, "FrontDoor", "front door", new Vector3(0, 0, 11.91f), 1.8f, 2.9f, 6f, true, wood, brass);
    Door(root, "BackDoor", "back door", new Vector3(0, 0, -9.91f), 1.4f, 2.6f, 3.5f, false, wood, brass);

    // ---- unlatched kitchen window (east side; Blender x 19.7, y 8.0)
    var outside = Nav(new Vector3(-20.9f, -0.5f, -8f)); var inside = Nav(new Vector3(-18.6f, 0f, -8f));
    Pass(root, "Window_Out", "climb in through the unlatched kitchen window", new Vector3(-20.25f, 0.9f, -8f), new Vector3(0.5f, 1.4f, 1.3f), inside, 90f, 1.3f, 2f);
    Pass(root, "Window_In", "climb out of the kitchen window", new Vector3(-19.25f, 1.1f, -8f), new Vector3(0.5f, 1.4f, 1.3f), outside, -90f, 1.0f, 2f);
    log += $"window out={outside} in={inside}\n";

    // ---- drainpipe up to the front balcony, balcony window into the upper floor
    var pipe = GameObject.CreatePrimitive(PrimitiveType.Cylinder); pipe.name = "Drainpipe"; pipe.transform.SetParent(root.transform);
    pipe.transform.position = new Vector3(-7.6f, 2.0f, 15.5f); pipe.transform.localScale = new Vector3(0.11f, 2.6f, 0.11f);
    pipe.GetComponent<Renderer>().sharedMaterial = iron; Object.DestroyImmediate(pipe.GetComponent<Collider>());
    var ground = Nav(new Vector3(-8.1f, -0.5f, 16.3f)); var balcony = new Vector3(-6.4f, 3.93f, 13.7f);
    var upper = Nav(new Vector3(-6.4f, 3.96f, 10.6f), 2.5f);
    Pass(root, "Pipe_Up", "climb the drainpipe to the balcony", new Vector3(-7.6f, 0.6f, 15.7f), new Vector3(1.0f, 1.6f, 1.0f), balcony, 180f, 2.2f, 3f);
    Pass(root, "Pipe_Down", "climb down the drainpipe", new Vector3(-7.0f, 4.6f, 15.0f), new Vector3(0.8f, 1.2f, 0.8f), ground, 0f, 1.6f, 3f);
    Pass(root, "Balcony_In", "force the balcony window and slip inside", new Vector3(-6.4f, 4.9f, 12.25f), new Vector3(1.3f, 1.6f, 0.5f), upper, 180f, 2.5f, 4f);
    Pass(root, "Balcony_Out", "climb out onto the balcony", new Vector3(-6.4f, 4.9f, 11.6f), new Vector3(1.3f, 1.6f, 0.5f), balcony, 0f, 1.0f, 2f);
    log += $"balcony={balcony} upper={upper}\n";

    // ---- wardrobes
    var rooms = Object.FindObjectsByType<Transform>().Where(t => t.name.StartsWith("Anchor_Room_")).ToArray();
    int hides = 0;
    foreach (var cab in GameObject.Find("PH_Props").transform.Cast<Transform>().Where(t => t.name.StartsWith("GothicCabinet_01") || t.name.StartsWith("vintage_cabinet_01"))) {
      var b = new Bounds(cab.position, Vector3.zero); foreach (var r in cab.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
      var room = rooms.Where(r => Mathf.Abs(r.position.y - b.min.y) < 1.5f).OrderBy(r => (r.position - b.center).sqrMagnitude).First();
      var to = room.position - b.center; to.y = 0;
      var dir = Mathf.Abs(to.x) > Mathf.Abs(to.z) ? new Vector3(Mathf.Sign(to.x), 0, 0) : new Vector3(0, 0, Mathf.Sign(to.z));
      float half = Mathf.Abs(Vector3.Dot(b.extents, dir));
      var hs = cab.GetComponent<HideSpot>() ?? cab.gameObject.AddComponent<HideSpot>();
      hs.Label = cab.name.StartsWith("Gothic") ? "wardrobe" : "cabinet";
      hs.Inside = new Vector3(b.center.x, b.min.y, b.center.z) - dir * 0.05f; hs.Yaw = Quaternion.LookRotation(dir).eulerAngles.y;
      hs.ExitPoint = Nav(b.center + dir * (half + 0.6f)); EditorUtility.SetDirty(hs); hides++; }

    // ---- curtains (one full-length pair per furnished room)
    var wins = Newtonsoft.Json.Linq.JArray.Parse(System.IO.File.ReadAllText("Blender/export/windows.json"));
    var used = new System.Collections.Generic.HashSet<string>();
    foreach (var w in wins) {
      string room = (string)w["room"]; if (new[] { "Kitchen", "Security", "Service", "Hall", "Gallery", "Corridor", "Stairs" }.Contains(room) || !used.Add(room)) continue;
      float bx = (float)w["x"], by = (float)w["y"], nx = (float)w["nx"], ny = (float)w["ny"], ww = (float)w["w"], z0 = (float)w["z0"];
      var inward = new Vector3(-nx, 0, -ny); var tangent = Vector3.Cross(Vector3.up, inward);
      var pos = U(bx, by, z0) + inward * 0.32f + tangent * (ww / 2f + 0.22f);
      var go = new GameObject("Curtain_" + room); go.transform.SetParent(root.transform); go.transform.position = pos + Vector3.up * 1.1f;
      go.transform.rotation = Quaternion.LookRotation(inward);
      var bc = go.AddComponent<BoxCollider>(); bc.isTrigger = true; bc.size = new Vector3(0.7f, 2.2f, 0.45f);
      var hs = go.AddComponent<HideSpot>(); hs.Label = "curtains"; hs.Inside = pos; hs.Yaw = Quaternion.LookRotation(inward).eulerAngles.y;
      hs.ExitPoint = Nav(pos + inward * 0.8f); hides++; }

    // ---- bushes to crouch in (the big shrubs; their colliders go so you can step inside)
    int bushes = 0;
    foreach (var t in GameObject.Find("PH_Garden").GetComponentsInChildren<Transform>().Where(t => t.name.StartsWith("shrub_02_") || t.name == "shrub_02")) {
      var r = t.GetComponent<Renderer>(); if (!r) continue;
      foreach (var c in t.GetComponents<Collider>()) Object.DestroyImmediate(c);
      var bu = t.GetComponent<Bush>() ?? t.gameObject.AddComponent<Bush>(); bu.Radius = Mathf.Max(0.8f, Mathf.Min(r.bounds.extents.x, r.bounds.extents.z) * 0.9f); bushes++; }

    EditorSceneManager.MarkSceneDirty(player.gameObject.scene); EditorSceneManager.SaveScene(player.gameObject.scene);
    return log + $"hides={hides} bushes={bushes}";
  }

  static void Door(GameObject root, string name, string label, Vector3 at, float w, float h, float pick, bool dbl, Material wood, Material brass) {
    var go = new GameObject(name); go.transform.SetParent(root.transform); go.transform.position = at;
    var bc = go.AddComponent<BoxCollider>(); bc.center = new Vector3(0, h / 2, 0); bc.size = new Vector3(w, h, 0.3f);
    var ob = go.AddComponent<NavMeshObstacle>(); ob.shape = NavMeshObstacleShape.Box; ob.center = bc.center; ob.size = new Vector3(w, h, 0.5f); ob.carving = true;
    var ld = go.AddComponent<LockedDoor>(); ld.Label = label; ld.PickSeconds = pick;
    int n = dbl ? 2 : 1; float lw = w / n; ld.Leaves = new Transform[n]; ld.OpenAngles = new float[n];
    bool inwardNegZ = at.z > 0;   // front door opens into the hall (-z), back door into the corridor (+z)
    for (int i = 0; i < n; i++) {
      float side = n == 1 ? 1f : (i == 0 ? -1f : 1f);
      var pivot = new GameObject("Leaf" + i).transform; pivot.SetParent(go.transform, false); pivot.localPosition = new Vector3(side * w / 2, 0, 0);
      var leaf = GameObject.CreatePrimitive(PrimitiveType.Cube); Object.DestroyImmediate(leaf.GetComponent<Collider>());
      leaf.transform.SetParent(pivot, false); leaf.transform.localPosition = new Vector3(-side * lw / 2, h / 2, 0); leaf.transform.localScale = new Vector3(lw - 0.02f, h - 0.02f, 0.07f);
      leaf.GetComponent<Renderer>().sharedMaterial = wood;
      var knob = GameObject.CreatePrimitive(PrimitiveType.Sphere); Object.DestroyImmediate(knob.GetComponent<Collider>());
      knob.transform.SetParent(pivot, false); knob.transform.localPosition = new Vector3(-side * (lw - 0.12f), 1.05f, inwardNegZ ? 0.06f : -0.06f); knob.transform.localScale = Vector3.one * 0.07f;
      knob.GetComponent<Renderer>().sharedMaterial = brass;
      ld.Leaves[i] = pivot; ld.OpenAngles[i] = side * (inwardNegZ ? 100f : -100f); }
  }

  static void Pass(GameObject root, string name, string text, Vector3 at, Vector3 size, Vector3 dest, float yaw, float secs, float noise) {
    var go = new GameObject(name); go.transform.SetParent(root.transform); go.transform.position = at;
    var bc = go.AddComponent<BoxCollider>(); bc.isTrigger = true; bc.size = size;
    var p = go.AddComponent<Passage>(); p.Text = text; p.Destination = dest; p.DestinationYaw = yaw; p.Seconds = secs; p.NoiseRadius = noise; }
}
