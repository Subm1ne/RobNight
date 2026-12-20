// Written with Claude: three more ways into the mansion: a west library window with a broken latch, a coal hatch against
// the back wall into the billiard room, and a garden trellis up the west wall to the guest bedroom. Wall faces and the
// ground are measured with raycasts, never guessed. Rebuilt on each run.
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.AI; using RobNight;
public static class EntryWire {
  static Vector3 Nav(Vector3 p, float r = 2f) => NavMesh.SamplePosition(p, out var h, r, -1) ? h.position : p;
  static Material M(string n) => AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/" + n + ".mat");

  public static string Run() {
    var extras = GameObject.Find("Gameplay_Extras"); var old = extras.transform.Find("MoreEntries"); if (old) Object.DestroyImmediate(old.gameObject);
    var root = new GameObject("MoreEntries"); root.transform.SetParent(extras.transform, false);
    var wood = M("M_WoodDark"); var iron = M("M_IronBlack"); var white = M("M_TrimWhite"); var stone = M("M_StoneGrey"); string log = "";

    // west wall face (Unity +x side) and back wall face (Unity -z side), measured between windows
    float westX = Physics.Raycast(new Vector3(26f, 2f, -3f), Vector3.left, out var hw, 10f) ? hw.point.x : throw new System.Exception("west wall");
    float backZ = Physics.Raycast(new Vector3(9f, 1f, -14f), Vector3.forward, out var hb, 6f) ? hb.point.z : throw new System.Exception("back wall");
    float groundY = Physics.Raycast(new Vector3(9f, 3f, -11f), Vector3.down, out var hg, 6f) ? hg.point.y : throw new System.Exception("ground");
    log += $"west x={westX:F3} back z={backZ:F3} ground y={groundY:F3}\n";

    // ---- 1. library window, west wall, the ground-floor window at z -4.5
    var libOut = Nav(new Vector3(westX + 0.9f, groundY, -4.5f)); var libIn = Nav(new Vector3(westX - 1.4f, 0f, -4.5f));
    Pass(root, "LibWindow_Out", "climb in through the library window (broken latch)", new Vector3(westX + 0.25f, 0.9f, -4.5f), new Vector3(0.5f, 1.4f, 1.3f), libIn, -90f, 1.4f, 2f);
    Pass(root, "LibWindow_In", "climb out of the library window", new Vector3(westX - 0.75f, 1.1f, -4.5f), new Vector3(0.5f, 1.4f, 1.3f), libOut, 90f, 1.0f, 2f);
    log += $"library out={libOut} in={libIn}\n";

    // ---- 2. coal hatch leaning on the back wall between the billiard windows (x 7.5 / 10.5)
    var hatch = new GameObject("CoalHatch"); hatch.transform.SetParent(root.transform, false);
    const float hx = 9f, curbH = 0.24f, curbD = 1.1f;
    float cz = backZ - curbD / 2f;                                                      // curb touches the wall face
    Box(hatch, "Curb", new Vector3(hx, groundY + curbH / 2f, cz), new Vector3(1.4f, curbH, curbD), Quaternion.identity, stone, true);
    var tilt = Quaternion.Euler(-24f, 0f, 0f);                                          // high end on the wall, low end in the garden
    float leafY = groundY + curbH + Mathf.Sin(24f * Mathf.Deg2Rad) * 0.525f + 0.03f;   // low edge rests on the curb
    for (int i = -1; i <= 1; i += 2) {
      Box(hatch, "Leaf", new Vector3(hx + i * 0.33f, leafY, cz), new Vector3(0.62f, 0.06f, 1.05f), tilt, wood, true);
      Box(hatch, "Strap", new Vector3(hx + i * 0.33f, leafY + 0.035f, cz), new Vector3(0.08f, 0.02f, 1.06f), tilt, iron, false); }
    Box(hatch, "Handle", new Vector3(hx, leafY + 0.03f - Mathf.Sin(24f * Mathf.Deg2Rad) * 0.3f, cz - 0.3f), new Vector3(0.3f, 0.04f, 0.04f), tilt, iron, false);
    var cellarOut = Nav(new Vector3(hx, groundY, backZ - 1.8f)); var cellarIn = Nav(new Vector3(hx, 0f, backZ + 1.2f));
    Pass(root, "Hatch_Out", "lift the coal hatch and crawl through the cellar", new Vector3(hx, groundY + 0.8f, backZ - 1.0f), new Vector3(1.6f, 1.6f, 1.4f), cellarIn, 0f, 2.2f, 3f);
    Pass(root, "Hatch_In", "crawl out through the coal cellar", new Vector3(hx, 1.0f, backZ + 0.6f), new Vector3(1.4f, 1.6f, 0.6f), cellarOut, 180f, 2.0f, 3f);
    log += $"hatch out={cellarOut} in={cellarIn}\n";

    // ---- 3. white trellis on the west wall between the windows at z -1.5 and -4.5, up to the guest bedroom
    var tr = new GameObject("Trellis"); tr.transform.SetParent(root.transform, false);
    const float tz = -3f, top = 5.2f; float px = westX + 0.03f;                         // 3 cm slats touching the wall
    for (int i = 0; i < 5; i++) Box(tr, "Post", new Vector3(px, (groundY + top) / 2f, tz - 0.5f + i * 0.25f), new Vector3(0.03f, top - groundY, 0.035f), Quaternion.identity, white, false);
    for (float y = groundY + 0.3f; y < top; y += 0.3f) Box(tr, "Rail", new Vector3(px + 0.03f, y, tz), new Vector3(0.03f, 0.03f, 1.1f), Quaternion.identity, white, false);
    var guestIn = Nav(new Vector3(westX - 1.4f, 3.96f, tz)); var foot = Nav(new Vector3(westX + 0.9f, groundY, tz));
    Pass(root, "Trellis_Up", "climb the trellis to the guest bedroom window", new Vector3(westX + 0.5f, 0.9f, tz), new Vector3(0.9f, 1.6f, 1.3f), guestIn, -90f, 2.6f, 3f);
    Pass(root, "Trellis_Down", "climb down the trellis", new Vector3(westX - 0.75f, 5.0f, -1.5f), new Vector3(0.6f, 1.4f, 1.3f), foot, 90f, 2.2f, 3f);
    log += $"trellis foot={foot} in={guestIn}\n";

    EditorSceneManager.MarkSceneDirty(root.scene); EditorSceneManager.SaveOpenScenes(); return log; }

  static void Box(GameObject parent, string n, Vector3 pos, Vector3 size, Quaternion rot, Material m, bool collider) {
    var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = n; g.transform.SetParent(parent.transform, false);
    g.transform.SetPositionAndRotation(pos, rot); g.transform.localScale = size; if (m) g.GetComponent<Renderer>().sharedMaterial = m;
    if (!collider) Object.DestroyImmediate(g.GetComponent<Collider>()); }

  static void Pass(GameObject root, string name, string text, Vector3 at, Vector3 size, Vector3 dest, float yaw, float secs, float noise) {
    var go = new GameObject(name); go.transform.SetParent(root.transform); go.transform.position = at;
    var bc = go.AddComponent<BoxCollider>(); bc.isTrigger = true; bc.size = size;
    var p = go.AddComponent<Passage>(); p.Text = text; p.Destination = dest; p.DestinationYaw = yaw; p.Seconds = secs; p.NoiseRadius = noise; }
}
