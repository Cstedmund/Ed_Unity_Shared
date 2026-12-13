// Last edited: 2026-10-27
using UnityEngine;

namespace Porkychopie {
    public class FadeCanvsGrp : MonoBehaviour {

        public CanvasGroup canvasGroup;
        public float fadeDuration = 0.2f;
        public float showAlpha = 1f;
        public LeanTweenType easeType = LeanTweenType.easeInOutCubic;
        public bool disableCanvasWhenInvisable = false;
        public Canvas canvas;

        public EdUtil.InspectionFunction OnFadeIn;
        public EdUtil.InspectionFunction OnFadeOutComplete;

        int tweenId = -1;

        void Start() => Initial();
        void OnValidate() => Initial();

        void Initial() {
            canvasGroup = gameObject.GetOrAdd<CanvasGroup>();
            showAlpha = canvasGroup.alpha == 0 ? showAlpha : canvasGroup.alpha;
            if (canvas == null) canvas = GetComponentInChildren<Canvas>();
        }

        public void ToggleFade() => Fade(canvasGroup.alpha < 0.01f);

        public void ToggleFade(bool opt) => Fade(opt);

        void Fade(bool fadeIn) {
            // Kill any fade still running so rapid toggles never stack two tweens
            // fighting over the same alpha.
            if (tweenId != -1) LeanTween.cancel(tweenId);

            if (canvas != null) canvas.enabled = true;
            if (fadeIn) OnFadeIn.InvokeFunc();

            tweenId = canvasGroup.FadeCanvas(canvasGroup.alpha, fadeIn ? showAlpha : 0f, fadeDuration, OnFadingComplete, easeType).id;
        }

        public void OnFadingComplete() {
            bool isHidden = canvasGroup.alpha == 0;
            if (isHidden) OnFadeOutComplete.InvokeFunc();

            if (disableCanvasWhenInvisable && canvas != null && isHidden) canvas.enabled = false;
        }
    }
}
