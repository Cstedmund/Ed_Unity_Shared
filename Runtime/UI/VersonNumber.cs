// Last edited: 2026-10-27
using TMPro;
using UnityEngine;

namespace Porkychopie {
    public class VersonNumber : MonoBehaviour
    {
        public string prefix = "v";
        public string subfix = "";

        public TextMeshProUGUI versionText;

        void Initial() {
            versionText=GetComponentInChildren<TextMeshProUGUI>();
            versionText.text = prefix + Application.version + subfix;
        }
        private void OnValidate() {
            Initial();
        }
        void Start()
        {
            Initial();
        }

    }
}
