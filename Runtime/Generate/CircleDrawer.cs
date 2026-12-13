// Last edited: 2026-11-07
using UnityEngine;
using UnityEngine.UIElements;

namespace Porkychopie {
    [RequireComponent(typeof(LineRenderer))]
    public class CircleDrawer : MonoBehaviour
    {
        [Header("Circle Setting")]
        public Material material;
        [UnityEngine.Tooltip("Value might be overridden by the planet controller.")]
        public float radius = 1f;
        [UnityEngine.Tooltip("Number of line segments. The circle uses segment + 1 points.")]
        public int segment = 32;
        public float lineWidth = 1f;
        public bool overrideLineColor = false;
        public Color lineColor = Color.white;
        [Range(0f, 360f)]
        public float totalAngle = 360f;

        private LineRenderer lr;

        private void OnValidate() => Initialize();
        private void Awake() => Initialize();

        /// <summary>Update the ring width immediately (field + LineRenderer).</summary>
        public void SetLineWidth(float width)
        {
            lineWidth = Mathf.Max(0f, width);
            ApplyLineWidth();
        }

        /// <summary>Rebuild the circle/arc. Call this after changing the settings at runtime.</summary>
        public void UpdateCircle() => DrawCircle();

        private void LateUpdate() => ApplyLineWidth();

        private void ApplyLineWidth()
        {
            EnsureLineRenderer();
            // LineRenderer width is in world units, so scale it to match the model size.
            Vector3 s = transform.lossyScale;
            float scale = (Mathf.Abs(s.x) + Mathf.Abs(s.y) + Mathf.Abs(s.z)) / 3f;
            lr.startWidth = lr.endWidth = lineWidth * scale;
        }

        private void Initialize()
        {
            EnsureLineRenderer();
            DrawCircle();
        }

        private void EnsureLineRenderer()
        {
            if (lr == null) lr = GetComponent<LineRenderer>();
            if (lr == null) lr = gameObject.AddComponent<LineRenderer>();
        }

        private void DrawCircle()
        {
            EnsureLineRenderer();
            segment = Mathf.Max(3, segment);
            radius = Mathf.Max(0f, radius);
            lineWidth = Mathf.Max(0f, lineWidth);
            totalAngle = Mathf.Clamp(totalAngle, 0f, 360f);

            // Never use LineRenderer.loop: it closes the last point back to the first
            // with a straight chord, which leaves a flat seam / kink on a full circle
            // and turns a partial arc into a "D" shape.
            lr.loop = false;
            lr.useWorldSpace = false;
            lr.widthMultiplier = 1f;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ApplyLineWidth();

            if (material != null)
            {
                lr.sharedMaterial = material;
            }

            lr.startColor = lr.endColor = overrideLineColor
                ? lineColor
                : (material != null ? material.color : Color.white);

            if (totalAngle <= 0f)
            {
                lr.positionCount = 0;
                return;
            }

            // Include the end point of the last segment.
            lr.positionCount = segment + 1;

            float step = totalAngle / segment;
            for (int i = 0; i <= segment; i++)
            {
                lr.SetPosition(i, PointOnCircle(step * i, radius));
            }
        }

        private Vector3 PointOnCircle(float angleDegrees, float radius)
        {
            float rad = angleDegrees * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(rad) * radius, 0f, Mathf.Sin(rad) * radius);
        }
    }
}
