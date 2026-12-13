// Last edited: 2026-10-27
using TexDrawLib;
using TMPro;
using UnityEngine;

namespace Porkychopie {
    public class LocalizeLanguage : MonoBehaviour {
        [SerializeField]
        //[Multiline(2)]
        protected string m_EnglishContent;
        [SerializeField]
        //[Multiline(2)]
        protected string m_ChineseContent;

        protected TextMeshProUGUI textMeshProUGUI;
        protected TextMeshPro textMeshPro;
        protected TEXDraw tEXDraw;

        protected virtual void Awake() {
            textMeshProUGUI = GetComponent<TextMeshProUGUI>();
            textMeshPro = GetComponent<TextMeshPro>();
            tEXDraw = GetComponent<TEXDraw>();
        }

        protected virtual void OnEnable() {
            if (GameManager.Instance != null)
                GameManager.Instance.OnLanguageChanged += ApplyLocale;
                ApplyLocale(GameManager.debugEditorLocale);
        }

        protected virtual void OnDisable() {
            if (GameManager.Instance != null)
                GameManager.Instance.OnLanguageChanged -= ApplyLocale;
        }
        public virtual void ApplyLocale(GameManager.Locale target) {
            var content = target == GameManager.Locale.en ? m_EnglishContent : m_ChineseContent;
            if (textMeshProUGUI != null)
                textMeshProUGUI.text = content;
            if (textMeshPro != null)
                textMeshPro.text = content;
            if (tEXDraw != null)
                tEXDraw.text = content;
        }

        protected virtual void OnValidate() {
            textMeshProUGUI = GetComponent<TextMeshProUGUI>();
            textMeshPro = GetComponent<TextMeshPro>();
            tEXDraw = GetComponent<TEXDraw>();
            if (textMeshProUGUI != null)
                m_EnglishContent = textMeshProUGUI.text;
            if (textMeshPro != null)
                m_EnglishContent = textMeshPro.text;
            if (tEXDraw != null)
                m_EnglishContent = tEXDraw.text;

        }
    }
}
