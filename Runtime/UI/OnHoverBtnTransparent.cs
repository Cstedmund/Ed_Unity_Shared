// Last edited: 2026-10-27
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Porkychopie {
    public class OnHoverBtnTransparent : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler {
        [SerializeField] float curtainAlpha = 0.2f;
        [SerializeField] float time = 0.3f;
        [SerializeField]
        LeanTweenType leanType = LeanTweenType.easeInBack;
        [SerializeField] Button btn;
        [SerializeField] CanvasGroup canvasGroup;

        float baseAlpha;
        int tweenId = -1;

        void OnValidate() {
            if (btn == null) btn = gameObject.GetOrAdd<Button>();
            if (canvasGroup == null) canvasGroup = gameObject.GetOrAdd<CanvasGroup>();
        }

        void Awake() {
            OnValidate();
            baseAlpha = canvasGroup.alpha;
        }

        void PlayTo(float target) {
            if (tweenId != -1) LeanTween.cancel(tweenId);
            tweenId = canvasGroup.FadeCanvas(canvasGroup.alpha, target, time, null, leanType).id;
        }

        public void OnPointerEnter(PointerEventData eventData) {
            if (btn == null) return;
            PlayTo(curtainAlpha);
        }

        public void OnPointerExit(PointerEventData eventData) {
            if (btn == null) return;
            PlayTo(baseAlpha);
        }
    }
}
