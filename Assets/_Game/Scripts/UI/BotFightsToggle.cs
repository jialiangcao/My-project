using Game.Bots;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>The "Bot fights back" checkbox. Turn it off and the bot stands still.</summary>
    [RequireComponent(typeof(Toggle))]
    public class BotFightsToggle : MonoBehaviour
    {
        Toggle toggle;

        void Awake()
        {
            toggle = GetComponent<Toggle>();
            toggle.onValueChanged.AddListener(isOn => BotInput.FightsBack = isOn);
        }

        void OnEnable() => toggle.SetIsOnWithoutNotify(BotInput.FightsBack);
    }
}
