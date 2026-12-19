// Written with Claude: wires the playable game into SC_Mansion (player, guards, cameras, valuables, escape, UI, menu camera).
// Re-runnable: removes what it created before.
using System.Linq; using UnityEditor; using UnityEditor.Animations; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.AI;
using UnityEngine.Rendering.Universal; using RobNight;

public static class SetupGame
{
    const string PH = "Assets/_Project/Art/Models/PolyHaven/";
    static Transform A(string n) => Object.FindObjectsByType<Transform>(FindObjectsInactive.Include).First(t => t.name == n);

    public static string Run()
    {
        var keepCam = Camera.main; if (keepCam) keepCam.transform.SetParent(null);    // the main camera lives under the player; keep it
        foreach (var n in new[] { "Game", "Player", "Guards", "Valuables", "Escape", "MenuCamera" }) { var o = GameObject.Find(n); if (o) Object.DestroyImmediate(o); }
        foreach (var sc in Object.FindObjectsByType<SecurityCamera>(FindObjectsInactive.Include)) Object.DestroyImmediate(sc);
        var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/M_WoodDark.mat");

        // ---------------- player
        var player = new GameObject("Player"); player.transform.position = A("Anchor_PlayerStart").position + Vector3.up * 0.05f;
        var cc = player.AddComponent<CharacterController>(); cc.height = 1.75f; cc.radius = 0.3f; cc.center = Vector3.up * 0.875f; cc.stepOffset = 0.35f; cc.slopeLimit = 50f; cc.skinWidth = 0.04f;
        var pc = player.AddComponent<PlayerController>();
        var pivot = new GameObject("CamPivot").transform; pivot.SetParent(player.transform, false); pivot.localPosition = Vector3.up * 1.62f; pc.CamPivot = pivot;
        var cam = keepCam; cam.transform.SetParent(pivot, false); cam.transform.localPosition = Vector3.zero; cam.transform.localRotation = Quaternion.identity;
        cam.fieldOfView = 72f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 400f;
        var interactor = player.AddComponent<PlayerInteractor>();

        // ---------------- menu camera
        var mc = new GameObject("MenuCamera"); var mcam = mc.AddComponent<Camera>(); mcam.CopyFrom(cam); mcam.fieldOfView = 50f;
        mc.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true; mc.AddComponent<AudioListener>(); mc.AddComponent<MenuCamera>();
        mc.transform.position = new Vector3(0, 11, 46); mc.transform.LookAt(new Vector3(0, 5, 0));

        // ---------------- game object: manager, AI service, UI
        var game = new GameObject("Game");
        var gm = game.AddComponent<GameManager>(); gm.Player = pc; gm.MenuCamera = mcam;
        var svc = game.AddComponent<BluffService>();
        var ui = game.AddComponent<GameUI>(); ui.Interactor = interactor;
        var bd = game.AddComponent<BluffDirector>(); bd.Service = svc; bd.UI = ui;

        // ---------------- guards
        var ctrl = GuardController();
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ithappy/Casino_Free/Prefabs/Ready_Characters/77_Security.prefab");
        var guards = new GameObject("Guards").transform;
        string[] ground = { "Hall", "Parlor", "Salon", "Library", "Billiard", "Service", "Kitchen", "Security", "Lounge", "Dining" };
        string[] upper = { "Gallery", "Corridor", "MasterBedroom", "Dressing", "GuestWest", "Trophy", "Study", "GuestEast", "Office", "ArtRoom" };
        Guard(prefab, ctrl, guards, "Harris", Enumerable.Range(0, 6).Select(i => A($"Patrol_Garden_{i:00}")).ToArray(), 1.6f);
        Guard(prefab, ctrl, guards, "Doyle", ground.Select(r => A("Anchor_Room_" + r)).ToArray(), 1.4f);
        Guard(prefab, ctrl, guards, "Whitlock", upper.Select(r => A("Anchor_Room_" + r)).ToArray(), 1.4f);

        // ---------------- security cameras on the Cam_* anchors
        var hall = A("Anchor_Room_Hall").position; int cams = 0;
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include).Where(t => t.name.StartsWith("Cam_")).ToArray())
        {
            var p = t.position; Vector3 look;
            if (t.name.StartsWith("Cam_Front")) look = p + new Vector3(0, 0, 10);
            else if (t.name.StartsWith("Cam_Back")) look = p + new Vector3(0, 0, -10);
            else if (t.name.StartsWith("Cam_Corridor")) look = new Vector3(0, p.y, p.z);
            else if (t.name.StartsWith("Cam_Service")) look = A("Anchor_Room_Service").position;
            else look = hall;
            var d = look - p; var sc = t.gameObject.AddComponent<SecurityCamera>(); sc.BaseYaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            if (t.name.StartsWith("Cam_Hall")) { sc.Range = 16f; sc.Tilt = 38f; }
            cams++;
        }

        // ---------------- valuables
        var vroot = new GameObject("Valuables").transform;
        var specs = new (string name, int value, string model, float fit, bool inCase)[] {
            ("Golden Goblets", 38000, "brass_goblets", 0.34f, true), ("Ming Vase", 120000, "antique_ceramic_vase_01", 0.42f, true),
            ("Ivory Chess Set", 54000, "chess_set", 0.42f, true), ("Marble Bust of Lord Ashcombe", 85000, "marble_bust_01", 0.5f, false),
            ("Jewellery Chest", 210000, "treasure_chest", 0.4f, true), ("Antique Mantel Clock", 46000, "mantel_clock_01", 0.38f, false),
            ("Bronze Horse", 98000, "horse_statue_01", 0.42f, true), ("Gilded Vase", 64000, "brass_vase_02", 0.38f, true) };
        for (int i = 0; i < specs.Length; i++)
        {
            var s = specs[i]; var top = A($"Valuable_Top_{i + 1:00}");
            var v = new GameObject($"Valuable_{i + 1:00}_{s.model}"); v.transform.SetParent(vroot); v.transform.position = top.position;
            var val = v.AddComponent<Valuable>(); val.DisplayName = s.name; val.Value = s.value; val.InCase = s.inCase;
            var m = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{PH}{s.model}/{s.model}_1k.gltf"), v.transform);
            var b = Bounds(m); float k = s.fit / Mathf.Max(b.size.x, b.size.y, b.size.z); m.transform.localScale *= k;
            b = Bounds(m); m.transform.position += new Vector3(top.position.x - b.center.x, top.position.y + 0.01f - b.min.y, top.position.z - b.center.z);
            m.transform.Rotate(0, 180f + i * 23f, 0, Space.World);
            b = Bounds(m); var box = v.AddComponent<BoxCollider>(); box.isTrigger = true;
            box.center = v.transform.InverseTransformPoint(b.center); box.size = b.size + Vector3.one * 0.25f;
        }

        // ---------------- escape point: ladder against the back garden wall
        var wall = A("Anchor_WallClimb").position;
        var esc = new GameObject("Escape"); esc.transform.position = wall; esc.AddComponent<EscapePoint>();
        var ebox = esc.AddComponent<BoxCollider>(); ebox.isTrigger = true; ebox.center = new Vector3(0, 1.2f, 0); ebox.size = new Vector3(2.2f, 2.4f, 1.6f);
        var ladder = new GameObject("Ladder").transform; ladder.SetParent(esc.transform, false); ladder.localPosition = new Vector3(0, 0, 0.62f); ladder.localRotation = Quaternion.Euler(-14f, 0, 0);
        for (int sx = -1; sx <= 1; sx += 2) Bar(ladder, mat, new Vector3(sx * 0.24f, 1.35f, 0), new Vector3(0.06f, 2.7f, 0.06f));
        for (int r = 0; r < 8; r++) Bar(ladder, mat, new Vector3(0, 0.25f + r * 0.33f, 0), new Vector3(0.5f, 0.04f, 0.04f));

        EditorSceneManager.MarkSceneDirty(game.scene); EditorSceneManager.SaveOpenScenes();
        return $"guards=3 cams={cams} valuables={specs.Length}";
    }

    static void Bar(Transform parent, Material m, Vector3 pos, Vector3 size)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube); Object.DestroyImmediate(g.GetComponent<Collider>());
        g.transform.SetParent(parent, false); g.transform.localPosition = pos; g.transform.localScale = size; g.GetComponent<Renderer>().sharedMaterial = m;
    }

    static Bounds Bounds(GameObject g) { var rs = g.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b; }

    static void Guard(GameObject prefab, RuntimeAnimatorController ctrl, Transform parent, string name, Transform[] route, float walk)
    {
        var g = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent); g.name = "Guard_" + name;
        g.transform.position = route[0].position;
        foreach (var c in g.GetComponents<Collider>()) Object.DestroyImmediate(c);
        var cap = g.AddComponent<CapsuleCollider>(); cap.center = Vector3.up * 0.9f; cap.height = 1.8f; cap.radius = 0.3f;
        var an = g.GetComponent<Animator>(); an.runtimeAnimatorController = ctrl; an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
        var ag = g.AddComponent<NavMeshAgent>(); ag.radius = 0.35f; ag.height = 1.8f; ag.speed = walk; ag.angularSpeed = 420f; ag.acceleration = 10f; ag.stoppingDistance = 0.3f; ag.autoBraking = true;
        var ai = g.AddComponent<GuardAI>(); ai.GuardName = name; ai.Route = route; ai.WalkSpeed = walk;
    }

    static RuntimeAnimatorController GuardController()
    {
        const string path = "Assets/_Project/Animation/AC_Guard.controller";
        System.IO.Directory.CreateDirectory("Assets/_Project/Animation");
        AssetDatabase.DeleteAsset(path);
        var c = AnimatorController.CreateAnimatorControllerAtPath(path);
        c.AddParameter("Speed", AnimatorControllerParameterType.Float);
        var dir = "Assets/ithappy/Apocalypse_Free/Animations/Adult_Animations/";
        var idle = AssetDatabase.LoadAssetAtPath<AnimationClip>(dir + "AC_Adult_Idle_Relaxed.anim");
        var walk = AssetDatabase.LoadAssetAtPath<AnimationClip>(dir + "AC_Adult_Walk_Forward.anim");
        var run = AssetDatabase.LoadAssetAtPath<AnimationClip>(dir + "AC_Adult_Run_Forward.anim");
        c.CreateBlendTreeInController("Locomotion", out var tree, 0);
        tree.blendParameter = "Speed"; tree.useAutomaticThresholds = false;
        tree.AddChild(idle, 0f); tree.AddChild(walk, 1.4f); tree.AddChild(run, 4.4f);
        AssetDatabase.SaveAssets();
        return c;
    }
}
