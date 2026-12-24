using UnityEngine;

namespace Game.Perception
{
    /// <summary>
    /// The player's own choice to tone down flashing and distortion, for motion sickness and
    /// photosensitivity. PlayerPrefs saves it on this computer between sessions.
    /// </summary>
    public static class ComfortSettings
    {
        const string Key = "ReduceEffects";

        public static bool ReduceEffects
        {
            get => PlayerPrefs.GetInt(Key, 0) == 1;
            set
            {
                PlayerPrefs.SetInt(Key, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }
    }
}
