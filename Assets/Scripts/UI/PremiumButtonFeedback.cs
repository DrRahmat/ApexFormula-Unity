using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ApexFormula
{
    [RequireComponent(typeof(Button))]
    public sealed class PremiumButtonFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        private Button button;
        private bool pressed;
        private void Awake() => button = GetComponent<Button>();
        public void OnPointerDown(PointerEventData e) { if (button.interactable && e.button == PointerEventData.InputButton.Left) pressed = true; }
        public void OnPointerUp(PointerEventData e) => pressed = false;
        public void OnPointerExit(PointerEventData e) => pressed = false;
        private void Update()
        {
            if (SaveData.ReducedMotion)
            {
                if (transform.localScale != Vector3.one) transform.localScale = Vector3.one;
                return;
            }
            Vector3 target = Vector3.one * (pressed ? 0.96f : 1f);
            Vector3 current = transform.localScale;
            if (current == target) return;
            transform.localScale = (current - target).sqrMagnitude < 0.000001f
                ? target : Vector3.Lerp(current, target, 1f - Mathf.Exp(-28f * Time.unscaledDeltaTime));
        }
        private void OnDisable() { pressed = false; transform.localScale = Vector3.one; }
    }
}
