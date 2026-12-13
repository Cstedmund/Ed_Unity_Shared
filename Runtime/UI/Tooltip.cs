// Last edited: 2026-10-27
using TMPro;
using TexDrawLib;
using TexDrawLib.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Porkychopie {
    [RequireComponent(typeof(Button))]
    public class Tooltip : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler {

        [SerializeField] GameObject m_Tooltip;
        [UnityEngine.Tooltip("Off: the tooltip follows every hover. On: it only appears while the Button is disabled, so it can explain why the button does nothing.")]
        [SerializeField] bool m_ShowOnlyWhenDisabled;
        [UnityEngine.Tooltip("On: only hover the rendered text glyphs (TEXDraw or TextMeshPro). Off: the whole text box counts, including its empty space.")]
        [SerializeField] bool m_RequireTextHit;

        [SerializeField] Vector3 m_ToolTipOffset = new Vector3(-50, 100, 0);

        [SerializeField][Multiline] string m_ToolTipText_en = "this is eng tooltip";
        [SerializeField][Multiline] string m_ToolTipText_zh = "this is zh tooltip";

        public GameObject toolTip {
            get { return m_Tooltip; }
            set { m_Tooltip = value; }
        }

        public string ToolTipText_en {
            get { return m_ToolTipText_en; }
            set { m_ToolTipText_en = value; }
        }

        public string ToolTipText_zh {
            get { return m_ToolTipText_zh; }
            set { m_ToolTipText_zh = value; }
        }

        bool m_EnteredButton;
        bool m_OnText;
        TextMeshProUGUI m_TooltipText;
        TEXDraw m_TexDraw;
        TMP_Text m_Text;
        Canvas m_Canvas;

        void Start() {
            m_TooltipText = m_Tooltip.GetComponentInChildren<TextMeshProUGUI>();
            m_TexDraw = GetComponent<TEXDraw>();
            m_Text = GetComponent<TMP_Text>();
            m_Canvas = GetComponentInParent<Canvas>();
        }

        void Update() {
            if (!m_EnteredButton || m_Tooltip == null) return;

            // The pointer can sit inside a large text box while missing the short sentence in
            // it, so each frame checks the actual glyph mesh instead of the whole RectTransform.
            if (m_RequireTextHit) {
                bool onText = IsPointerOverText(PointerPosition());
                if (onText != m_OnText) {
                    m_OnText = onText;
                    if (onText) SetTooltipText();
                    m_Tooltip.SetActive(onText);
                }
            }

            if (!m_RequireTextHit || m_OnText)
                m_Tooltip.transform.position = PointerPosition() + m_ToolTipOffset;
        }

        // Screen pixels, which is what a Screen Space - Overlay canvas expects in
        // transform.position. Mouse first, then the primary touch, so the tooltip still
        // follows a finger on touch devices.
        static Vector3 PointerPosition() {
            Mouse mouse = Mouse.current;
            if (mouse != null) return mouse.position.ReadValue();

            Touchscreen touchscreen = Touchscreen.current;
            if (touchscreen != null) return touchscreen.primaryTouch.position.ReadValue();

            return Vector3.zero;
        }

        public void OnPointerEnter(PointerEventData eventData) {
            if (m_Tooltip == null) return;

            bool show = true;
            if (m_ShowOnlyWhenDisabled && TryGetComponent(out Button button)) show = !button.interactable;

            m_EnteredButton = show;

            if (show && m_RequireTextHit) {
                // Wait for Update: entering the box is not the same as entering the text.
                m_OnText = false;
                m_Tooltip.SetActive(false);
                return;
            }

            m_OnText = true;
            m_Tooltip.SetActive(show);
            if (show) SetTooltipText();
        }

        public void OnPointerExit(PointerEventData eventData) {
            m_EnteredButton = false;
            m_OnText = false;

            if (m_Tooltip != null) m_Tooltip.SetActive(false);
        }

        void SetTooltipText() {
            if (m_TooltipText != null)
                m_TooltipText.text = GameManager.Instance.locale == GameManager.Locale.en ? m_ToolTipText_en : m_ToolTipText_zh;
        }

        // Tests the pointer against the glyphs actually drawn, so spaces and the unused part
        // of the rect do not count as a hover. Falls back to the whole box before the text
        // has been rendered, which keeps the tooltip usable on the very first frame.
        bool IsPointerOverText(Vector2 screenPoint) {
            if ((m_TexDraw == null || m_TexDraw.orchestrator == null) && m_Text == null) return true;

            var rectTransform = (RectTransform)transform;
            Camera eventCamera = null;
            if (m_Canvas != null && m_Canvas.renderMode != RenderMode.ScreenSpaceOverlay)
                eventCamera = m_Canvas.worldCamera;

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screenPoint, eventCamera, out Vector2 local))
                return false;

            if (m_TexDraw != null && m_TexDraw.orchestrator != null)
                return IsLocalPointOverTexDraw(local);

            return IsLocalPointOverTextMeshPro(local);
        }

        bool IsLocalPointOverTexDraw(Vector2 local) {
            // TEXDraw positions are centred on the rect, while the point is relative to the pivot.
            local -= ((RectTransform)transform).rect.center;

            var state = m_TexDraw.orchestrator.rendererState;
            if (state == null || state.vertexes == null) return true;

            bool anyGlyph = false;
            foreach (FillHelper fill in state.vertexes) {
                var positions = fill.m_Positions;
                var indices = fill.m_Indicies;
                if (positions.Count == 0) continue;
                anyGlyph = true;

                for (int i = 0; i + 2 < indices.Count; i += 3) {
                    Vector2 a = positions[indices[i]];
                    Vector2 b = positions[indices[i + 1]];
                    Vector2 c = positions[indices[i + 2]];
                    if (PointInTriangle(local, a, b, c)) return true;
                }
            }

            return !anyGlyph;
        }

        bool IsLocalPointOverTextMeshPro(Vector2 local) {
            var info = m_Text.textInfo;
            if (info == null || info.meshInfo == null) return true;

            bool anyTriangle = false;
            for (int m = 0; m < info.materialCount && m < info.meshInfo.Length; m++) {
                var vertices = info.meshInfo[m].vertices;
                var triangles = info.meshInfo[m].triangles;
                int vertexCount = info.meshInfo[m].vertexCount;
                if (vertices == null || triangles == null) continue;

                for (int i = 0; i + 2 < triangles.Length; i += 3) {
                    int i0 = triangles[i];
                    int i1 = triangles[i + 1];
                    int i2 = triangles[i + 2];
                    if (i0 >= vertexCount || i1 >= vertexCount || i2 >= vertexCount) continue;

                    anyTriangle = true;
                    if (PointInTriangle(local, vertices[i0], vertices[i1], vertices[i2])) return true;
                }
            }

            return !anyTriangle;
        }

        static bool PointInTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c) {
            // Zero-area triangles are unused padding in TMP's preallocated mesh.
            if (Mathf.Abs(Cross(b - a, c - a)) < 1e-6f) return false;

            float d1 = Cross(b - a, p - a);
            float d2 = Cross(c - b, p - b);
            float d3 = Cross(a - c, p - c);
            bool hasNeg = d1 < 0f || d2 < 0f || d3 < 0f;
            bool hasPos = d1 > 0f || d2 > 0f || d3 > 0f;
            return !(hasNeg && hasPos);
        }

        static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;
    }
}
