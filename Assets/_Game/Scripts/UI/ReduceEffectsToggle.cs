using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>The "Reduce flashing" checkbox in the settings.</summary>
    [RequireComponent(typeof(Toggle))]
    public class ReduceEffectsToggle : MonoBehaviour
    {
        Toggle toggle;

        void Awake()
        {
            toggle = GetComponent<Toggle>();
            toggle.onValueChanged.AddListener(isOn => ComfortSettings.ReduceEffects = isOn);
        }

        // Runs each time the menu opens, so it always shows the saved choice.
        void OnEnable() => toggle.SetIsOnWithoutNotify(ComfortSettings.ReduceEffects);
    }
}
