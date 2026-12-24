using UnityEngine;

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
        [Min(0.1f)] public float duration = 8f;
        [Tooltip("How much it adds to the 0-100 meter.")]
        [Range(0f, 100f)] public float meterCost = 30f;
        [Tooltip("What it changes while active. Different drugs multiply together.")]
        public StatModifier[] modifiers = { };
    }
}
