// Written with Claude: adds AudioDirector + JuiceFX to the Game object and assigns the imported clips by file name.
using System.Linq; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using RobNight;
public static class AudioWire {
  static AudioClip C(string name) {
    var g = AssetDatabase.FindAssets(name + " t:AudioClip").Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(p => System.IO.Path.GetFileNameWithoutExtension(p) == name);
    if (g == null) { missing += name + ", "; return null; }
    var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(g);
    var imp = (AudioImporter)AssetImporter.GetAtPath(g); var s = imp.defaultSampleSettings;
    bool longClip = clip.length > 8f;
    s.loadType = longClip ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad; s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = 0.7f;
    imp.defaultSampleSettings = s; imp.forceToMono = !longClip; imp.SaveAndReimport();
    return clip; }
  static string missing = "";
  public static string Run() {
    missing = "";
    var game = GameObject.Find("Game");
    var a = game.GetComponent<AudioDirector>() ?? game.AddComponent<AudioDirector>();
    if (!game.GetComponent<JuiceFX>()) game.AddComponent<JuiceFX>();
    a.StepWood = new[] { C("Footstep_Wood_15"), C("Footstep_Wood_13"), C("Footstep_Wood_5"), C("Footstep_Wood_4") }.Where(x => x).ToArray();
    a.StepStone = new[] { C("S_Stone_Mono_8"), C("S_Stone_Mono_6"), C("S_Stone_Mono_17"), C("S_Stone_Mono_1") }.Where(x => x).ToArray();
    a.StepCarpet = new[] { C("Footstep_Soft_Surface_01"), C("Footstep_Soft_Surface_02"), C("Footstep_Soft_Surface_03"), C("Footstep_Soft_Surface_06") }.Where(x => x).ToArray();
    a.StepGrass = new[] { C("Footstep_Grass_1"), C("Footstep_Grass_2"), C("Footstep_Grass_12"), C("Footstep_Grass_6") }.Where(x => x).ToArray();
    a.NightOutside = C("Ambience_Night_Wildlife_03_LOOP"); a.ClockTick = C("Clock_Ticking-002");
    a.MusicCalm = C("Tension Part 1 Loop"); a.MusicTension = C("Stealth Part 1 Loop"); a.MusicChase = C("WAV_LIGHT_TENSION_LOOP_Run_for_Your_Life");
    a.MusicMenu = C("Evan Moxie Kitchener - Atmospheric Horror Music - 15. The Hunt"); a.Heartbeat = C("AMBIENCE_HEARTBEAT_LOOP"); a.AlarmLoop = C("Alarm-002_LOOP");
    a.Pistol = C("GUNSupr_Silenced Pistol Fire Short_01"); a.Lockpick1 = C("Lockpick 1"); a.Lockpick2 = C("Lockpick 3"); a.DoorOpen = C("Drs_Wood_Door_Open_01");
    a.GlassBreak = C("cs-d_glass_crash_designed_037"); a.Pickup = C("Wood Item Pickup"); a.BodyFall = C("Foley_BodyFall_001"); a.Cabinet = C("Drs_Kitchen_Cabinet_Open_01");
    a.Climb = C("Drs_Table_Open_01"); a.UiClick = C("SFX_UI_Click_Organic_Crispy_Thick_Generic_1"); a.StingSpotted = C("Stinger_Shock Hit"); a.StingNotice = C("2021_NMS_NoirStinger_Large_1_SF");
    EditorUtility.SetDirty(a); EditorSceneManager.MarkSceneDirty(game.scene); EditorSceneManager.SaveScene(game.scene);
    return "missing: " + missing; } }
