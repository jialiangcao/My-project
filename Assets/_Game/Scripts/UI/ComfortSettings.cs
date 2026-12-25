using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// The player's own choice to tone down flashing, for photosensitivity. PlayerPrefs saves it on
    /// this computer between sessions.
    /// </summary>
    public static class ComfortSettings
    {
        const string Key = "ReduceEffects";
        const float ReducedStrength = 0.2f;

        public static bool ReduceEffects
        {
            get => PlayerPrefs.GetInt(Key, 0) == 1;
            set
            {
                PlayerPrefs.SetInt(Key, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        /// <summary>How strong flashes should be: 1, or less if the player asked to reduce them.</summary>
        public static float FlashStrength => ReduceEffects ? ReducedStrength : 1f;
    }
}
