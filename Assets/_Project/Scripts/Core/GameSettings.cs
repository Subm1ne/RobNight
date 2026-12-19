// AI-assisted: written with Claude (Anthropic) for Castamere Games, Dec 2026. Reviewed and play-tested in Unity.
// Player-facing settings kept in PlayerPrefs. Difficulty scales how fast guards and cameras notice the thief.
using UnityEngine;

namespace RobNight
{
    public enum Difficulty { Easy, Normal, Hard }

    public static class GameSettings
    {
        public static Difficulty Difficulty
        {
            get => (Difficulty)PlayerPrefs.GetInt("rn.difficulty", (int)Difficulty.Normal);
            set { PlayerPrefs.SetInt("rn.difficulty", (int)value); PlayerPrefs.Save(); }
        }

        public static float MouseScale
        {
            get => PlayerPrefs.GetFloat("rn.mouse", 1f);
            set { PlayerPrefs.SetFloat("rn.mouse", value); PlayerPrefs.Save(); }
        }

        /// <summary>Multiplies guard view distance.</summary>
        public static float SightScale => Difficulty switch { Difficulty.Easy => 0.8f, Difficulty.Hard => 1.15f, _ => 1f };
        /// <summary>Multiplies how fast suspicion and camera detection build up.</summary>
        public static float AwarenessScale => Difficulty switch { Difficulty.Easy => 0.6f, Difficulty.Hard => 1.35f, _ => 1f };
    }
}
