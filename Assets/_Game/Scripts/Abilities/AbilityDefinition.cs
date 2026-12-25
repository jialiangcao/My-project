using Game.Sounds;
using UnityEngine;

namespace Game.Abilities
{
    /// <summary>Data files and saved loadouts store these as numbers, so add new ones at the end.</summary>
    public enum AbilityType { Shield, Heal, Bleed, Root, Storm, Chain, Swords, IceBox, Grasp, Blind, Explosive }

    /// <summary>
    /// One ability's numbers. Edit the files in Data/Abilities, even while playing. A new one must
    /// also be added to the AbilityCatalog there.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Ability")]
    public class AbilityDefinition : ScriptableObject
    {
        public AbilityType type;
        public string displayName;
        [Tooltip("The picture in the menu and on the hotbar.")]
        public Sprite icon;
        [Tooltip("Shown in the menu.")]
        [TextArea] public string description;
        public Color color = Color.white;

        [Tooltip("Seconds. For abilities that load your next shot, it starts when you fire that shot.")]
        [Min(0f)] public float cooldown = 15f;
        [Tooltip("Shield: health it absorbs. Heal: health restored. Bleed, Storm and Swords: damage per second. " +
                 "Ice Box: healing per second. Explosive: damage. Grasp: seconds of stun. Chain: pull speed, metres per second.")]
        [Min(0)] public int amount;
        [Tooltip("Seconds the effect lasts. Explosive: seconds until it goes off. Chain: longest pull. Heal doesn't use it.")]
        [Min(0f)] public float duration;
        [Tooltip("Storm, Swords and Explosive, in metres.")]
        [Min(0f)] public float radius;

        [Header("Sound")]
        [Tooltip("Heard by everyone nearby when it is used or loaded, so opponents know what's coming. Each ability needs its own.")]
        public SoundCue warning;
        [Tooltip("For abilities that load your next shot: heard for as long as it's loaded.")]
        public SoundCue held;

        /// <summary>True if using it loads your next shot, instead of working at once.</summary>
        public bool NeedsShot => type is AbilityType.Bleed or AbilityType.Root or AbilityType.Storm
            or AbilityType.Chain or AbilityType.Blind or AbilityType.Explosive;
    }
}
