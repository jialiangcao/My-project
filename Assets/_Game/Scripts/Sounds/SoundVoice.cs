using System.Collections.Generic;
using UnityEngine;

namespace Game.Sounds
{
    /// <summary>
    /// Something that is making a sound right now. Made and reused by SoundCue, so there is nothing to
    /// place in the scene. Walls between it and you make it duller and quieter.
    /// </summary>
    [RequireComponent(typeof(AudioSource), typeof(AudioLowPassFilter))]
    public class SoundVoice : MonoBehaviour
    {
        const float FadeTime = 0.15f;
        const float WallCheckEvery = 0.1f;
        const float WallVolume = 0.6f;
        const float ClearHz = 22000f, WallHz = 1500f;
        const int MapLayers = 1; // Layer 0.

        static readonly Stack<SoundVoice> spare = new();
        static AudioListener ears;

        AudioSource source;
        AudioLowPassFilter muffler;
        SoundCue cue;
        Transform follow;
        bool isFollowing, isHeld, isStopping;
        float loudness, fade, openness, wantedOpenness, nextWallCheck;

        /// <summary>Where you hear from, or null in the moment between two cameras.</summary>
        public static Vector3? Ears
        {
            get
            {
                if (ears == null || !ears.isActiveAndEnabled) ears = FindAnyObjectByType<AudioListener>();
                return ears != null ? ears.transform.position : null;
            }
        }

        internal static SoundVoice Get()
        {
            while (spare.Count > 0)
            {
                SoundVoice voice = spare.Pop();
                if (voice == null) continue; // Left over from an earlier play session.
                voice.gameObject.SetActive(true);
                return voice;
            }
            var made = new GameObject("Sound", typeof(AudioSource), typeof(AudioLowPassFilter)).AddComponent<SoundVoice>();
            DontDestroyOnLoad(made.gameObject);
            return made;
        }

        void Awake()
        {
            source = GetComponent<AudioSource>();
            source.playOnAwake = false;
            source.dopplerLevel = 0f;
            source.rolloffMode = AudioRolloffMode.Custom;
            muffler = GetComponent<AudioLowPassFilter>();
        }

        internal void Begin(SoundCue what, Vector3 position, Transform source, bool held, float volume)
        {
            cue = what;
            follow = source;
            isFollowing = source != null;
            isHeld = held;
            isStopping = false;
            loudness = volume;
            fade = 1f;
            transform.position = position;

            AudioSource audio = this.source;
            audio.clip = cue.RandomClip;
            audio.pitch = cue.RandomPitch;
            audio.loop = held && cue.Loops;
            audio.spatialBlend = cue.IsFlat ? 0f : 1f;
            audio.reverbZoneMix = cue.IsFlat ? 0f : 1f;
            audio.maxDistance = cue.Range;
            audio.SetCustomCurve(AudioSourceCurveType.CustomRolloff, cue.Falloff);
            // Otherwise all torches would crackle at the same moment.
            audio.timeSamples = audio.loop ? Random.Range(0, audio.clip.samples) : 0;

            CheckWalls();
            openness = wantedOpenness;
            Refresh();
            audio.Play();
        }

        /// <summary>Fades out quickly. After this it belongs to someone else, so forget it.</summary>
        public void Stop() => isStopping = true;

        void Update()
        {
            if (isFollowing && follow != null) transform.position = follow.position;
            else if (isFollowing && isHeld) isStopping = true; // What made the sound is gone.

            if (Time.unscaledTime >= nextWallCheck) CheckWalls();
            openness = Mathf.MoveTowards(openness, wantedOpenness, Time.unscaledDeltaTime * 6f);
            if (isStopping) fade -= Time.unscaledDeltaTime / FadeTime;
            Refresh();

            bool isDone = isHeld ? isStopping && fade <= 0f : !source.isPlaying && !AudioListener.pause;
            if (!isDone) return;
            source.Stop();
            source.clip = null;
            follow = null;
            gameObject.SetActive(false);
            spare.Push(this);
        }

        void Refresh()
        {
            source.volume = cue.Volume * loudness * Mathf.Clamp01(fade) * Mathf.Lerp(WallVolume, 1f, openness);
            muffler.enabled = openness < 1f;
            muffler.cutoffFrequency = WallHz * Mathf.Pow(ClearHz / WallHz, openness);
        }

        void CheckWalls()
        {
            nextWallCheck = Time.unscaledTime + WallCheckEvery;
            wantedOpenness = 1f;
            if (cue.IsFlat || Ears is not Vector3 listener) return;

            // Stop short of the sound, which may be on a wall or floor itself.
            Vector3 toSound = transform.position - listener;
            float distance = toSound.magnitude - 0.4f;
            if (distance <= 0.5f || distance > cue.Range) return;
            if (Physics.Raycast(listener, toSound, distance, MapLayers, QueryTriggerInteraction.Ignore)) wantedOpenness = 0f;
        }
    }
}
