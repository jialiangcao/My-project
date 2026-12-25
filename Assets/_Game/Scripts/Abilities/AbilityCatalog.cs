using System.Collections.Generic;
using UnityEngine;

namespace Game.Abilities
{
    /// <summary>Every ability you can pick, in the order the menu shows them.</summary>
    [CreateAssetMenu(menuName = "Game/Ability Catalog")]
    public class AbilityCatalog : ScriptableObject
    {
        [SerializeField] AbilityDefinition[] abilities;

        public IReadOnlyList<AbilityDefinition> All => abilities;

        /// <summary>Null if there is no such ability.</summary>
        public AbilityDefinition Get(AbilityType type)
        {
            foreach (AbilityDefinition ability in abilities)
                if (ability.type == type) return ability;
            return null;
        }
    }
}
