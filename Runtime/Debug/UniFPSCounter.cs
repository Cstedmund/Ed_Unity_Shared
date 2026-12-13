// Last edited: 2026-10-27
using UnityEngine;

namespace Porkychopie {
    /// <summary>
    /// ~  Fps counter for unity  ~
    /// Brief : Calculate the FPS and display it on the screen
    /// HowTo : Attach this script to an active GameObject and switch on
    ///         <see cref="GameManager.debugOn"/>.
    /// Note  : IMGUI draws in canvas pixel space, while <see cref="Screen.currentResolution"/>
    ///         reports the browser window size in a WebGL build. Mixing the two puts the
    ///         counter off screen, so everything below is derived from
    ///         <see cref="Screen.width"/>/<see cref="Screen.height"/>.
    /// </summary>
    public class UniFPSCounter : MonoBehaviour {
        // for ui.
        private int screenLongSide;
        private Rect boxRect;
        private GUIStyle style = new GUIStyle();
        private string frameRateText = "-- fps";

        // for fps calculation.
        private int frameCount;
        private float elapsedTime;
        private double frameRate;

        /// <summary>
        /// Only draw while a GameManager exists and debug is switched on.
        /// </summary>
        private bool DebugEnabled => GameManager.Instance != null && GameManager.Instance.debugOn;

        /// <summary>
        /// Longest canvas edge, which is what the box scales against.
        /// </summary>
        private int LongSide => Mathf.Max(Screen.width, Screen.height);

        /// <summary>
        /// Initialization
        /// </summary>
        private void Awake() {
            style.normal.textColor = Color.white;
            style.alignment = TextAnchor.MiddleCenter;
            UpdateUISize();
        }

        /// <summary>
        /// Monitor changes in resolution and calcurate FPS
        /// </summary>
        private void Update() {
            if (!DebugEnabled) return;
            // FPS calculation. unscaledDeltaTime keeps the reading honest if the
            // simulation is ever paused.
            frameCount++;
            elapsedTime += Time.unscaledDeltaTime;
            if (elapsedTime > 0.5f) {
                frameRate = System.Math.Round(frameCount / elapsedTime, 1, System.MidpointRounding.AwayFromZero);
                frameRateText = frameRate.ToString("0.0") + " fps";
                frameCount = 0;
                elapsedTime = 0;

                // Update the UI size if the resolution has changed
                if (screenLongSide != LongSide) {
                    UpdateUISize();
                }
            }
        }

        /// <summary>
        /// Resize the UI according to the screen resolution
        /// </summary>
        private void UpdateUISize() {
            screenLongSide = LongSide;
            var rectLongSide = screenLongSide / 10;
            var safeArea = Screen.safeArea;
            boxRect = new Rect(
                Screen.width - (safeArea.x + safeArea.width),
                Screen.height - (safeArea.y + safeArea.height),
                rectLongSide,
                rectLongSide / 3);
            style.fontSize = Mathf.Max(1, Mathf.RoundToInt(screenLongSide / 36.8f));
        }

        /// <summary>
        /// Display FPS
        /// </summary>
        private void OnGUI() {
            if (!DebugEnabled) return;
            GUI.Box(boxRect, "");
            GUI.Label(boxRect, frameRateText, style);
        }
    }
}
