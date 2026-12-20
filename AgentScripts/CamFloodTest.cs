// Written with Claude: the front camera's floodlight turns with the sweep and dies when the camera is shot.
using System.Linq; using System.Threading.Tasks; using UnityEngine; using RobNight;
public static class CamFloodTest {
  public static async Task<string> Run() {
    var c = Object.FindObjectsByType<SecurityCamera>().First(x => x.name == "Cam_Front_W");
    var f = c.GetComponentsInChildren<Light>().First(l => l.name.StartsWith("Light_Flood"));
    var a = f.transform.forward; for (float t = 0; t < 1.5f; t += Time.deltaTime) await Task.Yield();
    string s = $"flood moved {Vector3.Angle(a, f.transform.forward):F1} deg, matches cam={Vector3.Angle(f.transform.forward, c.transform.forward) < 0.5f}\n";
    c.Break(); for (float t = 0; t < 2f; t += Time.deltaTime) await Task.Yield();
    return s + $"after break: flood on={f.enabled} cone on={c.GetComponentsInChildren<Light>().First(l => l.name == "Cone").enabled}"; } }
