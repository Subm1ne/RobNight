// AI-assisted: written with Claude (Anthropic) for Castamere Games, Dec 2026. Reviewed and play-tested in Unity.
// Game flow for Rob Night: main menu (cinematic camera over the mansion) -> heist -> end screen -> menu / quit.
using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RobNight
{
    public enum GameState { Menu, Playing, Paused, Bluff, Ended }
    public enum EndReason { Escaped, Caught, Dawn }

    public class GameManager : MonoBehaviour
    {
        public static GameManager I { get; private set; }
        static bool skipMenuOnLoad;

        [Header("Rules")]
        public int Quota = 5;
        public float NightSeconds = 540f;          // 9 real minutes = 23:00 -> 05:00 in game
        public float AlarmSeconds = 25f;

        [Header("Scene")]
        public PlayerController Player;
        public Camera MenuCamera;

        public GameState State { get; private set; } = GameState.Menu;
        public EndReason Reason { get; private set; }
        public float TimeLeft { get; private set; }
        public float Elapsed { get; private set; }
        public int Stolen { get; private set; }
        public int LootValue { get; private set; }
        public int TotalValuables { get; set; }
        public int BluffsWon { get; set; }
        public int BluffsLost { get; set; }
        public int GuardsDown { get; set; }
        public bool Alarm => Time.time < alarmUntil;
        public float AlarmLeft => Mathf.Max(0f, alarmUntil - Time.time);
        public string CaughtBy { get; private set; }
        public float RunStartTime { get; private set; }
        /// <summary>After a bluff that worked, no guard or camera reacts to the thief until this time (15 s of peace).</summary>
        public float GraceUntil { get; set; }
        public bool InGrace => Time.time < GraceUntil;

        public event Action<GameState> StateChanged;
        public event Action<string> Toast;
        float alarmUntil = -1f;

        void Awake()
        {
            I = this;
            Time.timeScale = 1f;
            // text, numbers and case-insensitive matching must not depend on the player's OS language (Turkish dotless i)
            System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
            System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        }

        void Start()
        {
            GameSettings.Apply();
            TotalValuables = FindObjectsByType<Valuable>().Length;
            if (skipMenuOnLoad) { skipMenuOnLoad = false; StartRun(); }
            else EnterMenu();
        }

        void Update()
        {
            if (State != GameState.Playing) return;
            TimeLeft -= Time.deltaTime; Elapsed += Time.deltaTime;
            if (TimeLeft <= 0f) End(EndReason.Dawn);
        }

        /// <summary>In-game clock: 23:00 at the start of the night, 05:00 at dawn.</summary>
        public string Clock
        {
            get
            {
                float t = 1f - Mathf.Clamp01(TimeLeft / NightSeconds);
                int minutes = Mathf.FloorToInt(23 * 60 + t * 6 * 60) % (24 * 60);
                return $"{minutes / 60:00}:{minutes % 60:00}";
            }
        }

        void SetState(GameState s)
        {
            State = s;
            Time.timeScale = s == GameState.Paused || s == GameState.Bluff ? 0f : 1f;
            bool play = s == GameState.Playing;
            Cursor.lockState = play ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !play;
            AudioListener.pause = s == GameState.Paused;
            StateChanged?.Invoke(s);
        }

        public void EnterMenu()
        {
            Player.gameObject.SetActive(false);
            MenuCamera.gameObject.SetActive(true);
            SetState(GameState.Menu);
        }

        public void StartRun()
        {
            MenuCamera.gameObject.SetActive(false);
            Player.gameObject.SetActive(true);
            var cc = Player.GetComponent<CharacterController>(); if (cc && !cc.enabled) cc.enabled = true;   // a disabled controller would freeze the thief in place
            TimeLeft = NightSeconds; Elapsed = 0f; RunStartTime = Time.time; GraceUntil = 0f;
            SetState(GameState.Playing);
        }

        int pauseFrame = -1;
        public void TogglePause()
        {
            // the player and the pause menu both read Esc; only the first call in a frame counts, or the second undoes the first
            if (pauseFrame == Time.frameCount) return; pauseFrame = Time.frameCount;
            if (State == GameState.Playing) SetState(GameState.Paused);
            else if (State == GameState.Paused) SetState(GameState.Playing);
        }

        public void BeginBluff() { if (State == GameState.Playing) SetState(GameState.Bluff); }
        public void EndBluff() { if (State == GameState.Bluff) SetState(GameState.Playing); }

        public void AddLoot(Valuable v)
        {
            Stolen++; LootValue += v.Value;
            Toast?.Invoke($"+ {v.DisplayName}   ${v.Value:N0}");
            if (Stolen == Quota) Toast?.Invoke("Enough loot. Climb back over the garden wall to escape.");
        }

        public void RaiseAlarm(Vector3 at)
        {
            bool fresh = !Alarm;
            alarmUntil = Time.time + AlarmSeconds;
            foreach (var g in GuardAI.All) g.Alert(at);
            if (fresh) Toast?.Invoke($"ALARM! Guards are on their way. Hide until it dies down ({AlarmSeconds:0} s).");
        }

        public void Caught(GuardAI by)
        {
            if (State != GameState.Playing) return;
            CaughtBy = by ? by.GuardName : "a guard";
            End(EndReason.Caught);
        }

        public void End(EndReason reason)
        {
            if (State == GameState.Ended) return;
            Reason = reason;
            SetState(GameState.Ended);
        }

        public void Restart() { skipMenuOnLoad = true; Reload(); }
        public void BackToMenu() { skipMenuOnLoad = false; Reload(); }
        static void Reload() { Time.timeScale = 1f; SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); }

        public void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public void Say(string text) => Toast?.Invoke(text);
    }

    /// <summary>Footsteps and other sounds the guards can hear.</summary>
    public static class Noise
    {
        public static event Action<Vector3, float> Emitted;
        public static void Emit(Vector3 position, float radius) => Emitted?.Invoke(position, radius);
    }
}
