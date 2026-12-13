// Last edited: 2026-10-27
using UnityEngine;

namespace Porkychopie {
    public class ScaleObjWithCamDist : MonoBehaviour {
        public Transform CameraTrans;
        public Transform scaleObj;

        [UnityEngine.Tooltip("per axis filter: 0 keeps base scale, 1 applies full scale, 0.5 half")]
        public Vector3 scaleFilter = Vector3.one;

        public float scaleFactor;
        [UnityEngine.Tooltip("scale factor will scale the obj by multiply the scale factor")]
        public float minScaleFactor = 0.5f;
        public float maxScaleFactor = 2f;
        [UnityEngine.Tooltip("obj uses minScaleFactor when closer than this")]
        public float minDist = 0.5f;
        [UnityEngine.Tooltip("obj uses maxScaleFactor when farther than this")]
        public float maxDist = 5f;

        Vector3 baseScale;


        void OnValidate() {
            Initial();
        }

        void Start() {
            Initial();
            baseScale = scaleObj.localScale;
        }

        void Initial() {
            CameraTrans = CameraTrans == null ? Camera.main.transform : CameraTrans;
            scaleObj = scaleObj == null ? transform : scaleObj;
        }

        void Update() {
            UpdateScale();
        }


        void UpdateScale() {
            if (CameraTrans == null || scaleObj == null) return;
            if (baseScale == Vector3.zero) baseScale = scaleObj.localScale;

            float dist = Vector3.Distance(CameraTrans.position, scaleObj.position);
            float t = maxDist <= minDist ? 0f : Mathf.Clamp01(Mathf.InverseLerp(minDist, maxDist, dist));

            scaleFactor = Mathf.Lerp(minScaleFactor, maxScaleFactor, t);
            Vector3 weight = Vector3.one + scaleFilter * (scaleFactor - 1f);
            scaleObj.localScale = Vector3.Scale(baseScale, weight);
        }

    }
}
