using Game.Abilities;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>One square on the hotbar.</summary>
    public class AbilitySlotView : MonoBehaviour
    {
        static readonly Color Cooling = new(0.6f, 0.6f, 0.6f);

        [SerializeField] Image picture;
        [Tooltip("A Filled image. Sweeps around like a clock while cooling down.")]
        [SerializeField] Image cooldownSweep;
        [SerializeField] TMP_Text cooldownText;
        [Tooltip("Bright while the ability is loaded into your next shot, and for a moment when it's ready again.")]
        [SerializeField] Graphic frame;
        [SerializeField] Color frameColor = Color.gray, loadedColor = Color.white;

        AbilityDefinition shown;
        bool wasReady = true;
        float flash;

        public void Show(AbilityDefinition ability, float secondsLeft, bool loaded)
        {
            bool ready = secondsLeft <= 0f;
            if (ready && !wasReady && shown == ability) flash = 1f;
            wasReady = ready;
            shown = ability;

            picture.sprite = ability.icon;
            picture.color = ready ? Color.white : Cooling;
            cooldownSweep.fillAmount = ready ? 0f : Mathf.Clamp01(secondsLeft / ability.cooldown);
            cooldownText.text = ready ? "" : Mathf.CeilToInt(secondsLeft).ToString();

            flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime * 2f);
            frame.color = Color.Lerp(frameColor, loadedColor, loaded ? 1f : flash);
            transform.localScale = Vector3.one * (loaded ? 1.12f : 1f);
        }
    }
}
