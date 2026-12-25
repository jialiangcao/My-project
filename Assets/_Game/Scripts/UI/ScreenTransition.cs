using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// The fade to black between screens. Run covers the screen, does something while nobody can
    /// see it, waits until that is finished, and fades back in. With a title it is a loading screen.
    /// </summary>
    public class ScreenTransition : MonoBehaviour
    {
        const float OpenTime = 0.45f;

        [Tooltip("Fills the screen. Blocks clicks while it covers anything.")]
        [SerializeField] Image curtain;
        [Tooltip("The text on a loading screen.")]
        [SerializeField] CanvasGroup loading;
        [SerializeField] TMP_Text titleText;
        [SerializeField] TMP_Text tipText;
        [SerializeField, TextArea] string[] tips;

        float amount = 1f;
        bool hasTitle;

        /// <summary>True while it covers any of the screen. Starting another one then would cancel the first.</summary>
        public bool IsBusy => amount > 0f;

        void Awake() => Refresh();

        void Start() => Open(); // The game begins in the dark.

        /// <param name="whenCovered">Done once the screen is fully covered. Can be null.</param>
        /// <param name="until">Stays covered until this is true. Null means don't wait.</param>
        /// <param name="title">Null for a quick change without a loading screen.</param>
        /// <param name="showFor">Seconds to stay covered before doing it, so a title can be read.</param>
        public void Run(Action whenCovered, Func<bool> until = null, string title = null, bool withTip = false,
                        float closeTime = 0.3f, float showFor = 0f)
        {
            StopAllCoroutines();
            StartCoroutine(Play(whenCovered, until, title, withTip, closeTime, showFor));
        }

        /// <summary>Goes dark at once, then opens. For when the game ends without warning.</summary>
        public void Open()
        {
            StopAllCoroutines();
            hasTitle = false;
            amount = 1f;
            StartCoroutine(Play(null, null, null, false, 0f, 0.15f));
        }

        IEnumerator Play(Action whenCovered, Func<bool> until, string title, bool withTip, float closeTime, float showFor)
        {
            hasTitle = title != null;
            if (hasTitle) titleText.text = title;
            tipText.text = withTip && tips.Length > 0 ? tips[UnityEngine.Random.Range(0, tips.Length)] : "";

            while (amount < 1f)
            {
                amount = Mathf.MoveTowards(amount, 1f, Time.unscaledDeltaTime / closeTime);
                Refresh();
                yield return null;
            }
            Refresh();
            if (showFor > 0f) yield return new WaitForSecondsRealtime(showFor);

            whenCovered?.Invoke();
            yield return null;
            while (until != null && !until()) yield return null;

            while (amount > 0f)
            {
                // One long frame, such as a first load, mustn't skip the animation.
                amount = Mathf.MoveTowards(amount, 0f, Mathf.Min(Time.unscaledDeltaTime, 0.04f) / OpenTime);
                Refresh();
                yield return null;
            }
        }

        void Refresh()
        {
            curtain.enabled = amount > 0f;
            Color color = curtain.color;
            color.a = Mathf.SmoothStep(0f, 1f, amount);
            curtain.color = color;
            loading.alpha = hasTitle ? Mathf.Clamp01(amount * 2.5f - 1.5f) : 0f;
            loading.blocksRaycasts = loading.alpha > 0.5f;
        }
    }
}
