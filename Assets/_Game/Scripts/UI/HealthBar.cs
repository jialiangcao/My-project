using Game.Combat;
using TMPro;
using UnityEngine;

namespace Game.UI
{
    /// <summary>A health bar with a shield on top. What you just lost stays pale for a moment, then drains.</summary>
    public class HealthBar : MonoBehaviour
    {
        const float DrainDelay = 0.35f, DrainSpeed = 0.7f;

        [Tooltip("Stretched between their anchors, so moving the right one resizes them.")]
        [SerializeField] RectTransform fill, lost, shield;
        [Tooltip("Optional.")]
        [SerializeField] TMP_Text number;

        float shownLost, drainAt, lastAmount;

        public void Show(Health health)
        {
            float amount = (float)health.Current / Health.Max;
            if (amount < lastAmount) drainAt = Time.time + DrainDelay;
            lastAmount = amount;
            if (amount >= shownLost) shownLost = amount;
            else if (Time.time >= drainAt) shownLost = Mathf.MoveTowards(shownLost, amount, DrainSpeed * Time.deltaTime);

            Resize(fill, amount);
            Resize(lost, shownLost);
            Resize(shield, Mathf.Clamp01((float)health.Shield / Health.Max));
            if (number != null) number.text = health.Shield > 0 ? $"{health.Current} <color=#9DB4C4>+{health.Shield}</color>" : health.Current.ToString();
        }

        static void Resize(RectTransform part, float amount) => part.anchorMax = new Vector2(amount, 1f);
    }
}
