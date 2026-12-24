using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Perception
{
    /// <summary>How the drug meter distorts your view, and how big the display's lies are.</summary>
    [CreateAssetMenu(menuName = "Game/Perception Settings")]
    public class PerceptionSettings : ScriptableObject
    {
        [Tooltip("Seconds for a drug's look to fade in or out.")]
        [Min(0.01f)] public float fadeTime = 0.8f;

        [Header("Distortion from the meter")]
        public VolumeProfile meterView;
        [Tooltip("Distortion begins here...")]
        [Range(0f, 100f)] public float distortionStartsAt = 30f;
        [Tooltip("...and is at full strength here.")]
        [Range(0f, 100f)] public float distortionFullAt = 100f;
        [Tooltip("How much the distortion breathes in and out. 0 = steady.")]
        [Range(0f, 1f)] public float wobbleAmount = 0.35f;
        [Min(0f)] public float wobbleSpeed = 2f;

        [Header("False numbers")]
        [Tooltip("Smallest and largest error in the health shown.")]
        public Vector2Int healthError = new(15, 45);
        [Tooltip("Smallest and largest error in the ammo shown.")]
        public Vector2Int ammoError = new(4, 12);
        [Tooltip("Shortest and longest time before the lie changes, in seconds.")]
        public Vector2 lieDuration = new(1f, 2.5f);

        [Header("Comfort")]
        [Tooltip("Strength of distortion and flashes when a player turns on 'Reduce flashing and distortion'.")]
        [Range(0f, 1f)] public float reducedStrength = 0.2f;
    }
}
