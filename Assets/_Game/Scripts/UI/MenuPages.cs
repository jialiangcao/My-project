using System;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>Switches the start menu between its tabs: play, abilities and settings.</summary>
    public class MenuPages : MonoBehaviour
    {
        const int Abilities = 1;

        [Serializable]
        struct Page
        {
            public Button tab;
            [Tooltip("The line under the open tab.")]
            public GameObject line;
            public GameObject content;
        }

        [SerializeField] ScreenTransition transition;
        [SerializeField] Page[] pages;
        [Tooltip("Your abilities on the play page. Clicking one opens the abilities tab.")]
        [SerializeField] Button[] shortcuts;

        void Awake()
        {
            foreach (Button button in shortcuts) button.onClick.AddListener(() => Go(Abilities));
            for (int i = 0; i < pages.Length; i++)
            {
                int page = i; // Each button needs its own copy of the number.
                pages[i].tab.onClick.AddListener(() => Go(page));
            }
            Show(0);
        }

        void Go(int page)
        {
            if (!pages[page].content.activeSelf) transition.Run(() => Show(page), closeTime: 0.15f);
        }

        void Show(int open)
        {
            for (int i = 0; i < pages.Length; i++)
            {
                pages[i].content.SetActive(i == open);
                pages[i].line.SetActive(i == open);
            }
        }
    }
}
