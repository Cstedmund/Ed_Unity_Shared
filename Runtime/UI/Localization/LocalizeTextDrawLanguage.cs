// Last edited: 2026-10-27
using TexDrawLib;

namespace Porkychopie {
    public class LocalizeTextDrawLanguage : LocalizeLanguage {

        //protected TEXDraw tEXDraw;
        protected override void Awake() {
            base.Awake();
            tEXDraw = GetComponent<TEXDraw>();
        }

        protected override void OnValidate() {
            base.OnValidate();
            tEXDraw = GetComponent<TEXDraw>();
            if (tEXDraw != null)
                m_EnglishContent = tEXDraw.text;
        }

    }
}
