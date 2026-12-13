// Last edited: 2026-10-27
using UnityEngine;

namespace Porkychopie {
    public class UIExpandCollapse : MonoBehaviour {
        enum Axis { X, Y }

        [SerializeField] bool defaultClose;
        [SerializeField] Axis expandAxis = Axis.Y;
        [SerializeField] float expandSize = 100;
        [SerializeField] float collapseSize = 0;
        [SerializeField] float time = 0.3f;
        [SerializeField] LeanTweenType leanType = LeanTweenType.easeInBack;
        [SerializeField] RectTransform rect;

        [SerializeField] EdUtil.InspectionFunction OnUICollapseComplete;
        [SerializeField] EdUtil.InspectionFunction OnUIExpand;

        bool isExpanded = true;
        int tweenId = -1;

        void OnValidate() {
            if (rect == null) rect = gameObject.GetOrAdd<RectTransform>();
        }

        void Awake() {
            OnValidate();
            isExpanded = !defaultClose;
            SetSize(isExpanded ? expandSize : collapseSize);
        }

        public void Toggle() => Switch(!isExpanded);

        public void Switch(bool opt) {
            // Nothing to do if we're already in the requested state — skips a redundant
            // tween (and the rect layout rebuilds it drives).
            if (isExpanded == opt) return;

            isExpanded = opt;
            if (tweenId != -1) LeanTween.cancel(tweenId);

            if (opt) OnUIExpand.InvokeFunc();   // expanding now
            float to = opt ? expandSize : collapseSize;
            tweenId = LeanTween.value(gameObject, GetSize(), to, time)
                .setEase(leanType)
                .setOnUpdate(SetSize)
                .setOnComplete(() => { if (!opt) OnUICollapseComplete.InvokeFunc(); }).id;
        }

        float GetSize() => expandAxis == Axis.Y ? rect.sizeDelta.y : rect.sizeDelta.x;

        void SetSize(float value) {
            var size = rect.sizeDelta;
            if (expandAxis == Axis.Y) size.y = value; else size.x = value;
            rect.sizeDelta = size;
        }
    }
}
