// Written with Claude: hovers every menu button in and out several times and checks the text returns home.
using System.Linq; using System.Threading.Tasks; using UnityEngine; using RobNight;
public static class HoverTest {
  public static async Task<string> Run() {
    GameManager.I.BackToMenu(); await Task.Delay(800);
    var fx = Object.FindObjectsByType<HoverFx>().ToArray(); float worst = 0; float peak = 0;
    for (int k = 0; k < 3; k++) {
      foreach (var f in fx) f.OnPointerEnter(null); await Task.Delay(300);
      foreach (var f in fx) peak = Mathf.Max(peak, ((RectTransform)f.transform.GetChild(0)).anchoredPosition.x);
      foreach (var f in fx) f.OnPointerExit(null); await Task.Delay(300); }
    foreach (var f in fx) { var h = f.transform.GetChild(0) as RectTransform; if (h) worst = Mathf.Max(worst, Mathf.Abs(h.anchoredPosition.x)); }
    ScreenCapture.CaptureScreenshot(".superpowers/shots/hover.png"); await Task.Delay(300);
    return $"buttons={fx.Length} hoverPeak={peak:F1} afterExitMaxOffset={worst:F2}"; } }
