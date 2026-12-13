// Last edited: 2026-10-27
using UnityEngine;

namespace Porkychopie {
    public class DelayEnable : MonoBehaviour {
        private void OnEnable() {
            Debug.Log("TexDrawUIDelayEnable: OnEnable called, starting coroutine to enable TEXDraw after delay.");
        }
    }
}
