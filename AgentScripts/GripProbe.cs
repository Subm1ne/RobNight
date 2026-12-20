// Written with Claude: moves the right-hand grip point and reports where the knuckle ends up, to see the arms follow it.
using System.Threading.Tasks; using UnityEngine; using RobNight;
public static class GripProbe {
  public static async Task<string> Run(float x, float y, float z) {
    var vb = Object.FindAnyObjectByType<ViewBody>(); var an = vb.GetComponent<Animator>();
    vb.GripR.localPosition = new Vector3(x, y, z); for (int i = 0; i < 10; i++) await Task.Yield();
    var k = an.GetBoneTransform(HumanBodyBones.RightMiddleProximal).position; var cam = Camera.main.transform;
    return $"frame={Time.frameCount} grip={cam.InverseTransformPoint(vb.GripR.position):F3} knuckle={cam.InverseTransformPoint(k):F3} vbEnabled={vb.enabled} body={cam.InverseTransformPoint(vb.transform.position):F3}"; } }
