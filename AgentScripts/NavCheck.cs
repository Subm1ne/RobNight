// Written with Claude: bakes the mansion NavMesh (guard agent: r 0.35, h 1.8, step 0.3, slope 40) and checks that
// every room anchor, valuable display and garden patrol point is reachable on foot from the player's start.
using System.Linq; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.AI; using Unity.AI.Navigation;

public static class NavCheck
{
    public static string Run()
    {
        var so = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/NavMeshAreas.asset")[0]);
        var a = so.FindProperty("m_Settings").GetArrayElementAtIndex(0);
        a.FindPropertyRelative("agentRadius").floatValue = 0.35f; a.FindPropertyRelative("agentHeight").floatValue = 1.8f;
        a.FindPropertyRelative("agentClimb").floatValue = 0.3f; a.FindPropertyRelative("agentSlope").floatValue = 40f;
        so.ApplyModifiedPropertiesWithoutUndo();

        var go = GameObject.Find("NavMesh") ?? new GameObject("NavMesh");
        var s = go.GetComponent<NavMeshSurface>() ?? go.AddComponent<NavMeshSurface>();
        s.collectObjects = CollectObjects.All; s.useGeometry = NavMeshCollectGeometry.PhysicsColliders; s.agentTypeID = 0;
        s.BuildNavMesh();
        if (s.navMeshData && !AssetDatabase.Contains(s.navMeshData)) AssetDatabase.CreateAsset(s.navMeshData, "Assets/_Project/Scenes/SC_Mansion_NavMesh.asset");

        var start = GameObject.Find("Anchor_PlayerStart").transform.position;
        NavMesh.SamplePosition(start, out var sh, 2f, NavMesh.AllAreas);
        var targets = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)
            .Where(t => t.name.StartsWith("Anchor_Room_") || t.name.StartsWith("Valuable_Top_") || t.name.StartsWith("Patrol_Garden_")).ToArray();
        var path = new NavMeshPath(); var fails = new System.Collections.Generic.List<string>();
        foreach (var t in targets)
        {
            var p = t.position; if (t.name.StartsWith("Valuable_Top_")) p.y -= 1.0f;
            // a point counts as reached when the floor within 2.5 m of it (same storey) is reachable: anchors can sit under tables
            bool ok = false;
            for (int k = 0; k <= 16 && !ok; k++)
            {
                var q = k == 0 ? p : p + Quaternion.Euler(0, k * 45, 0) * Vector3.forward * (k <= 8 ? 1.3f : 2.5f);
                if (!NavMesh.SamplePosition(q, out var th, 0.8f, NavMesh.AllAreas) || Mathf.Abs(th.position.y - p.y) > 0.5f) continue;
                ok = NavMesh.CalculatePath(sh.position, th.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete;
            }
            if (!ok) fails.Add(t.name);
        }
        EditorSceneManager.MarkSceneDirty(go.scene); EditorSceneManager.SaveOpenScenes();
        return $"targets={targets.Length} unreachable={fails.Count} [{string.Join(", ", fails)}]";
    }
}
