// Last edited: 2026-10-27
using UnityEngine;
using UnityEngine.UI;

namespace Porkychopie {
    public class LocalizeSpriteLinkBtn : MonoBehaviour {
        [SerializeField]
        private GameObject targetButton;
        [SerializeField]
        private Sprite engImg, zhImg;
        [SerializeField]
        private string engURL, zhURL;
        private Button button;
        private Image image;
        private SceneJumpManager sceneJumpManager;

        private void OnEnable() {
            if (GameManager.Instance != null)
                GameManager.Instance.OnLanguageChanged += ApplyLocale;
        }

        private void OnDisable() {
            if (GameManager.Instance != null)
                GameManager.Instance.OnLanguageChanged -= ApplyLocale;
        }

        // Start is called before the first frame update
        void Start() {
            sceneJumpManager = FindAnyObjectByType<SceneJumpManager>();
            targetButton = targetButton == null ? gameObject : targetButton;
            button = targetButton.GetOrAdd<Button>();
            image = targetButton.GetOrAdd<Image>();

            ApplyLocale(GameManager.debugEditorLocale);
            button.onClick.AddListener(() => {
                // Read the locale at click time instead of capturing it, so the destination
                // always matches the language currently on screen.
                sceneJumpManager.CallURL(GameManager.debugEditorLocale == GameManager.Locale.en ? engURL : zhURL);
            });
        }

        public void ApplyLocale(GameManager.Locale target) {
            if (targetButton == null) targetButton = gameObject;
            if (image == null) image = targetButton.GetOrAdd<Image>();
            image.sprite = target == GameManager.Locale.en ? engImg : zhImg;
        }
    }
}
