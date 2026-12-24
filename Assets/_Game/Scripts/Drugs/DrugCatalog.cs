using System;
using UnityEngine;

namespace Game.Drugs
{
    /// <summary>
    /// Every drug in the game. The network can't send a data file, so it sends the drug's position
    /// in this list instead. Both players need the same list.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Drug Catalog")]
    public class DrugCatalog : ScriptableObject
    {
        public const int None = -1;

        [SerializeField] DrugDefinition[] drugs = { };

        public int Count => drugs.Length;

        public DrugDefinition Get(int id) => id >= 0 && id < drugs.Length ? drugs[id] : null;

        /// <summary>Returns None if the drug isn't in the list.</summary>
        public int IdOf(DrugDefinition drug) => Array.IndexOf(drugs, drug);
    }
}
