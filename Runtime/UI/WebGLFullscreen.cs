// Last edited: 2026-10-27
using System.Runtime.InteropServices;
using UnityEngine;

namespace Porkychopie {
    /// <summary>
    /// WebGL fullscreen helper. Wire any of the public methods to a UI Button's OnClick.
    /// <see cref="EnterFullscreen"/> only enters, <see cref="ExitFullscreen"/> only exits, and
    /// <see cref="ToggleFullscreen"/> switches between the two based on the current state.
    /// </summary>
    public class WebGLFullscreen : MonoBehaviour {

        [UnityEngine.Tooltip("Disable this GameObject on iPhone/iPad, where fullscreen is not available")]
        [SerializeField] bool disableOnIOS = true;

    #if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void WebGLFullscreenEnter();
        [DllImport("__Internal")] static extern void WebGLFullscreenExit();
        [DllImport("__Internal")] static extern int WebGLFullscreenIsFullscreen();
    #endif

        void Start() {
            if (disableOnIOS && IsIOS) gameObject.SetActive(false);
        }

        /// <summary>True on iPhone/iPad/iPod, where the browser has no page Fullscreen API.</summary>
        public bool IsIOS => EdUtil.IsIOSBrowser();

        /// <summary>True while the page is in fullscreen (always false outside WebGL builds).</summary>
        public bool IsFullscreen {
            get {
    #if UNITY_WEBGL && !UNITY_EDITOR
                return WebGLFullscreenIsFullscreen() != 0;
    #else
                return Screen.fullScreen;
    #endif
            }
        }

        /// <summary>Switches: enters fullscreen when windowed, exits it when already fullscreen.</summary>
        public void ToggleFullscreen() {
    #if UNITY_WEBGL && !UNITY_EDITOR
            if (WebGLFullscreenIsFullscreen() != 0) WebGLFullscreenExit();
            else WebGLFullscreenEnter();
    #endif
        }

        /// <summary>Enters fullscreen. Must be called from a user gesture (e.g. a button click).</summary>
        public void EnterFullscreen() {
    #if UNITY_WEBGL && !UNITY_EDITOR
            WebGLFullscreenEnter();
    #endif
        }

        /// <summary>Leaves fullscreen. Does not need a user gesture.</summary>
        public void ExitFullscreen() {
    #if UNITY_WEBGL && !UNITY_EDITOR
            WebGLFullscreenExit();
    #endif
        }
    }
}
