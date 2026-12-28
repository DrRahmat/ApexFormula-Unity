using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ApexFormula
{
    /// <summary>A touch pad owns one pointer; other fingers cannot cancel it.</summary>
    public sealed class HoldInput : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        private int? pointer;
        private Image image;
        private Color idle;
        private System.Action<bool> onHold;

        public void Initialize(Image target, Color normal, System.Action<bool> callback)
        {
            image = target;
            idle = normal;
            onHold = callback;
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (pointer.HasValue || e.button != PointerEventData.InputButton.Left) return;
            pointer = e.pointerId;
            if (image != null) image.color = Color.Lerp(idle, Color.white, 0.28f);
            transform.localScale = SaveData.ReducedMotion ? Vector3.one : Vector3.one * 0.96f;
            onHold?.Invoke(true);
        }

        public void OnPointerUp(PointerEventData e) { if (pointer == e.pointerId) Release(); }
        public void OnPointerExit(PointerEventData e) { if (pointer == e.pointerId) Release(); }
        private void OnDisable() => Release();
        private void OnApplicationFocus(bool focused) { if (!focused) Release(); }
        private void OnApplicationPause(bool paused) { if (paused) Release(); }

        private void Release()
        {
            if (!pointer.HasValue) return;
            pointer = null;
            if (image != null) image.color = idle;
            transform.localScale = Vector3.one;
            onHold?.Invoke(false);
        }
    }
}
