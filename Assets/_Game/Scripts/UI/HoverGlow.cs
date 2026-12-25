using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>Lights a button up a little while the mouse is on it.</summary>
    public class HoverGlow : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField] Graphic glow;
        [SerializeField] Selectable control;
        [SerializeField, Range(0f, 1f)] float strength = 0.1f;

        bool isOver, isDown;

        void OnDisable() => isOver = isDown = false;
        public void OnPointerEnter(PointerEventData eventData) => isOver = true;
        public void OnPointerExit(PointerEventData eventData) => isOver = isDown = false;
        public void OnPointerDown(PointerEventData eventData) => isDown = true;
        public void OnPointerUp(PointerEventData eventData) => isDown = false;

        void Update()
        {
            float target = isOver && control.IsInteractable() ? isDown ? strength * 0.5f : strength : 0f;
            Color color = glow.color;
            color.a = Mathf.Lerp(color.a, target, 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime));
            glow.color = color;
        }
    }
}
