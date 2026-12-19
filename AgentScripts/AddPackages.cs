using UnityEditor.PackageManager;
var req = Client.AddAndRemove(new[] {
  "com.unity.probuilder", "com.unity.ai.navigation", "com.unity.cinemachine",
  "com.unity.recorder", "com.unity.formats.fbx", "com.unity.timeline" }, null);
await Wait.Until(() => req.IsCompleted);
if (req.Status == StatusCode.Failure) return "FAIL: " + req.Error.message;
return string.Join(", ", System.Linq.Enumerable.Select(req.Result, p => p.name + "@" + p.version));
