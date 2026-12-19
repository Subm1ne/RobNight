// Written with Claude: screenshots of every UI screen for a visual check.
using System.Threading.Tasks; using UnityEngine; using RobNight;
public static class UiShots {
  static async Task Shot(string n) { await Task.Delay(700); ScreenCapture.CaptureScreenshot(".superpowers/shots/ui_" + n + ".png"); await Task.Delay(400); }
  static Transform Find(string path) { var c = GameObject.Find("Game").GetComponentInChildren<Canvas>(true).transform; return c.Find(path); }
  public static async Task<string> Run() {
    var ui = Object.FindAnyObjectByType<GameUI>();
    await Shot("menu");
    Find("Menu/Main").gameObject.SetActive(false); Find("Settings").gameObject.SetActive(true); await Shot("settings");
    Find("Settings").gameObject.SetActive(false); Find("Menu/How to play").gameObject.SetActive(true); await Shot("howto");
    Find("Menu/How to play").gameObject.SetActive(false); Find("Menu/Credits").gameObject.SetActive(true); await Shot("credits");
    Find("Menu/Credits").gameObject.SetActive(false);
    GameManager.I.StartRun(); await Task.Delay(2500); await Shot("hud");
    GameManager.I.TogglePause(); await Shot("pause"); GameManager.I.TogglePause();
    ui.ShowBluffPrompt("Doyle", "Who's there?!"); await Shot("bluff"); ui.HideBluff();
    return "ok"; } }
