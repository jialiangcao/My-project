using UnityEngine;

namespace Game.Sounds
{
    /// <summary>The player's own volume choices, from 0 to 1. PlayerPrefs saves them on this computer between sessions.</summary>
    public static class SoundSettings
    {
        const string VolumeKey = "Volume", AmbienceKey = "AmbienceVolume";

        static float? ambience; // Read every frame, so keep it here instead of looking it up.

        /// <summary>Everything.</summary>
        public static float Volume
        {
            get => PlayerPrefs.GetFloat(VolumeKey, 0.8f);
            set
            {
                PlayerPrefs.SetFloat(VolumeKey, Mathf.Clamp01(value));
                Apply();
            }
        }

        /// <summary>The dungeon itself: wind, dripping and torches.</summary>
        public static float Ambience
        {
            get => ambience ??= PlayerPrefs.GetFloat(AmbienceKey, 1f);
            set
            {
                ambience = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(AmbienceKey, ambience.Value);
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Apply() => AudioListener.volume = Volume;
    }
}
