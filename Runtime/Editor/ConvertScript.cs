// Last edited: 2026-10-27
using NaughtyAttributes;
using System.Collections.Generic;
using TexDrawLib;
using TMPro;
using UnityEngine;

namespace Porkychopie {
    public class ConvertScript : MonoBehaviour
    {
        string content;
        public List<GameObject> allColName = new();

        [Button]
        public void ClearList() {
            allColName.Clear();
        }

        [Button]
        public void ConvertAllTexDrawToTMP() {
            foreach (var obj in allColName) {
                CopyContent(obj);
                RemoveTexDraw(obj);
                ConvertTexDrawToTMP(obj);
            }
        }
        [Button]
        public void ConvertAllTMPToTexDraw() {
            foreach (var obj in allColName) {
                CopyContent(obj);
                RemoveTMP(obj);
                ConvertTexDrawToTexDraw(obj);
            }
        }


        public void CopyContent(GameObject obj) {
            content = "";
            if(obj.TryGetComponent<TexDrawLib.TEXDraw>(out TEXDraw texCom))
                content = texCom.text;
            else if(obj.TryGetComponent<TextMeshProUGUI>(out TextMeshProUGUI tmpCom))
                content = tmpCom.text;
        }
        public void RemoveTexDraw(GameObject obj) {
            DestroyImmediate(obj.GetComponent<TexDrawLib.TEXDraw>());
        }

        public void ConvertTexDrawToTMP(GameObject obj) {
            obj.AddComponent<TMPro.TextMeshProUGUI>().text = content;
        }

        public void RemoveTMP(GameObject obj) {
            DestroyImmediate(obj.GetComponent<TextMeshProUGUI>());
        }

        public void ConvertTexDrawToTexDraw(GameObject obj) {
            obj.AddComponent<TexDrawLib.TEXDraw>().text = content;
        }
    }
}
