using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>One effect on a player: its picture, with the time left on it.</summary>
    public class StatusChip : MonoBehaviour
    {
        [SerializeField] Image picture;
        [Tooltip("A Filled image that darkens the part of the time that is gone.")]
        [SerializeField] Image elapsed;
        [SerializeField] TMP_Text seconds;

        float longest; // The game only knows the time left, so remember the most we've seen.

        public void Show(Sprite icon, float secondsLeft)
        {
            bool visible = secondsLeft > 0f;
            if (gameObject.activeSelf != visible) gameObject.SetActive(visible);
            if (!visible)
            {
                longest = 0f;
                return;
            }
            longest = Mathf.Max(longest, secondsLeft);
            picture.sprite = icon;
            elapsed.fillAmount = 1f - secondsLeft / longest;
            seconds.text = secondsLeft < 1f ? $"{secondsLeft:0.0}" : Mathf.CeilToInt(secondsLeft).ToString();
        }
    }
}
