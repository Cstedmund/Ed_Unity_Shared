// Last edited: 2026-10-27
using TMPro;
using UnityEngine;

namespace Porkychopie {
    public class SwapText : MonoBehaviour {
        [SerializeField]
        [Multiline(2)]
        protected string m_Content1;
        [SerializeField]
        [Multiline(2)]
        protected string m_Content2;

        protected TextMeshProUGUI textMeshProUGUI;
        protected TextMeshPro textMeshPro;
        private bool _pressedFlag = false;

        protected virtual void Awake() {
            textMeshProUGUI = GetComponent<TextMeshProUGUI>();
            textMeshPro = GetComponent<TextMeshPro>();
        }

        protected virtual void Start() {
            if (textMeshProUGUI != null)
                textMeshProUGUI.text = m_Content1;
            if (textMeshPro != null)
                textMeshPro.text = m_Content1;
        }

        public void ToggleText() {
            _pressedFlag = !_pressedFlag;
            if (_pressedFlag) {
                textMeshProUGUI.text = m_Content2;
            } else {
                textMeshProUGUI.text = m_Content1;
            }
        }

        public void SwitchText(bool opt) {
            if (_pressedFlag == opt) return;
            _pressedFlag = opt;
            if (_pressedFlag) {
                textMeshProUGUI.text = m_Content2;
            } else {
                textMeshProUGUI.text = m_Content1;
            }
        }
    }
}
