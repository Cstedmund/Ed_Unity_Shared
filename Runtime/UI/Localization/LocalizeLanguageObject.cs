// Last edited: 2026-10-27
using UnityEngine;

namespace Porkychopie {
    public class LocalizeLanguageObject : MonoBehaviour {

        protected virtual void OnValidate() => ApplyLocale(GameManager.debugEditorLocale);

        protected virtual void OnEnable() {
            if (GameManager.Instance != null)
                GameManager.Instance.OnLanguageChanged += ApplyLocale;
        }

        protected virtual void OnDisable() {
            if (GameManager.Instance != null)
                GameManager.Instance.OnLanguageChanged -= ApplyLocale;
        }

        // Start is called before the first frame update
        protected virtual void Start() {
            ApplyLocale(GameManager.debugEditorLocale);
        }

        public virtual void ApplyLocale(GameManager.Locale target) {
            foreach (Transform child in transform) {
                if (child.gameObject.name.Contains("_en")) {
                    child.gameObject.SetActive(target == GameManager.Locale.en);
                } else if (child.gameObject.name.Contains("_zh")) {
                    child.gameObject.SetActive(target == GameManager.Locale.zh);
                } else {
                    //child.gameObject.SetActive(false);
                }
            }
        }

        public virtual void ToggleBoard() {
            foreach (Transform child in transform) {
                if (child.gameObject.name.Contains("_en") && GameManager.debugEditorLocale == GameManager.Locale.en) {
                    child.gameObject.SetActive(!child.gameObject.activeSelf);
                }
                if (child.gameObject.name.Contains("_zh") && GameManager.debugEditorLocale == GameManager.Locale.zh) {
                    child.gameObject.SetActive(!child.gameObject.activeSelf);
                }
            }
        }
        public virtual void ToogleBoardSwitch(bool opt) {
            foreach (Transform child in transform) {
                if (child.gameObject.name.Contains("_en") && GameManager.debugEditorLocale == GameManager.Locale.en) {
                    child.gameObject.SetActive(opt);
                }
                if (child.gameObject.name.Contains("_zh") && GameManager.debugEditorLocale == GameManager.Locale.zh) {
                    child.gameObject.SetActive(opt);

                }
            }
        }

        public virtual void ToggleText() {
            foreach (Transform child in transform) {
                if (child.gameObject.name.Contains("_en") && GameManager.debugEditorLocale == GameManager.Locale.en) {
                    child.GetComponentInChildren<SwapText>().ToggleText();
                }
                if (child.gameObject.name.Contains("_zh") && GameManager.debugEditorLocale == GameManager.Locale.zh) {
                    child.GetComponentInChildren<SwapText>().ToggleText();
                }
            }
        }
    }
}
