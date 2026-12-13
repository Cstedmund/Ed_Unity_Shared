// Last edited: 2026-10-27
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;

namespace Porkychopie {
    /// <summary>
    /// Physics-based extension of Unity's UI EventTrigger for 3D colliders. The original
    /// EventTrigger already covers Click / Hover / Press / Release; this adds the gestures it
    /// cannot express — DoubleClick and LongPress. Rays a pointer (mouse / primary touch) from
    /// the camera through a Physics raycast and fires Inspector-wired events per scenario.
    /// </summary>
    public class EventTriggerExt : MonoBehaviour {

        [Flags]
        public enum TriggerType {
            None = 0,
            DoubleClick = 1 << 0,
            LongPress = 1 << 1,
        }

        [Serializable]
        public class Entry {
            [UnityEngine.Tooltip("Scenario triggered when the raycast hits this object")]
            public TriggerType type = TriggerType.DoubleClick;
            [UnityEngine.Tooltip("Seconds the pointer must be held before LongPress fires")]
            public float holdTime = 0.6f;
            [UnityEngine.Tooltip("Inspector event; receives the hit GameObject as its argument")]
            public EdUtil.InspectionFunction function;
        }

        [Header("Raycast")]
        [UnityEngine.Tooltip("Camera used to ray; falls back to Camera.main")]
        [SerializeField] Camera eventCamera;
        [UnityEngine.Tooltip("Only respond when the hit collider is on this object or one of its children")]
        [SerializeField] bool requireSelf = true;
        [SerializeField] LayerMask raycastMask = ~0;
        [SerializeField] float maxDistance = Mathf.Infinity;
        [UnityEngine.Tooltip("Skip the raycast while the pointer is over an interactive UI element (Button, Toggle, ...)")]
        [SerializeField] bool ignoreUI;

        [Header("Timing")]
        [UnityEngine.Tooltip("Max seconds between two clicks to count as a DoubleClick")]
        [SerializeField] float doubleClickInterval = 0.3f;
        [UnityEngine.Tooltip("Movement tolerance (screen px) that still counts as a tap for DoubleClick")]
        [SerializeField] float clickSlop = 15f;

        [Header("Triggers")]
        [SerializeField] List<Entry> triggers = new List<Entry>();

        Camera Cam => eventCamera != null ? eventCamera : Camera.main;

        bool pressing;
        float pressStartTime;
        Vector2 pressStartPos;
        bool longPressFired;
        float lastClickTime = float.MinValue;

        #region Input State
        bool pointerDown;
        bool pointerUp;
        bool held;
        Vector2 pointerPos;

        void ReadPointer() {
            // Read the mouse and touchscreen devices explicitly instead of Pointer.current.
            // With more than one pointer device present (a Windows touchscreen alongside the
            // mouse), Pointer.current can resolve to the wrong device and swallow mouse clicks.
            Mouse mouse = Mouse.current;
            Touchscreen touchscreen = Touchscreen.current;
            TouchControl touch = touchscreen != null ? touchscreen.primaryTouch : null;

            bool touching = touch != null &&
                (touch.press.isPressed || touch.press.wasPressedThisFrame || touch.press.wasReleasedThisFrame);

            if (touching) {
                pointerDown = touch.press.wasPressedThisFrame;
                pointerUp = touch.press.wasReleasedThisFrame;
                held = touch.press.isPressed;
                pointerPos = touch.position.ReadValue();
            } else if (mouse != null) {
                pointerDown = mouse.leftButton.wasPressedThisFrame;
                pointerUp = mouse.leftButton.wasReleasedThisFrame;
                held = mouse.leftButton.isPressed;
                pointerPos = mouse.position.ReadValue();
            } else {
                pointerDown = false;
                pointerUp = false;
                held = false;
            }
        }
        #endregion

        void OnValidate() {
            if (eventCamera == null) eventCamera = Camera.main;
        }

        void Awake() => OnValidate();

        void OnDisable() {
            pressing = false;
            longPressFired = false;
        }

        void Update() {
            ReadPointer();
            UpdatePress();
        }

        #region Detection

        void UpdatePress() {
            if (pointerDown) {
                pressing = true;
                longPressFired = false;
                pressStartPos = pointerPos;
                pressStartTime = Time.unscaledTime;
            }

            if (pressing && held && !longPressFired) {
                foreach (var e in triggers) {
                    if ((e.type & TriggerType.LongPress) != 0 && Time.unscaledTime - pressStartTime >= e.holdTime) {
                        longPressFired = true;
                        if (TryTarget(out RaycastHit hit)) Fire(TriggerType.LongPress, hit.collider.gameObject);
                        break;
                    }
                }
            }

            if (pressing && pointerUp) {
                pressing = false;

                bool hit = TryTarget(out RaycastHit releaseHit);
                bool isTap = hit && !longPressFired && Vector2.Distance(pressStartPos, pointerPos) <= clickSlop;
                if (isTap) {
                    float now = Time.unscaledTime;
                    if (now - lastClickTime <= doubleClickInterval) {
                        Fire(TriggerType.DoubleClick, releaseHit.collider.gameObject);
                        lastClickTime = float.MinValue;
                    } else {
                        lastClickTime = now;
                    }
                }
            }
        }

        bool TryTarget(out RaycastHit hit) {
            hit = default;
            Camera cam = Cam;
            if (cam == null) return false;
            if (ignoreUI && PointerOverInteractiveUI()) return false;

            if (!Physics.Raycast(cam.ScreenPointToRay(pointerPos), out hit, maxDistance, raycastMask)) return false;
            return !requireSelf || hit.collider.transform.IsChildOf(transform);
        }

        readonly List<RaycastResult> uiHits = new List<RaycastResult>();

        // IsPointerOverGameObject() reports true for ANY raycast target under the pointer, so a
        // single full-screen transparent overlay would swallow every 3D click. Only treat the
        // pointer as "over UI" when there is an actual interactive element (Selectable) beneath it.
        bool PointerOverInteractiveUI() {
            EventSystem events = EventSystem.current;
            if (events == null) return false;

            PointerEventData pointer = new PointerEventData(events) { position = pointerPos };
            uiHits.Clear();
            events.RaycastAll(pointer, uiHits);
            for (int i = 0; i < uiHits.Count; i++) {
                if (uiHits[i].gameObject.GetComponentInParent<Selectable>() != null) return true;
            }
            return false;
        }

        void Fire(TriggerType type, GameObject target = null) {
            foreach (var e in triggers) {
                if ((e.type & type) == 0 || e.function == null) continue;
                e.function.value = target;
                e.function.InvokeFunc();
            }
        }

        #endregion
    }
}
