using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Drugs
{
    /// <summary>
    /// Things a drug can change. Data files store these as numbers, so add new ones at the end.
    /// </summary>
    public enum Stat { MoveSpeed, JumpHeight, FireRate, ReloadSpeed, DamageDealt, DamageTaken }

    [Serializable]
    public struct StatModifier
    {
        public Stat stat;
        [Tooltip("1 = no change, 1.5 = 50% more, 0.5 = half.")]
        [Min(0.05f)] public float multiplier;
    }

    /// <summary>
    /// How much each stat is currently multiplied by. The normal values are never edited: each change
    /// starts again from 1, so stats always return exactly to normal.
    /// </summary>
    public class PlayerStats : MonoBehaviour
    {
        readonly float[] multipliers = new float[Enum.GetValues(typeof(Stat)).Length];

        void Awake() => Recalculate(Array.Empty<StatModifier>());

        /// <summary>Multiply the normal value by this.</summary>
        public float Get(Stat stat) => multipliers[(int)stat];

        public void Recalculate(IEnumerable<StatModifier> modifiers)
        {
            Array.Fill(multipliers, 1f);
            foreach (StatModifier modifier in modifiers)
                multipliers[(int)modifier.stat] *= modifier.multiplier;
        }
    }
}
