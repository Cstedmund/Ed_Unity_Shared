// Last edited: 2026-12-13
using UnityEngine;

namespace Porkychopie {
    [ExecuteAlways]
    public class RectTranFitter : MonoBehaviour
    {
        [SerializeField, Range(0.5f, 1f)] float fill = 0.95f;
        [SerializeField] float maxScale = 1.8f;

        RectTransform rect;
        RectTransform parent;

        void OnEnable() {
            rect = (RectTransform)transform;
            parent = transform.parent as RectTransform;
            Apply();
        }

        void LateUpdate() => Apply();

        void Apply() {
            if (rect == null) rect = (RectTransform)transform;
            if (parent == null) parent = transform.parent as RectTransform;
            if (parent == null) return;

            Vector2 available = parent.rect.size * fill;
            Vector2 size = rect.rect.size;

            float fit = Mathf.Min(
                available.x / Mathf.Max(1f, size.x),
                available.y / Mathf.Max(1f, size.y)
            );

            rect.localScale = Vector3.one * Mathf.Min(maxScale, fit);
        }
    }
}
