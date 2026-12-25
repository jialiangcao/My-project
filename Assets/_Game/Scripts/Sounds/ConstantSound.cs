using UnityEngine;

namespace Game.Sounds
{
    /// <summary>A sound that never stops, such as a torch or the dungeon itself.</summary>
    public class ConstantSound : MonoBehaviour
    {
        [SerializeField] SoundCue sound;

        SoundVoice voice;

        void OnEnable() => voice = sound.Hold(transform);

        void OnDisable()
        {
            if (voice != null) voice.Stop();
            voice = null;
        }
    }
}
