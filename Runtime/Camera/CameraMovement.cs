// Last edited: 2026-12-18
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Porkychopie {
    public class CameraMovement : MonoBehaviour {

        #region Inspector
        [Header("Target")]
        public Transform player;

        [Header("Shared")]
        [UnityEngine.Tooltip("Axis the camera turns to face on a press, then orbits while that press is dragged. Falls back to Planet-Sun when left empty.")]
        public Transform orbitAxis;
        [UnityEngine.Tooltip("Pitch stops here instead of flipping over the pole")]
        public float maxPitch = 89f;
        [UnityEngine.Tooltip("Lock the camera to always face the orbit axis")]
        public bool alwaysFaceAxis = false;
        Transform preOrbitAxis;
        bool faceAxisTweenPending;

        public void SetAlwaysFaceAxis(bool value) {
            if (!value) {
                alwaysFaceAxis = false;
                faceAxisTweenPending = false;
                return;
            }
            FaceAxisThen(() => {
                preOrbitAxis = orbitAxis;
                alwaysFaceAxis = true;
            });
        }

        public void SetAlwaysFaceAxis() => SetAlwaysFaceAxis(!alwaysFaceAxis);

        [Header("Keyboard and mouse profile")]
        public InputSettingProfile keyboardProfile = new InputSettingProfile {
            moveSpeed = 5f,
            rotateSpeed = 60f,
            tiltSpeed = 60f,
            orbitRotateSpeed = 60f,
            orbitTiltSpeed = 60f,
            panSpeed = 10f
        };
        [UnityEngine.Tooltip("Q lowers, E and R raise. Keyboard only.")]
        public float verticalSpeed = 3f;
        [UnityEngine.Tooltip("Hold Shift to multiply travel and scroll. Keyboard only.")]
        public float sprintMultiplier = 3f;
        [UnityEngine.Tooltip("World units travelled per scroll notch. Mouse wheel only.")]
        public float scrollStep = 10f;

        [Header("Touch profile")]
        public InputSettingProfile touchProfile = new InputSettingProfile {
            moveSpeed = 5f,
            rotateSpeed = 1200f,
            tiltSpeed = 1200f,
            orbitRotateSpeed = 1200f,
            orbitTiltSpeed = 1200f,
            panSpeed = 10f
        };
        [UnityEngine.Tooltip("World units travelled per screen height of pinch spread, scaled by distance to the axis.")]
        public float pinchZoom = 1f;

        [Header("Smoothing")]
        [UnityEngine.Tooltip("Seconds of low-pass on look and orbit input. 0 turns smoothing off, higher feels calmer.")]
        public float lookSmoothing = 0.05f;
        [UnityEngine.Tooltip("Seconds of low-pass on wheel and pinch travel. 0 turns smoothing off, higher glides longer.")]
        public float zoomSmoothing = 0.09f;
        [UnityEngine.Tooltip("Look deltas below this many pixels per frame are dropped as finger tremor. 0 keeps everything.")]
        public float lookDeadZone = 0.75f;

        [Header("Touch Input")]
        [UnityEngine.Tooltip("Reference to TouchGestureInput component")]
        public TouchGestureInput touchInput;
        #endregion

        #region Camera state
        float yaw;
        float pitch;
        #endregion

        #region Smoothing state
        Vector2 pendingLook;
        float pendingZoom;
        bool orbitGliding;
        #endregion

        #region Input accumulators
        Vector2 keyMove;
        float keyVertical;
        Vector2 touchMove;

        Vector2 mouseLook;
        Vector2 touchLook;
        bool mouseOrbit;
        bool touchOrbit;

        Vector2 mousePan;
        Vector2 touchPan;

        float scrollNotches;
        float touchZoom;
        #endregion

        #region Cross-frame bookkeeping
        bool leftPressOverUI;
        bool rightPressOverUI;
        bool middlePressOverUI;
        float scrollUnitsPerNotch = 1f;
        bool scrollScaleKnown;

        static readonly List<RaycastResult> uiHits = new();
        #endregion

        #region Public
        public void SetOrbitAxis(Transform target) {
            orbitAxis = target;
        }

        public void LookAtOrbit() => LookAtOrbit(null);

        public void LookAtOrbit(Action callback) {
            if (orbitAxis == null) {
                callback?.Invoke();
                return;
            }
            transform.LeanLookAt(orbitAxis, 1f, Vector3.up, callback);
        }

        public void ZoomToOrbit() {
            if (orbitAxis == null) return;
            transform.LeanZoomToFit(orbitAxis, 1f, 0);
        }
        #endregion

        #region Lifecycle
        void OnValidate() => Initial();

        void Start() {
            if (player == null) player = transform;
            if (orbitAxis == null) orbitAxis = FindSun();
            preOrbitAxis = orbitAxis;

            // Seed the angles from the transform so an already-rotated target is not snapped
            // back to identity on the first drag. Z is dropped on purpose: it stays locked.
            SyncAnglesFromTransform();

            if (touchInput == null) {
                touchInput = FindAnyObjectByType<TouchGestureInput>();
                if (touchInput == null) {
                    GameObject go = new GameObject("TouchGestureInput");
                    touchInput = go.AddComponent<TouchGestureInput>();
                }
            }

            if (touchInput != null) {
                touchInput.OnMoveStick += OnTouchMove;
                touchInput.OnLookDelta += OnTouchLook;
                touchInput.OnPanDelta += OnTouchPan;
                touchInput.OnPinchScale += OnTouchPinch;
                touchInput.OnOrbitStart += OnTouchOrbitStart;
            }
        }

        void OnDestroy() {
            if (touchInput != null) {
                touchInput.OnMoveStick -= OnTouchMove;
                touchInput.OnLookDelta -= OnTouchLook;
                touchInput.OnPanDelta -= OnTouchPan;
                touchInput.OnPinchScale -= OnTouchPinch;
                touchInput.OnOrbitStart -= OnTouchOrbitStart;
            }
        }

        void Update() {
            if (player == null) player = transform;

            // Lean tweens move the transform directly, so the cached angles must follow it.
            // Otherwise the first drag after a zoom snaps back to the pre-tween rotation.
            SyncAnglesFromTransform();

            ReadKeyboard();
            ReadMouse();

            ApplyMove();
            ApplyPan();

            bool lockToAxis = alwaysFaceAxis && orbitAxis != null;
            if (faceAxisTweenPending) {
                // Don't fight the LookAt tween.
                pendingLook = Vector2.zero;
                orbitGliding = false;
            } else if (lockToAxis) {
                // Keep orbit-drag position movement, but let LookAt own rotation.
                if (mouseOrbit || touchOrbit) ApplyLook();
                else {
                    pendingLook = Vector2.zero;
                    orbitGliding = false;
                }
            } else {
                ApplyLook();
            }

            // TouchGestureInput raises its events from its own Update, which may run before or
            // after this one. Clear only after applying, so a finger's delta survives until the
            // next frame regardless of the relative Update order of the two components.
            ClearFrameInput();

            if (lockToAxis) ApplyAlwaysFaceAxis();
        }

        void Initial() {
            if (player == null) player = transform;
        }
        #endregion

        #region Touch Event Handlers
        void OnTouchMove(Vector2 stick) {
            touchMove = stick;
        }

        void OnTouchLook(Vector2 delta) {
            touchLook += delta;
            if (touchInput != null && touchInput.IsOrbiting) {
                touchOrbit = true;
            }
        }

        void OnTouchPan(Vector2 delta) {
            touchPan += delta;
        }

        void OnTouchPinch(float scale) {
            touchZoom += scale * pinchZoom * DistanceToAxis();
        }

        void OnTouchOrbitStart() {
            FocusOrbitAxis();
        }
        #endregion

        #region Read Input
        void ReadKeyboard() {
            keyMove = Vector2.zero;
            keyVertical = 0f;

            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;

            if (keyboard.aKey.isPressed) keyMove.x -= 1f;
            if (keyboard.dKey.isPressed) keyMove.x += 1f;
            if (keyboard.sKey.isPressed) keyMove.y -= 1f;
            if (keyboard.wKey.isPressed) keyMove.y += 1f;

            // Q lowers, E raises (Unity scene view). R also raises for the original Q/R pair.
            if (keyboard.qKey.isPressed) keyVertical -= 1f;
            if (keyboard.eKey.isPressed) keyVertical += 1f;
            if (keyboard.rKey.isPressed) keyVertical += 1f;

            keyMove = Vector2.ClampMagnitude(keyMove, 1f);
        }

        void ReadMouse() {
            Mouse mouse = Mouse.current;
            if (mouse == null) return;

            // A press that starts on UI belongs to the UI: it must not click the camera's
            // axis, orbit, spin or pan, even if the pointer later slides off the canvas.
            if (mouse.leftButton.wasPressedThisFrame) leftPressOverUI = IsPointerOverUI(mouse.position.ReadValue());
            if (mouse.rightButton.wasPressedThisFrame) rightPressOverUI = IsPointerOverUI(mouse.position.ReadValue());
            if (mouse.middleButton.wasPressedThisFrame) middlePressOverUI = IsPointerOverUI(mouse.position.ReadValue());

            if (mouse.leftButton.wasPressedThisFrame && !leftPressOverUI) FocusOrbitAxis();

            if (mouse.rightButton.isPressed && !rightPressOverUI) {
                mouseLook += mouse.delta.ReadValue();
            } else if (mouse.leftButton.isPressed && !leftPressOverUI) {
                // The left button keeps the axis picked on the press, so dragging it
                // carries the camera around that axis instead of spinning in place.
                mouseLook += mouse.delta.ReadValue();
                mouseOrbit = true;
            }

            if (mouse.middleButton.isPressed && !middlePressOverUI) mousePan += mouse.delta.ReadValue();

            ReadScroll(mouse);
        }

        void ReadScroll(Mouse mouse) {
            float raw = mouse.scroll.ReadValue().y;
            if (raw == 0f) return;

            // The wheel has no press to pin, so it is tested where it points right now: a
            // wheel over a panel scrolls the panel instead of travelling the camera.
            if (IsPointerOverUI(mouse.position.ReadValue())) return;

            // The Input System defaults to a uniform [-1,1] range per notch, but a build
            // shipping raw wheel deltas reports Windows' 120 per notch. Sniff the layout
            // once from the first large value so both end up on the same step size.
            if (!scrollScaleKnown && Mathf.Abs(raw) >= 60f) {
                scrollScaleKnown = true;
                scrollUnitsPerNotch = 120f;
            }

            scrollNotches = Mathf.Clamp(raw / scrollUnitsPerNotch, -5f, 5f);
        }
        #endregion

        #region Apply Input
        void ApplyMove() {
            Keyboard keyboard = Keyboard.current;
            float boost = keyboard != null && keyboard.leftShiftKey.isPressed ? sprintMultiplier : 1f;

            // Each stick travels with its own profile. They are applied one after the other
            // rather than merged, because the keyboard and the finger never share a speed once
            // the two profiles are tuned apart.
            ApplyHorizontalMove(keyMove, keyboardProfile.moveSpeed, boost);
            ApplyHorizontalMove(touchMove, touchProfile.moveSpeed, 1f);

            // Q / E is world up, so it keeps working no matter how the camera is pitched.
            if (keyVertical != 0f) {
                player.position += Vector3.up * keyVertical * verticalSpeed * boost * Time.deltaTime;
            }

            // Wheel and pinch are one-shot nudges rather than held keys, so they displace the
            // camera directly instead of being scaled by frame time. Both ride the local Z axis
            // as W / S, so they travel where the camera is already pointing. Only the wheel
            // answers to Shift. The raw nudge is buffered and drained over a few frames so a
            // jumpy wheel or a jittering pinch reads as one smooth glide, while the total
            // travel is still exactly the sum of what was asked for.
            float zoom = scrollNotches * scrollStep * boost + touchZoom;
            float zoomStep = Drain(ref pendingZoom, zoom, zoomSmoothing);
            if (zoomStep != 0f) {
                player.position += player.localRotation * Vector3.forward * zoomStep;
            }
        }

        void ApplyHorizontalMove(Vector2 move, float speed, float boost) {
            if (move == Vector2.zero) return;

            if (move.sqrMagnitude > 1f) move.Normalize();

            // Travel stays in the camera's own XZ plane, so it follows where the camera looks.
            Vector3 heading = player.localRotation * new Vector3(move.x, 0f, move.y);
            if (heading.sqrMagnitude > 0f) {
                player.position += heading.normalized * speed * boost * Time.deltaTime;
            }
        }

        void ApplyPan() {
            ApplyPanAxis(mousePan, keyboardProfile.panSpeed);
            ApplyPanAxis(touchPan, touchProfile.panSpeed);
        }

        void ApplyPanAxis(Vector2 pixels, float speed) {
            if (pixels == Vector2.zero) return;

            // Scaling by the distance to the axis keeps panning usable at every zoom: one
            // screen height of drag covers roughly as much scene as the camera can see from
            // there, whether it sits 10 units from the Sun or a thousand.
            float scale = speed * Mathf.Max(1f, DistanceToAxis()) / Mathf.Max(1f, Screen.height);

            // Dragging right pulls the scene right, so the camera travels opposite the
            // cursor. It stays in the camera's own screen plane, like the scene view.
            player.position += player.rotation * new Vector3(-pixels.x, -pixels.y, 0f) * scale;
        }

        void ClearFrameInput() {
            mouseLook = Vector2.zero;
            touchLook = Vector2.zero;
            mousePan = Vector2.zero;
            touchPan = Vector2.zero;
            scrollNotches = 0f;
            touchZoom = 0f;
            mouseOrbit = false;
            touchOrbit = false;
            touchMove = Vector2.zero;
        }

        void ApplyAlwaysFaceAxis() {
            if (!alwaysFaceAxis || orbitAxis == null) return;

            // Axis changed: tween to the new target once, then resume the per-frame lock.
            if (preOrbitAxis != orbitAxis && !faceAxisTweenPending) {
                faceAxisTweenPending = true;
                LookAtOrbit(() => {
                    preOrbitAxis = orbitAxis;
                    faceAxisTweenPending = false;
                });
            }

            if (!faceAxisTweenPending)
                player.LookAt(orbitAxis);
        }

        // Rebuilt from pitch + yaw every frame rather than accumulated with Rotate(), so Z is
        // structurally pinned to 0 and cannot accumulate roll, matching the editor camera.
        void ApplyLook() {
            Vector2 turn = Turn(mouseLook, keyboardProfile, mouseOrbit, lookDeadZone);
            turn += Turn(touchLook, touchProfile, touchOrbit, lookDeadZone);

            // The raw drag is buffered and drained over a few frames, and every frame sends in
            // only a slice of it. Because each slice is rounded the same way, a finger that
            // wobbles by a pixel still turns at the average rate instead of snapping to it,
            // while the total turn of a gesture is preserved. That is what removes the shake
            // without making the camera feel like it is moving through treacle.
            Vector2 step = Drain(ref pendingLook, turn, lookSmoothing);

            bool orbiting = (mouseOrbit || touchOrbit) && orbitAxis != null;
            if (orbiting) orbitGliding = true;

            if (step != Vector2.zero) {
                Quaternion before = player.rotation;

                yaw += step.x;
                pitch = Mathf.Clamp(pitch - step.y, -maxPitch, maxPitch);
                player.rotation = Quaternion.Euler(pitch, yaw, 0f);

                // Orbit by rotating the current offset with the same turn. If the camera was
                // aimed at the axis it stays aimed; if a zoom tween left it slightly off, it
                // keeps that offset instead of snapping back on the first drag.
                if (orbitAxis != null && (orbiting || orbitGliding)) {
                    Quaternion delta = player.rotation * Quaternion.Inverse(before);
                    Vector3 offset = player.position - orbitAxis.position;
                    player.position = orbitAxis.position + delta * offset;
                }
            } else if (!orbiting) {
                orbitGliding = false;
            }
        }

        // Turns one source's drag into yaw and pitch with that source's own profile, so the
        // mouse and the finger can run at completely different rates in the same frame.
        static Vector2 Turn(Vector2 delta, InputSettingProfile profile, bool orbit, float deadZone) {
            if (delta == Vector2.zero) return Vector2.zero;

            // Sub-pixel tremor is dropped here rather than smoothed away later, so a resting
            // finger never nudges the camera at all.
            if (deadZone > 0f && delta.sqrMagnitude < deadZone * deadZone) return Vector2.zero;

            // Pointer deltas are pixel counts for this frame, not rates: the Input System
            // accumulates them across the frame and clears them at the next one, so they
            // already carry how long the drag lasted. Scaling by deltaTime on top would
            // integrate a second time and make the same drag turn less the higher the
            // frame rate runs.
            float scale = 1f / Mathf.Max(1f, Screen.height);
            float yawSpeed = orbit && profile.orbitRotateSpeed > 0f ? profile.orbitRotateSpeed : profile.rotateSpeed;
            float tiltSpeed = orbit && profile.orbitTiltSpeed > 0f ? profile.orbitTiltSpeed : profile.tiltSpeed;

            return new Vector2(delta.x * yawSpeed * scale, delta.y * tiltSpeed * scale);
        }

        // Adds this frame's request to the buffer, then hands back one time-sliced portion of
        // it. Positive time constant means an exponential ease-out that drains the buffer over
        // roughly that many seconds; zero (or less) passes the request through untouched. The
        // remainder is snapped to zero below an epsilon so the buffer really ends, which lets
        // OrbitGliding switch off and releases the camera back to pan and WASD.
        const float DrainEpsilon = 1e-4f;

        Vector2 Drain(ref Vector2 pending, Vector2 request, float timeConstant) {
            pending += request;
            if (timeConstant <= 0f) {
                Vector2 all = pending;
                pending = Vector2.zero;
                return all;
            }

            float slice = 1f - Mathf.Exp(-Time.deltaTime / timeConstant);
            Vector2 step = pending * slice;
            pending -= step;
            if (pending.sqrMagnitude < DrainEpsilon * DrainEpsilon) pending = Vector2.zero;
            return step;
        }

        float Drain(ref float pending, float request, float timeConstant) {
            pending += request;
            if (timeConstant <= 0f) {
                float all = pending;
                pending = 0f;
                return all;
            }

            float slice = 1f - Mathf.Exp(-Time.deltaTime / timeConstant);
            float step = pending * slice;
            pending -= step;
            if (Mathf.Abs(pending) < DrainEpsilon) pending = 0f;
            return step;
        }
        #endregion

        #region Helpers
        // Raycasts one screen position through every GraphicRaycaster in the scene instead of
        // asking the EventSystem which pointer it considers current. That way the answer is
        // the same for the mouse and for each individual finger.
        static bool IsPointerOverUI(Vector2 screenPosition) {
            EventSystem events = EventSystem.current;
            if (events == null) return false;

            PointerEventData pointer = new PointerEventData(events) { position = screenPosition };
            uiHits.Clear();
            events.RaycastAll(pointer, uiHits);
            bool overUI = uiHits.Count > 0;
            uiHits.Clear();
            return overUI;
        }

        static Transform FindSun() {
            GameObject sun = GameObject.Find("#sun_obj");
            return sun != null ? sun.transform : null;
        }

        // Pan and pinch both scale with this, so they keep their feel whether the camera sits
        // next to the Sun or out past Neptune. Before an axis is picked the Sun is at the
        // origin anyway, so the distance to the world origin is the same thing.
        float DistanceToAxis() {
            return orbitAxis != null
                ? Vector3.Distance(player.position, orbitAxis.position)
                : player.position.magnitude;
        }

        // Picks the axis a left-drag orbits around. The old re-aim is deliberately gone:
        // re-aiming here made the first click snap back after a zoom tween.
        void FocusOrbitAxis() {
            if (orbitAxis == null) orbitAxis = FindSun();
        }

        void FaceAxisThen(Action onComplete) {
            if (orbitAxis == null) {
                onComplete?.Invoke();
                return;
            }

            // Disable the lock while tweening, otherwise Update fights the tween every frame.
            alwaysFaceAxis = false;
            faceAxisTweenPending = true;
            LookAtOrbit(() => {
                faceAxisTweenPending = false;
                onComplete?.Invoke();
            });
        }

        // Keeps the cached angles in sync when something else (a Lean tween) moves the camera.
        void SyncAnglesFromTransform() {
            Vector3 euler = player.eulerAngles;
            yaw = euler.y;
            pitch = Mathf.Repeat(euler.x + 180f, 360f) - 180f;
        }
        #endregion

        #region Types
        [System.Serializable]
        public struct InputSettingProfile {
            [UnityEngine.Tooltip("World units of travel per second at full stick deflection")]
            public float moveSpeed;
            [UnityEngine.Tooltip("Degrees turned per screen height of horizontal drag")]
            public float rotateSpeed;
            [UnityEngine.Tooltip("Degrees turned per screen height of vertical drag")]
            public float tiltSpeed;
            [UnityEngine.Tooltip("Yaw while orbiting. 0 keeps Rotate Speed")]
            public float orbitRotateSpeed;
            [UnityEngine.Tooltip("Pitch while orbiting. 0 keeps Tilt Speed")]
            public float orbitTiltSpeed;
            [UnityEngine.Tooltip("Pan gain: a screen height of drag moves this many times the distance to the axis")]
            public float panSpeed;
        }
        #endregion
    }
}
