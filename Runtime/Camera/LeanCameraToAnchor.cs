// Last edited: 2026-10-27
using UnityEngine;

namespace Porkychopie {
    public class LeanCameraToAnchor : MonoBehaviour {

        [Header("Target")]
        [UnityEngine.Tooltip("Anchor to match (position + direction)")]
        public Transform anchor;

        [Header("Tween")]
        public float duration = 1f;
        public LeanTweenType easeType = LeanTweenType.easeInOutCubic;
        public bool runOnStart = false;

        int tweenId = -1;

        void Start() {
            if (runOnStart && anchor != null) GoTo(anchor, duration);
        }

        public void GoTo(Transform targetAnchor, float time) {
            if (targetAnchor == null) return;
            anchor = targetAnchor;
            transform.SetParent(targetAnchor);
            Go(time);
        }

        public void GoTo(Transform targetAnchor) {
            if (targetAnchor == null) return;
            anchor = targetAnchor;
            transform.SetParent(targetAnchor);
            Go(duration);
        }

        public void GoTo(float time) => Go(time);

        void Go(float time) {
            if (anchor == null) return;
            if (tweenId != -1) LeanTween.cancel(tweenId);

            Vector3 startPos = transform.position;
            Quaternion startRot = transform.rotation;
            Vector3 endPos = anchor.position;
            Quaternion endRot = anchor.rotation;

            tweenId = LeanTween.value(gameObject, 0f, 1f, time)
                .setEase(easeType)
                .setOnComplete(() => {
                    transform.SetPositionAndRotation(endPos, endRot);
                    tweenId = -1;
                })
                .setOnUpdate(t => {
                    transform.SetPositionAndRotation(
                        Vector3.Lerp(startPos, endPos, t),
                        Quaternion.Slerp(startRot, endRot, t));
                }).id;
        }

        public void Stop() {
            if (tweenId != -1) {
                LeanTween.cancel(tweenId);
                tweenId = -1;
            }
        }
    }
}
