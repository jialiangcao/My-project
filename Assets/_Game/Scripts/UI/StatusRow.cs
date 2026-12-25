using System;
using Game.Combat;
using UnityEngine;

namespace Game.UI
{
    /// <summary>Shows a player's effects as a row of pictures: on your own HUD, and over opponents.</summary>
    public class StatusRow : MonoBehaviour
    {
        static readonly StatusType[] Types = (StatusType[])Enum.GetValues(typeof(StatusType));

        [SerializeField] StatusIcons icons;
        [Tooltip("Copied once for each kind of effect.")]
        [SerializeField] StatusChip template;

        StatusChip shield;
        StatusChip[] chips;

        void Awake()
        {
            template.gameObject.SetActive(false);
            shield = Instantiate(template, transform);
            chips = new StatusChip[Types.Length];
            for (int i = 0; i < chips.Length; i++) chips[i] = Instantiate(template, transform);
        }

        public void Show(Health health, StatusEffects effects)
        {
            if (chips == null) return; // Not switched on yet.
            shield.Show(icons.Shield, health.Shield > 0 ? health.ShieldTimeLeft : 0f);
            for (int i = 0; i < chips.Length; i++) chips[i].Show(icons.Get(Types[i]), effects.TimeLeft(Types[i]));
        }
    }
}
