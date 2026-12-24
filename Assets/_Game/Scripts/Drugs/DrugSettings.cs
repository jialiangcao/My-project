using UnityEngine;

namespace Game.Drugs
{
    /// <summary>Rules for the drug meter, shared by every drug.</summary>
    [CreateAssetMenu(menuName = "Game/Drug Settings")]
    public class DrugSettings : ScriptableObject
    {
        [Header("Meter (0-100)")]
        [Tooltip("Seconds after taking a drug before the meter starts to fall.")]
        [Min(0f)] public float decayDelay = 3f;
        [Min(0f)] public float decayPerSecond = 2f;

        [Header("Overdose")]
        [Tooltip("Above this, you lose health every second.")]
        [Range(0f, 100f)] public float overdoseAbove = 80f;
        [Min(0)] public int overdoseDamagePerSecond = 5;
    }
}
