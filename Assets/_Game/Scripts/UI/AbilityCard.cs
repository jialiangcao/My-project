using System;
using Game.Abilities;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>One ability in the menu: a slot with a key, or one you can pick.</summary>
    public class AbilityCard : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        static readonly Color Dimmed = new(0.38f, 0.38f, 0.38f);

        [SerializeField] Button button;
        [SerializeField] Image picture;
        [Tooltip("Brighter on the chosen one.")]
        [SerializeField] Graphic frame;
        [SerializeField] Color frameColor = Color.gray, chosenColor = Color.white;

        bool isHighlighted, isPointedAt;

        public Button Button => button;

        /// <summary>The mouse moved onto it (true) or off it (false).</summary>
        public event Action<bool> PointedAt;

        public void Show(AbilityDefinition ability, bool highlighted, bool dimmed)
        {
            picture.sprite = ability.icon;
            picture.color = dimmed ? Dimmed : Color.white;
            isHighlighted = highlighted;
        }

        void OnDisable() => isPointedAt = false;

        public void OnPointerEnter(PointerEventData eventData)
        {
            isPointedAt = true;
            PointedAt?.Invoke(true);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            isPointedAt = false;
            PointedAt?.Invoke(false);
        }

        void Update()
        {
            Color target = isHighlighted ? chosenColor : isPointedAt ? Color.Lerp(frameColor, chosenColor, 0.5f) : frameColor;
            frame.color = Color.Lerp(frame.color, target, 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime));
        }
    }
}
