using UnityEngine;

namespace Game.Sounds
{
    /// <summary>
    /// One sound in the game, such as "footstep": the recordings to pick from, how loud, and how far
    /// it carries. To add one: right-click in Data/Sounds, Create > Game > Sound.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Sound")]
    public class SoundCue : ScriptableObject
    {
        [Tooltip("One is picked at random each time.")]
        [SerializeField] AudioClip[] clips;
        [SerializeField, Range(0f, 1f)] float volume = 0.7f;
        [Tooltip("How much higher or lower it can randomly be, so repeats don't sound identical.")]
        [SerializeField, Range(0f, 0.3f)] float pitchSpread = 0.05f;
        [Tooltip("Only matters for sounds that something holds on to, such as a storm.")]
        [SerializeField] bool loops;

        [Header("Distance")]
        [Tooltip("Heard the same everywhere, for menus and things only you should hear.")]
        [SerializeField] bool isFlat;
        [Tooltip("Metres. Full volume up to here.")]
        [SerializeField, Min(0.1f)] float near = 2f;
        [Tooltip("Metres. Silent from here on.")]
        [SerializeField, Min(1f)] float range = 25f;
        [Tooltip("Follows the Ambience setting as well as the main volume.")]
        [SerializeField] bool isAmbience;

        AnimationCurve falloff;

        public AudioClip RandomClip => clips[Random.Range(0, clips.Length)];
        public float RandomPitch => 1f + Random.Range(-pitchSpread, pitchSpread);
        public float Volume => volume * (isAmbience ? SoundSettings.Ambience : 1f);
        public bool Loops => loops;
        public bool IsFlat => isFlat;
        public float Range => range;
        public AnimationCurve Falloff => falloff ??= MakeFalloff();

        void OnValidate() => falloff = null;

        public void Play(Vector3 position, float loudness = 1f) => SoundVoice.Get().Begin(this, position, null, false, loudness);

        /// <summary>Plays once and moves along with something.</summary>
        public void PlayOn(Transform source) => SoundVoice.Get().Begin(this, source.position, source, false, 1f);

        /// <summary>For flat sounds, which have no place.</summary>
        public void Play() => Play(Vector3.zero);

        /// <summary>Plays until you call Stop on the result, which you must do exactly once.</summary>
        public SoundVoice Hold(Transform source)
        {
            SoundVoice voice = SoundVoice.Get();
            voice.Begin(this, source.position, source, true, 1f);
            return voice;
        }

        /// <summary>Volume against distance, where 1 is Range. Drops fast at first, as real sound does, but does reach zero.</summary>
        AnimationCurve MakeFalloff()
        {
            const int points = 16;
            float start = Mathf.Min(near / range, 0.95f);
            var curve = new AnimationCurve(new Keyframe(0f, 1f));
            for (int i = 0; i <= points; i++)
            {
                float along = i / (float)points;
                float distance = Mathf.Lerp(start, 1f, along * along); // More points up close, where it bends most.
                curve.AddKey(new Keyframe(distance, Mathf.Pow(start / distance, 0.7f) * (1f - along * along)));
            }
            for (int i = 0; i < curve.length; i++) curve.SmoothTangents(i, 0f);
            return curve;
        }
    }
}
