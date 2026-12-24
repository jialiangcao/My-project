using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Drugs
{
    /// <summary>
    /// One drug. To add another: right-click in Data/Drugs, Create > Game > Drug, then add it to
    /// the DrugCatalog.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Drug")]
    public class DrugDefinition : ScriptableObject
    {
        public string displayName = "New drug";
        public Color color = Color.white;
        [Tooltip("Seconds. Taking it again while active restarts the time.")]
        [Min(0.1f)] public float duration = 15f;
        [Tooltip("How much it adds to the 0-100 meter.")]
        [Range(0f, 100f)] public float meterCost = 30f;
        [Tooltip("What it changes while active. Different drugs multiply together.")]
        public StatModifier[] modifiers = { };
        [Tooltip("Health gained every second while active.")]
        [Min(0f)] public float healPerSecond;

        [Header("Perception (only the person who took it sees this)")]
        [Tooltip("Optional screen effects while active, such as shifted colors.")]
        public VolumeProfile view;
        [Tooltip("Shows false health and ammo while active.")]
        public bool liesAboutHud;
    }
}
