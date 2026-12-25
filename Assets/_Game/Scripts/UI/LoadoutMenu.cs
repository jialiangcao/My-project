using System;
using System.Collections.Generic;
using Game.Abilities;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// Where you pick your abilities before a game: click a slot, then the ability to put in it. If
    /// it's already in another slot, the two swap, so none is ever empty.
    /// </summary>
    public class LoadoutMenu : MonoBehaviour
    {
        [SerializeField] AbilityCatalog catalog;
        [Tooltip("The slots, in key order: Q, E, R, F, V, 1, 2, 3.")]
        [SerializeField] AbilityCard[] slots;
        [Tooltip("The same eight on the main page. Clicking one selects its slot.")]
        [SerializeField] AbilityCard[] previews;
        [Tooltip("Copied once for each ability in the catalog.")]
        [SerializeField] AbilityCard cardTemplate;

        [Header("The ability you point at, or the selected one")]
        [SerializeField] Image largePicture;
        [SerializeField] TMP_Text nameText;
        [SerializeField] TMP_Text descriptionText;
        [SerializeField] TMP_Text cooldownText;

        readonly List<AbilityCard> cards = new();
        int[] loadout;
        int selected;
        AbilityDefinition pointedAt;

        void Awake()
        {
            loadout = Loadout.Load();
            for (int i = 0; i < slots.Length; i++)
            {
                int slot = i; // Each button needs its own copy of the number.
                slots[i].Button.onClick.AddListener(() => Select(slot));
                slots[i].PointedAt += isOver => Describe(isOver ? InSlot(slot) : null);
                previews[i].Button.onClick.AddListener(() => Select(slot));
            }
            foreach (AbilityDefinition ability in catalog.All)
            {
                AbilityCard card = Instantiate(cardTemplate, cardTemplate.transform.parent);
                card.name = ability.displayName;
                card.Button.onClick.AddListener(() => Pick(ability.type));
                card.PointedAt += isOver => Describe(isOver ? ability : null);
                cards.Add(card);
            }
            cardTemplate.gameObject.SetActive(false);
            Refresh();
        }

        AbilityDefinition InSlot(int slot) => catalog.Get((AbilityType)loadout[slot]);

        void Select(int slot)
        {
            selected = slot;
            Refresh();
        }

        void Pick(AbilityType type)
        {
            int current = Array.IndexOf(loadout, (int)type);
            if (current >= 0) loadout[current] = loadout[selected];
            loadout[selected] = (int)type;
            Loadout.Save(loadout);
            Refresh();
        }

        void Refresh()
        {
            for (int i = 0; i < slots.Length; i++)
            {
                slots[i].Show(InSlot(i), highlighted: i == selected, dimmed: false);
                previews[i].Show(InSlot(i), highlighted: false, dimmed: false);
            }

            for (int i = 0; i < cards.Count; i++)
            {
                AbilityDefinition ability = catalog.All[i];
                bool inUse = Array.IndexOf(loadout, (int)ability.type) >= 0;
                cards[i].Show(ability, highlighted: loadout[selected] == (int)ability.type, dimmed: !inUse);
            }
            Describe(pointedAt);
        }

        void Describe(AbilityDefinition ability)
        {
            pointedAt = ability;
            if (ability == null) ability = InSlot(selected);
            largePicture.sprite = ability.icon;
            nameText.text = ability.displayName;
            descriptionText.text = ability.description;
            cooldownText.text = $"{ability.cooldown:0} second cooldown";
        }
    }
}
