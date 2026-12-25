using Game.UI;
using UnityEngine;

namespace Game.Visuals
{
    /// <summary>
    /// Makes a light waver like a fire, or marks it as a short flash. Both are toned down when the
    /// player turned on "Reduce flashing".
    /// </summary>
    [RequireComponent(typeof(Light))]
    public class LiveLight : MonoBehaviour
    {
        [Tooltip("0 is steady. 0.25 varies the brightness by a quarter.")]
        [SerializeField, Range(0f, 1f)] float flicker = 0.25f;
        [SerializeField, Min(0f)] float speed = 5f;
        [Tooltip("For muzzle flashes and the like: the whole light gets weaker, not just the flicker.")]
        [SerializeField] bool isFlash;

        Light source;
        float brightness;
        float seed;

        void Awake()
        {
            source = GetComponent<Light>();
            brightness = source.intensity;
            seed = transform.position.x * 7.3f + transform.position.z * 3.1f; // Fires must not match.
        }

        void OnEnable() => Refresh();
        void Update() => Refresh();

        void Refresh()
        {
            float comfort = ComfortSettings.FlashStrength;
            // Perlin noise is random but smooth, so the fire wavers instead of jumping.
            float noise = Mathf.PerlinNoise(Time.time * speed, seed) * 2f - 1f;
            source.intensity = brightness * (1f + noise * flicker * comfort) * (isFlash ? comfort : 1f);
        }
    }
}
