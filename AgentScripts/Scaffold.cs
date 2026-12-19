using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;
AssetDatabase.Refresh();
var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
EditorSceneManager.SaveScene(scene, "Assets/_Project/Scenes/SC_Mansion.unity");
EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/_Project/Scenes/SC_Mansion.unity", true) };
foreach (var p in new[]{"Assets/Scenes","Assets/TutorialInfo","Assets/Readme.asset"}) AssetDatabase.MoveAssetToTrash(p);
return "ok " + EditorSceneManager.GetActiveScene().path;
