using UnityEngine;

namespace ApexFormula
{
    /// <summary>Short unscaled fade; works even while gameplay time is paused.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class PremiumPanelTransition : MonoBehaviour
    {
        private CanvasGroup group;
        private float elapsed;
        private const float Duration = 0.18f;

        private void Awake() => group = GetComponent<CanvasGroup>();
        private void OnEnable()
        {
            elapsed = SaveData.ReducedMotion ? Duration : 0f;
            if (group != null) group.alpha = elapsed >= Duration ? 1f : 0f;
        }
        private void Update()
        {
            if (SaveData.ReducedMotion) elapsed = Duration;
            if (elapsed < Duration) elapsed = Mathf.Min(Duration, elapsed + Time.unscaledDeltaTime);
            if (group != null)
            {
                float t = elapsed / Duration;
                float alpha = 1f - (1f - t) * (1f - t);
                if (!Mathf.Approximately(group.alpha, alpha)) group.alpha = alpha;
            }
        }
        private void OnDisable() { if (group != null) group.alpha = 1f; }
    }
}
