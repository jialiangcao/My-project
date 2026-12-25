using Game.Sounds;
using Game.UI;
using UnityEngine;

namespace Game.Visuals
{
    /// <summary>
    /// A prefab that plays once and removes itself: impacts, explosions, bursts. It can also flash a
    /// light, shake nearby cameras and leave a mark. Call Spawn on the prefab.
    /// </summary>
    public class OneShotEffect : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] float lifetime = 2f;
        [Tooltip("Optional. Fades out over Flash Time.")]
        [SerializeField] Light flash;
        [SerializeField, Min(0.01f)] float flashTime = 0.25f;
        [Tooltip("How hard it shakes the camera up close. 0 is not at all.")]
        [SerializeField, Range(0f, 1f)] float shake;
        [SerializeField, Min(1f)] float shakeRange = 14f;
        [Tooltip("Optional. Left on the surface, which is behind the effect.")]
        [SerializeField] Material mark;
        [SerializeField, Min(0f)] float markSize = 0.2f;
        [SerializeField, Min(0f)] float markSeconds = 20f;

        [Tooltip("Optional.")]
        [SerializeField] SoundCue sound;

        float brightness, age;

        /// <summary>Rotation: forward points away from the surface it happens on.</summary>
        public OneShotEffect Spawn(Vector3 position, Quaternion rotation, float size = 1f, Color? tint = null)
        {
            OneShotEffect effect = Instantiate(this, position, rotation);
            effect.Begin(size, tint);
            return effect;
        }

        void Begin(float size, Color? tint)
        {
            transform.localScale *= size;
            if (tint is Color color)
            {
                foreach (ParticleSystem system in GetComponentsInChildren<ParticleSystem>())
                {
                    ParticleSystem.MainModule main = system.main;
                    main.startColor = color;
                }
                if (flash != null) flash.color = color;
            }
            if (flash != null) brightness = flash.intensity * ComfortSettings.FlashStrength;
            if (sound != null) sound.Play(transform.position);
            if (shake > 0f) CameraShake.At(transform.position, shake, shakeRange);
            if (mark != null) SurfaceMark.Place(mark, transform.position, transform.forward, markSize * size, markSeconds);
            Fade();
        }

        void Update()
        {
            age += Time.deltaTime;
            Fade();
            if (age > lifetime) Destroy(gameObject);
        }

        void Fade()
        {
            if (flash != null) flash.intensity = brightness * Mathf.Clamp01(1f - age / flashTime);
        }
    }
}
