using Game.Perception;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>The "Reduce flashing and distortion" checkbox. Used in both menus.</summary>
    [RequireComponent(typeof(Toggle))]
    public class ReduceEffectsToggle : MonoBehaviour
    {
        Toggle toggle;

        void Awake()
        {
            toggle = GetComponent<Toggle>();
            toggle.onValueChanged.AddListener(isOn => ComfortSettings.ReduceEffects = isOn);
        }

        // Runs each time the menu opens, so both checkboxes always show the saved choice.
        void OnEnable() => toggle.SetIsOnWithoutNotify(ComfortSettings.ReduceEffects);
    }
}
