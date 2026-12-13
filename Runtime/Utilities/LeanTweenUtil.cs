// Last edited: 2026-10-27
using System;
using UnityEngine;
using UnityEngine.UI;

namespace Porkychopie {
    /// <summary>
    /// LeanTween helpers. Split out of EdUtil so that scripts which only need the core
    /// utilities do not depend on the LeanTween package.
    /// </summary>
    public static class LeanTweenUtil {

        #region Canvas / Image

        public static LTDescr FadeCanvas(this CanvasGroup canvasGroup, float opacityFrom = 1f, float opacityTo = 0f, float duration = 0.5f, Action onCompleteCallBack = null, LeanTweenType easeType = LeanTweenType.notUsed, float delay = 0f) {
            LTDescr tween = LeanTween.value(canvasGroup.gameObject, opacityFrom, opacityTo, duration)
                .setOnUpdate(val => canvasGroup.alpha = val)
                .setOnComplete(() => onCompleteCallBack?.Invoke());
            if (easeType != LeanTweenType.notUsed) tween.setEase(easeType);
            if (delay > 0f) tween.setDelay(delay);
            return tween;
        }

        public static void LeanTweenImageAlpha(this Image img, float opacityTo = 0f, float duration = 0.5f, Action onCompleteCallBack = null) {
            LeanTween.value(img.gameObject, img.color.a, opacityTo, duration)
                .setOnUpdate(val => {
                    Color color = img.color;
                    img.color = new Color(color.r, color.g, color.b, val);
                })
                .setOnComplete(() => onCompleteCallBack?.Invoke());
        }

        #endregion

        #region Transform

        /// <summary>Smoothly rotates the transform so it looks at a world point using LeanTween.</summary>
        /// <param name="up">Up vector used to build the look rotation (defaults to world up).</param>
        public static void LeanLookAt(this Transform transform, Vector3 worldPoint, float duration = 0.5f, Vector3 up = default, Action onCompleteCallBack = null, LeanTweenType easeType = LeanTweenType.notUsed, float delay = 0f) {
            if (transform == null) return;

            Vector3 worldUp = up == default ? Vector3.up : up;
            Quaternion from = transform.rotation;
            Quaternion to = Quaternion.LookRotation(worldPoint - transform.position, worldUp);

            LTDescr tween = LeanTween.value(transform.gameObject, 0f, 1f, duration)
                .setOnUpdate(val => transform.rotation = Quaternion.Slerp(from, to, val))
                .setOnComplete(() => onCompleteCallBack?.Invoke());
            if (easeType != LeanTweenType.notUsed) tween.setEase(easeType);
            if (delay > 0f) tween.setDelay(delay);
        }

        /// <summary>Smoothly rotates the transform so it looks at a target using LeanTween.</summary>
        public static void LeanLookAt(this Transform transform, Transform target, float duration = 0.5f, Vector3 up = default, Action onCompleteCallBack = null, LeanTweenType easeType = LeanTweenType.easeInBack, float delay = 0f) {
            if (target == null) return;
            transform.LeanLookAt(target.position, duration, up, onCompleteCallBack, easeType, delay);
        }

        /// <summary>Smoothly rotates the GameObject so it looks at a target using LeanTween.</summary>
        public static void LeanLookAt(this GameObject obj, Transform target, float duration = 0.5f, Vector3 up = default, Action onCompleteCallBack = null, LeanTweenType easeType = LeanTweenType.notUsed, float delay = 0f) {
            if (obj == null) return;
            obj.transform.LeanLookAt(target, duration, up, onCompleteCallBack, easeType, delay);
        }

        /// <summary>
        /// Tweens the transform to a point that sits <paramref name="distance"/> away from
        /// <paramref name="point"/>, approaching from its current side, and (optionally) turns to
        /// face the point — the behaviour of Unity's scene-view "F" (frame selected). Handy for
        /// zooming a camera onto a picked object.
        /// </summary>
        public static void LeanMoveTo(this Transform transform, Vector3 point, float distance, float duration = 0.5f, bool faceTarget = true, Action onCompleteCallBack = null, LeanTweenType easeType = LeanTweenType.easeInBack, float delay = 0f) {
            if (transform == null) return;

            Vector3 offset = transform.position - point;
            bool hasOffset = offset.sqrMagnitude > 1e-6f;
            Vector3 dir = hasOffset ? offset.normalized : -transform.forward;

            Vector3 startPos = transform.position;
            Vector3 endPos = point + dir * distance;

            LTDescr tween = LeanTween.value(transform.gameObject, 0f, 1f, duration)
                .setOnUpdate(t => transform.position = Vector3.Lerp(startPos, endPos, t))
                .setOnComplete(() => onCompleteCallBack?.Invoke());
            if (easeType != LeanTweenType.notUsed) tween.setEase(easeType);
            if (delay > 0f) tween.setDelay(delay);

            // The camera, the point and the end position are colinear, so facing the point from
            // where the camera starts gives the same rotation as facing it from where it lands.
            if (faceTarget && hasOffset) transform.LeanLookAt(point, duration, default, null, easeType, delay);
        }

        /// <summary>Zoom-frames the given target transform, stopping <paramref name="distance"/> away from it.</summary>
        public static void LeanMoveTo(this Transform transform, Transform target, float distance, float duration = 0.5f, bool faceTarget = true, Action onCompleteCallBack = null, LeanTweenType easeType = LeanTweenType.easeInBack, float delay = 0f) {
            if (target == null) return;
            transform.LeanMoveTo(target.position, distance, duration, faceTarget, onCompleteCallBack, easeType, delay);
        }

        /// <summary>Zoom-frames a point, stopping <paramref name="distance"/> away from it.</summary>
        public static void LeanMoveTo(this GameObject obj, Vector3 point, float distance, float duration = 0.5f, bool faceTarget = true, Action onCompleteCallBack = null, LeanTweenType easeType = LeanTweenType.easeInBack, float delay = 0f) {
            if (obj == null) return;
            obj.transform.LeanMoveTo(point, distance, duration, faceTarget, onCompleteCallBack, easeType, delay);
        }

        /// <summary>
        /// Zoom-frames a target so it appears fully in view, computing the distance from its
        /// bounds and the camera FOV — the behaviour of Unity's scene-view "F" (frame selected).
        /// The camera comes from <paramref name="cameraTransform"/> (or a child), falling back to
        /// Camera.main.
        /// </summary>
        public static void LeanZoomToFit(this Transform cameraTransform, Transform target, float duration = 0.5f, float padding = 1.1f, Action onCompleteCallBack = null, LeanTweenType easeType = LeanTweenType.easeInBack, float delay = 0f) {
            if (cameraTransform == null || target == null) return;

            Camera camera = cameraTransform.GetComponentInChildren<Camera>();
            if (camera == null) camera = Camera.main;
            if (camera == null) return;

            Bounds bounds = target.gameObject.TryGetBounds(out Bounds found)
                ? found
                : new Bounds(target.position, Vector3.zero);

            float distance = EdUtil.DistanceToFit(bounds.extents.magnitude, camera, padding);
            cameraTransform.LeanMoveTo(bounds.center, distance, duration, true, onCompleteCallBack, easeType, delay);
        }

        #endregion
    }
}
