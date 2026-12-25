using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Game.Abilities
{
    /// <summary>
    /// Which abilities you bring, one per hotbar slot. PlayerPrefs saves your choice on this computer.
    /// Each entry is an AbilityType, stored as a number.
    /// </summary>
    public static class Loadout
    {
        public const int SlotCount = 8;
        const string Key = "Loadout";

        public static int[] Default => Enumerable.Range(0, SlotCount).ToArray();

        /// <summary>Your saved choice, or the default if there isn't a usable one.</summary>
        public static int[] Load()
        {
            string[] parts = PlayerPrefs.GetString(Key, "").Split(',');
            int[] saved = parts.Select(part => int.TryParse(part, out int id) ? id : -1).ToArray();
            return IsValid(saved) ? saved : Default;
        }

        public static void Save(int[] loadout)
        {
            PlayerPrefs.SetString(Key, string.Join(",", loadout));
            PlayerPrefs.Save();
        }

        /// <summary>For bots.</summary>
        public static int[] Random() =>
            AllIds().OrderBy(_ => UnityEngine.Random.value).Take(SlotCount).ToArray();

        /// <summary>Every slot filled, with real abilities, none of them twice.</summary>
        public static bool IsValid(int[] loadout) =>
            loadout != null && loadout.Length == SlotCount
            && loadout.Distinct().Count() == SlotCount && loadout.All(AllIds().Contains);

        static IEnumerable<int> AllIds() => ((AbilityType[])Enum.GetValues(typeof(AbilityType))).Select(type => (int)type);
    }
}
