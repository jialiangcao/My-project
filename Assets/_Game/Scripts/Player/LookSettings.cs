using UnityEngine;

namespace Game.Player
{
    /// <summary>The player's own mouse sensitivity. PlayerPrefs saves it on this computer between sessions.</summary>
    public static class LookSettings
    {
        public const float Slowest = 0.1f, Fastest = 5f;
        const string Key = "MouseSensitivity";

        static float? sensitivity; // Read every frame, so keep it here instead of looking it up.

        /// <summary>Multiplies how far the mouse turns you. 1 is the game's own speed.</summary>
        public static float Sensitivity
        {
            get => sensitivity ??= Mathf.Clamp(PlayerPrefs.GetFloat(Key, 1f), Slowest, Fastest);
            set
            {
                sensitivity = Mathf.Clamp(value, Slowest, Fastest);
                PlayerPrefs.SetFloat(Key, sensitivity.Value);
            }
        }
    }
}
