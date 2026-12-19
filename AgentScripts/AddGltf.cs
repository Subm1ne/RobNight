using UnityEditor.PackageManager;
var req = Client.Add("com.unity.cloud.gltfast");
await Wait.Until(() => req.IsCompleted, 280);
return req.Status == StatusCode.Success ? "ok " + req.Result.version : "fail " + req.Error?.message;
