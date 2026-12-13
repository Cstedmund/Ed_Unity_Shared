// Last edited: 2026-10-27
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Porkychopie {
    public class OnHoverBtnEnlarge : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler {
        [SerializeField] float enlargeSize = 1.2f;
        [SerializeField] float time = 0.3f;
        [SerializeField]
        LeanTweenType leanType = LeanTweenType.easeInBack;
        [SerializeField] Button btn;

        Vector3 baseScale;
        int tweenId = -1;

        void OnValidate() {
            if (btn == null) btn = gameObject.GetOrAdd<Button>();
        }

        void Awake() {
            OnValidate();
            baseScale = transform.localScale;
        }

        void PlayTo(Vector3 target) {
            if (tweenId != -1) LeanTween.cancel(tweenId);
            tweenId = LeanTween.scale(gameObject, target, time).setEase(leanType).id;
        }

        public void OnPointerEnter(PointerEventData eventData) {
            if (btn == null) return;
            PlayTo(baseScale * enlargeSize);
        }

        public void OnPointerExit(PointerEventData eventData) {
            if (btn == null) return;
            PlayTo(baseScale);
        }
    }
}
