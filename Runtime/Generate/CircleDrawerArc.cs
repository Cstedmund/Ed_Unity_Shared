// Last edited: 2026-11-07
using UnityEngine;
using UnityEngine.UIElements;

namespace Porkychopie {
    /// <summary>
    /// Draws an open arc from 0 to 360 degrees.
    /// Unlike CircleDrawer, the two ends are never connected, so a partial arc
    /// stays a "C" shape instead of closing into a "D" shape.
    /// </summary>
    [RequireComponent(typeof(LineRenderer))]
    public class CircleDrawerArc : MonoBehaviour
    {
        [Header("Arc Settings")]
        [Range(0f, 360f)]
        [UnityEngine.Tooltip("Arc length in degrees. 360 = full circle, 180 = half circle.")]
        public float totalAngle = 180f;

        [UnityEngine.Tooltip("Where the arc starts, in degrees.")]
        public float startAngle = 0f;

        [UnityEngine.Tooltip("Radius of the arc.")]
        public float radius = 1f;

        [Min(1)]
        [UnityEngine.Tooltip("Number of line segments. The arc uses segments + 1 points.")]
        public int segments = 32;

        [Header("Rendering")]
        public float lineWidth = 1f;
        public Material material;
        public bool overrideLineColor = false;
        public Color lineColor = Color.white;

        private LineRenderer lr;

        private void OnValidate() => DrawArc();
        private void Awake() => DrawArc();

        /// <summary>Update the arc width immediately (field + LineRenderer).</summary>
        public void SetLineWidth(float width)
        {
            lineWidth = Mathf.Max(0f, width);
            ApplyLineWidth();
        }

        /// <summary>Rebuild the arc. Call this after changing the settings at runtime.</summary>
        public void UpdateArc() => DrawArc();

        private void LateUpdate() => ApplyLineWidth();

        private void ApplyLineWidth()
        {
            EnsureLineRenderer();
            // LineRenderer width is in world units, so scale it to match the model size.
            Vector3 s = transform.lossyScale;
            float scale = (Mathf.Abs(s.x) + Mathf.Abs(s.y) + Mathf.Abs(s.z)) / 3f;
            lr.startWidth = lr.endWidth = lineWidth * scale;
        }

        private void EnsureLineRenderer()
        {
            if (lr == null) lr = GetComponent<LineRenderer>();
            if (lr == null) lr = gameObject.AddComponent<LineRenderer>();
        }

        private void DrawArc()
        {
            EnsureLineRenderer();

            totalAngle = Mathf.Clamp(totalAngle, 0f, 360f);
            segments = Mathf.Max(1, segments);
            radius = Mathf.Max(0f, radius);
            lineWidth = Mathf.Max(0f, lineWidth);

            // Never loop: that would connect the last point back to the first.
            lr.loop = false;
            lr.useWorldSpace = false;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ApplyLineWidth();

            if (material != null) lr.material = material;

            lr.startColor = lr.endColor = overrideLineColor
                ? lineColor
                : (material != null ? material.color : Color.white);

            if (totalAngle <= 0f)
            {
                lr.positionCount = 0;
                return;
            }

            // Include both endpoints, but do not add a closing point.
            lr.positionCount = segments + 1;

            float step = totalAngle / segments;
            for (int i = 0; i <= segments; i++)
            {
                float angle = startAngle + step * i;
                lr.SetPosition(i, PointOnCircle(angle, radius));
            }
        }

        private static Vector3 PointOnCircle(float angleDegrees, float radius)
        {
            float rad = angleDegrees * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(rad) * radius, 0f, Mathf.Sin(rad) * radius);
        }
    }
}
