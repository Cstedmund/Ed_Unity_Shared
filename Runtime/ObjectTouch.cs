using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
#endif

/// <summary>
/// Touch component for a single object.
/// Tracks whether this object is selected and handles rotation, scaling, and panning after selection.
/// Supports both the new Input System and the legacy Input Manager.
/// </summary>
[DisallowMultipleComponent]
public class ObjectTouch : MonoBehaviour {
    [Header("Target")]
    [Tooltip("Leave empty to use this object. The collider may be on a child object.")]
    [SerializeField] private Transform touchTarget;

    [Tooltip("Leave empty to use touchTarget. Rotation, scaling, and panning affect this Transform.")]
    [SerializeField] private Transform manipulationTarget;

    [Header("Detection")]
    [Tooltip("Layers used for the raycast. Default is Everything.")]
    [SerializeField] private LayerMask touchMask = ~0;
    [Tooltip("Leave empty to use Camera.main.")]
    [SerializeField] private Camera touchCamera;

    [Header("Selection")]
    [Tooltip("Only allow one object to be selected at a time.")]
    [SerializeField] private bool singleSelection = true;

    [Header("Tap")]
    [Tooltip("Movement beyond this pixel distance is no longer considered a tap.")]
    [SerializeField] private float tapMaxDistance = 20f;
    [Tooltip("Presses lasting longer than this duration are no longer considered taps.")]
    [SerializeField] private float tapMaxDuration = 0.35f;

    [Header("Manipulation")]
    [SerializeField] private bool enableManipulation = true;

    [Header("Rotation Setup")]
    [Tooltip("Smaller values make rotation faster.")]
    [SerializeField] private float rotationSpeed = 10f;
    [Tooltip("Vertical drag also rotates around X. Disable to only allow yaw (Y axis).")]
    [SerializeField] private bool allowPitchRotation = true;

    [Header("Scaling Setup")]
    [SerializeField] private bool enableScaling = true;
    [Tooltip("Smaller values make scaling slower.")]
    [SerializeField] private float scaleSpeed = 0.003f;
    [Tooltip("Minimum and maximum scale.")]
    [SerializeField] private Vector2 scaleRange = new Vector2(0.1f, 8f);

    [Header("Panning Setup")]
    [Tooltip("Plane the object moves on while two-finger panning.")]
    [SerializeField] private PanAxis panAxis = PanAxis.XY;
    [Tooltip("Two-finger drag pans the object. Smaller values make panning faster.")]
    [SerializeField] private float panSpeed = 500f;
    [Tooltip("Pixels of movement before a two-finger gesture is locked to pan or zoom (they never run together).")]
    [SerializeField] private float twoFingerIntentThreshold = 12f;

    [Header("Reset")]
    [Tooltip("Optional: pressing this button restores the initial position, rotation, and scale.")]
    [SerializeField] private Button resetTransformBtn;

    [Header("Events")]
    public UnityEvent onTouchBegan;
    public UnityEvent onTouchEnded;
    public UnityEvent onTap;

    [Header("Debug")]
    [Tooltip("Log accepted and ignored touches in the Console.")]
    [SerializeField] private bool debugTouch;

    public bool IsTouched { get; private set; }
    public static ObjectTouch Current { get; private set; }

    public enum PanAxis {
        XY,
        XZ,
        YZ
    }

    private enum TwoFingerMode {
        None,
        Pan,
        Zoom
    }

    // Unified touch data to keep Input System differences out of the manipulation logic.
    private enum TouchPhaseEx {
        Began,
        Moved,
        Stationary,
        Ended,
        Canceled
    }

    private struct TouchInfo {
        public int fingerId;
        public Vector2 position;
        public Vector2 deltaPosition;
        public TouchPhaseEx phase;
    }

    private static readonly List<TouchInfo> touchBuffer = new List<TouchInfo>(8);
    private static readonly List<RaycastResult> uiHits = new List<RaycastResult>();

    private int activeFingerId = -1;
    private Vector2 downPosition;
    private float downTime;
    private bool dragged;

    private bool twoFingerSeeded;
    private Vector2 twoFingerMidpoint;
    private float twoFingerSpread;
    private float twoFingerPanTravel;
    private float twoFingerZoomTravel;
    private TwoFingerMode twoFingerMode;

    private Camera cam;
    private bool warnedNoCamera;

    private Vector3 initialLocalPosition;
    private Quaternion initialLocalRotation;
    private Vector3 initialLocalScale;

    private Transform Target => manipulationTarget != null ? manipulationTarget : touchTarget;

    private void Reset() {
        touchTarget = transform;
        touchMask = ~0;
    }

    private void OnValidate() {
        rotationSpeed = Mathf.Max(0.0001f, rotationSpeed);
        panSpeed = Mathf.Max(0.0001f, panSpeed);
        scaleSpeed = Mathf.Max(0.0001f, scaleSpeed);
        twoFingerIntentThreshold = Mathf.Max(0f, twoFingerIntentThreshold);

        if (scaleRange.y < scaleRange.x)
            scaleRange.y = scaleRange.x;
    }

    private void Awake() {
        if (touchTarget == null) touchTarget = transform;
        if (manipulationTarget == null) manipulationTarget = touchTarget;
        if (touchMask.value == 0) touchMask = ~0;

        cam = touchCamera != null ? touchCamera : Camera.main;

        EnsureCollider();
    }

    private void Start() {
        Transform target = Target;
        if (target != null) {
            initialLocalPosition = target.localPosition;
            initialLocalRotation = target.localRotation;
            initialLocalScale = target.localScale;
        }

        if (resetTransformBtn != null)
            resetTransformBtn.onClick.AddListener(ResetAll);
    }

    private void OnDestroy() {
        if (resetTransformBtn != null)
            resetTransformBtn.onClick.RemoveListener(ResetAll);
    }

    private void OnDisable() {
        EndTouch(false);
    }

    private void Update() {
        if (cam == null) cam = touchCamera != null ? touchCamera : Camera.main;

        if (cam == null) {
            if (!warnedNoCamera) {
                Debug.LogWarning("ObjectTouch: No camera found. Assign touchCamera or set Camera.main.", this);
                warnedNoCamera = true;
            }
            return;
        }

        ReadTouches(touchBuffer);

        if (IsTouched) {
            // A true result means control was handed to another finger this frame.
            bool justHandedOver = UpdateActiveTouch();

            if (!justHandedOver && IsTouched && enableManipulation)
                UpdateManipulation();

            return;
        }

        if (touchBuffer.Count == 0) return;

        // Find a finger that began touching this frame.
        for (int i = 0; i < touchBuffer.Count; i++) {
            TouchInfo touch = touchBuffer[i];
            if (touch.phase != TouchPhaseEx.Began) continue;

            if (IsPointerOverUI(touch.position)) {
                if (debugTouch) Debug.Log($"[ObjectTouch] {name}: Touch blocked by UI ({touch.position})", this);
                continue;
            }

            if (!TryHitThis(touch.position, out RaycastHit hit)) {
                if (debugTouch) Debug.Log($"[ObjectTouch] {name}: Raycast missed target ({touch.position})", this);
                continue;
            }

            if (debugTouch) Debug.Log($"[ObjectTouch] {name}: Selected; hit {hit.collider.name}", this);
            BeginTouch(touch);
            break;
        }
    }

    private bool UpdateActiveTouch() {
        if (!TryGetTouch(activeFingerId, out TouchInfo touch)) {
            // If the active finger disappeared, transfer control to another active finger.
            if (TryTakeOverTouch()) return true;

            EndTouch(false);
            return false;
        }

        switch (touch.phase) {
            case TouchPhaseEx.Began:
            case TouchPhaseEx.Moved:
            case TouchPhaseEx.Stationary:
                if ((touch.position - downPosition).sqrMagnitude > tapMaxDistance * tapMaxDistance)
                    dragged = true;
                break;

            case TouchPhaseEx.Ended:
                bool isTap = !dragged
                    && Time.unscaledTime - downTime <= tapMaxDuration
                    && (touch.position - downPosition).sqrMagnitude <= tapMaxDistance * tapMaxDistance;

                // Keep the object selected if another finger is still pressed.
                if (TryTakeOverTouch()) return true;

                EndTouch(isTap);
                break;

            case TouchPhaseEx.Canceled:
                if (TryTakeOverTouch()) return true;

                EndTouch(false);
                break;
        }

        return false;
    }

    /// <summary>
    /// Transfers control to another finger still active on the screen.
    /// This is used after a pinch ends and one finger is released.
    /// </summary>
    private bool TryTakeOverTouch() {
        for (int i = 0; i < touchBuffer.Count; i++) {
            TouchInfo touch = touchBuffer[i];

            if (touch.fingerId == activeFingerId) continue;
            if (touch.phase == TouchPhaseEx.Ended || touch.phase == TouchPhaseEx.Canceled) continue;

            activeFingerId = touch.fingerId;
            downPosition = touch.position;
            downTime = Time.unscaledTime;
            dragged = true; // A transferred finger must not be classified as a tap.

            if (debugTouch) Debug.Log($"[ObjectTouch] {name}: Control transferred to finger {touch.fingerId}", this);
            return true;
        }

        return false;
    }

    private void UpdateManipulation() {
        int activeTouchCount = CountActiveTouches();
        if (activeTouchCount >= 2) {
            UpdateTwoFingerManipulation();
            return;
        }

        ResetTwoFingerGesture();

        // One finger rotates.
        if (!TryGetTouch(activeFingerId, out TouchInfo touch)) return;
        if (touch.phase != TouchPhaseEx.Moved) return;

        float speed = Mathf.Max(rotationSpeed, 0.0001f);
        float yaw = -touch.deltaPosition.x / speed;
        float pitch = allowPitchRotation ? touch.deltaPosition.y / speed : 0f;

        // Rotate around camera axes so drag direction stays consistent even when the model is flipped/back-facing.
        Target.Rotate(cam.transform.up, yaw, Space.World);
        if (allowPitchRotation)
            Target.Rotate(cam.transform.right, pitch, Space.World);
    }

    /// <summary>
    /// Two fingers either pan or zoom, never both at the same time.
    /// The gesture is locked to one mode once it has moved past the intent threshold.
    /// </summary>
    private void UpdateTwoFingerManipulation() {
        if (!TryGetFirstTwoActiveTouches(out TouchInfo touch0, out TouchInfo touch1)) return;

        Vector2 midpoint = (touch0.position + touch1.position) * 0.5f;
        float spread = Vector2.Distance(touch0.position, touch1.position);

        if (!twoFingerSeeded) {
            twoFingerSeeded = true;
            twoFingerMidpoint = midpoint;
            twoFingerSpread = spread;
            twoFingerPanTravel = 0f;
            twoFingerZoomTravel = 0f;
            twoFingerMode = TwoFingerMode.None;
            return;
        }

        Vector2 panDelta = midpoint - twoFingerMidpoint;
        float zoomDelta = spread - twoFingerSpread;

        twoFingerMidpoint = midpoint;
        twoFingerSpread = spread;

        if (twoFingerMode == TwoFingerMode.None) {
            twoFingerPanTravel += panDelta.magnitude;
            twoFingerZoomTravel += Mathf.Abs(zoomDelta);

            if (twoFingerPanTravel < twoFingerIntentThreshold
                && twoFingerZoomTravel < twoFingerIntentThreshold) {
                return;
            }

            if (!enableScaling) {
                twoFingerMode = TwoFingerMode.Pan;
            } else {
                twoFingerMode = twoFingerZoomTravel > twoFingerPanTravel
                    ? TwoFingerMode.Zoom
                    : TwoFingerMode.Pan;
            }

            if (debugTouch) Debug.Log($"[ObjectTouch] {name}: Two-finger mode = {twoFingerMode}", this);
        }

        if (twoFingerMode == TwoFingerMode.Pan) {
            ApplyPan(panDelta);
        } else {
            ApplyZoom(zoomDelta);
        }
    }

    private void ApplyPan(Vector2 panDelta) {
        if (panDelta.sqrMagnitude <= 0.0001f) return;

        Transform panTarget = Target;

        // Keep the object under the fingers at its current depth, like moving a camera.
        float distance = Vector3.Dot(
            panTarget.position - cam.transform.position,
            cam.transform.forward);

        float worldHeight = 2f * Mathf.Abs(distance)
            * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
        float worldPerPixel = worldHeight / Mathf.Max(1f, Screen.height);

        // panSpeed 500 is the original "1:1" baseline; smaller values pan faster.
        float sensitivity = 500f / Mathf.Max(panSpeed, 0.0001f);

        Vector3 normal = PanPlaneNormal(panAxis);
        Vector3 right = Vector3.ProjectOnPlane(cam.transform.right, normal);
        Vector3 up = Vector3.ProjectOnPlane(cam.transform.up, normal);

        // When looking straight along the plane, fall back to the camera forward direction.
        if (right.sqrMagnitude < 0.0001f) right = Vector3.ProjectOnPlane(cam.transform.forward, normal);
        if (up.sqrMagnitude < 0.0001f) up = Vector3.ProjectOnPlane(cam.transform.forward, normal);

        Vector3 worldDelta = (right.normalized * panDelta.x + up.normalized * panDelta.y)
            * worldPerPixel * sensitivity;

        panTarget.position += worldDelta;
        dragged = true;
    }

    private void ApplyZoom(float zoomDelta) {
        if (Mathf.Abs(zoomDelta) < 0.01f) return;

        dragged = true;

        Transform target = Target;
        float scale = Mathf.Clamp(
            target.localScale.x + zoomDelta * scaleSpeed,
            scaleRange.x,
            scaleRange.y);

        target.localScale = new Vector3(scale, scale, scale);
    }

    private static Vector3 PanPlaneNormal(PanAxis axis) {
        switch (axis) {
            case PanAxis.XZ: return Vector3.up;
            case PanAxis.YZ: return Vector3.right;
            default: return Vector3.forward;
        }
    }

    private void ResetTwoFingerGesture() {
        twoFingerSeeded = false;
        twoFingerMode = TwoFingerMode.None;
        twoFingerPanTravel = 0f;
        twoFingerZoomTravel = 0f;
    }

    private void BeginTouch(TouchInfo touch) {
        if (singleSelection && Current != null && Current != this)
            Current.Deselect();

        activeFingerId = touch.fingerId;
        downPosition = touch.position;
        downTime = Time.unscaledTime;
        dragged = false;
        IsTouched = true;
        Current = this;

        onTouchBegan?.Invoke();
    }

    private void EndTouch(bool wasTap) {
        if (!IsTouched) return;

        IsTouched = false;
        activeFingerId = -1;

        ResetTwoFingerGesture();

        if (Current == this) Current = null;

        onTouchEnded?.Invoke();
        if (wasTap) onTap?.Invoke();
    }

    /// <summary>Forcibly deselect this object.</summary>
    public void Deselect() {
        EndTouch(false);
    }

    /// <summary>Restore the initial position, rotation, and scale.</summary>
    public void ResetAll() {
        Transform target = Target;
        if (target == null) return;

        target.localPosition = initialLocalPosition;
        target.localRotation = initialLocalRotation;
        target.localScale = initialLocalScale;
    }

    private bool TryHitThis(Vector2 screenPosition, out RaycastHit hit) {
        Ray ray = cam.ScreenPointToRay(screenPosition);

        if (!Physics.Raycast(ray, out hit, Mathf.Infinity, touchMask)) {
            if (debugTouch) Debug.Log($"[ObjectTouch] {name}: Ray hit nothing (mask {touchMask.value})", this);
            return false;
        }

        // Only accept colliders belonging to this target or its children.
        Transform hitTransform = hit.collider.transform;
        bool belongsToTarget = hitTransform == touchTarget || hitTransform.IsChildOf(touchTarget);

        if (!belongsToTarget && debugTouch) {
            Debug.Log(
                $"[ObjectTouch] {name}: Ray hit '{hit.collider.name}' (layer {hit.collider.gameObject.layer}) instead of '{touchTarget.name}'",
                this);
        }

        return belongsToTarget;
    }

    private static bool TryGetTouch(int fingerId, out TouchInfo touch) {
        for (int i = 0; i < touchBuffer.Count; i++) {
            if (touchBuffer[i].fingerId == fingerId) {
                touch = touchBuffer[i];
                return true;
            }
        }

        touch = default;
        return false;
    }

    private static int CountActiveTouches() {
        int count = 0;
        for (int i = 0; i < touchBuffer.Count; i++) {
            TouchInfo touch = touchBuffer[i];
            if (touch.phase != TouchPhaseEx.Ended && touch.phase != TouchPhaseEx.Canceled)
                count++;
        }
        return count;
    }

    private static bool TryGetFirstTwoActiveTouches(out TouchInfo first, out TouchInfo second) {
        first = default;
        second = default;
        int found = 0;

        for (int i = 0; i < touchBuffer.Count; i++) {
            TouchInfo touch = touchBuffer[i];
            if (touch.phase == TouchPhaseEx.Ended || touch.phase == TouchPhaseEx.Canceled)
                continue;

            if (found == 0) {
                first = touch;
                found++;
            } else {
                second = touch;
                return true;
            }
        }

        return false;
    }

    private static void ReadTouches(List<TouchInfo> output) {
        output.Clear();

#if ENABLE_INPUT_SYSTEM
        Touchscreen touchscreen = Touchscreen.current;
        if (touchscreen != null) {
            foreach (TouchControl control in touchscreen.touches) {
                UnityEngine.InputSystem.TouchPhase phase = control.phase.ReadValue();
                if (phase == UnityEngine.InputSystem.TouchPhase.None) continue;

                output.Add(new TouchInfo {
                    fingerId = control.touchId.ReadValue(),
                    position = control.position.ReadValue(),
                    deltaPosition = control.delta.ReadValue(),
                    phase = ToTouchPhaseEx(phase)
                });
            }

            // Use touch input when a touchscreen is active; otherwise use mouse input in the editor.
            if (output.Count > 0) return;
        }

#if UNITY_EDITOR
        // Use the left mouse button to simulate a single finger in the editor.
        Mouse mouse = Mouse.current;
        if (mouse == null) return;

        TouchPhaseEx mousePhase;
        if (mouse.leftButton.wasPressedThisFrame) mousePhase = TouchPhaseEx.Began;
        else if (mouse.leftButton.wasReleasedThisFrame) mousePhase = TouchPhaseEx.Ended;
        else if (mouse.leftButton.isPressed) mousePhase = TouchPhaseEx.Moved;
        else return;

        output.Add(new TouchInfo {
            fingerId = -1,
            position = mouse.position.ReadValue(),
            deltaPosition = mouse.delta.ReadValue(),
            phase = mousePhase
        });
#endif
#elif ENABLE_LEGACY_INPUT_MANAGER
        int count = Input.touchCount;
        for (int i = 0; i < count; i++) {
            Touch touch = Input.GetTouch(i);
            output.Add(new TouchInfo {
                fingerId = touch.fingerId,
                position = touch.position,
                deltaPosition = touch.deltaPosition,
                phase = ToTouchPhaseEx(touch.phase)
            });
        }
#endif
    }

#if ENABLE_INPUT_SYSTEM
    private static TouchPhaseEx ToTouchPhaseEx(UnityEngine.InputSystem.TouchPhase phase) {
        switch (phase) {
            case UnityEngine.InputSystem.TouchPhase.Began: return TouchPhaseEx.Began;
            case UnityEngine.InputSystem.TouchPhase.Moved: return TouchPhaseEx.Moved;
            case UnityEngine.InputSystem.TouchPhase.Stationary: return TouchPhaseEx.Stationary;
            case UnityEngine.InputSystem.TouchPhase.Ended: return TouchPhaseEx.Ended;
            default: return TouchPhaseEx.Canceled;
        }
    }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
    private static TouchPhaseEx ToTouchPhaseEx(UnityEngine.TouchPhase phase) {
        switch (phase) {
            case UnityEngine.TouchPhase.Began: return TouchPhaseEx.Began;
            case UnityEngine.TouchPhase.Moved: return TouchPhaseEx.Moved;
            case UnityEngine.TouchPhase.Stationary: return TouchPhaseEx.Stationary;
            case UnityEngine.TouchPhase.Ended: return TouchPhaseEx.Ended;
            default: return TouchPhaseEx.Canceled;
        }
    }
#endif

    private static bool IsPointerOverUI(Vector2 screenPosition) {
        EventSystem events = EventSystem.current;
        if (events == null) return false;

        PointerEventData pointer = new PointerEventData(events) { position = screenPosition };
        uiHits.Clear();
        events.RaycastAll(pointer, uiHits);

        // Ignore decorative UI elements even if RaycastTarget is enabled.
        bool overInteractiveUI = false;
        for (int i = 0; i < uiHits.Count; i++) {
            GameObject go = uiHits[i].gameObject;
            if (go == null) continue;

            if (go.GetComponentInParent<Selectable>() != null || HasPointerHandler(go)) {
                overInteractiveUI = true;
                break;
            }
        }

        uiHits.Clear();
        return overInteractiveUI;
    }

    private static bool HasPointerHandler(GameObject go) {
        MonoBehaviour[] behaviours = go.GetComponents<MonoBehaviour>();
        for (int i = 0; i < behaviours.Length; i++) {
            MonoBehaviour behaviour = behaviours[i];
            if (behaviour == null) continue;

            if (behaviour is IPointerClickHandler
                || behaviour is IPointerDownHandler
                || behaviour is IPointerUpHandler
                || behaviour is IDragHandler
                || behaviour is IScrollHandler) {
                return true;
            }
        }

        return false;
    }

    private void EnsureCollider() {
        if (touchTarget.GetComponentInChildren<Collider>() != null) return;

        touchTarget.gameObject.AddComponent<BoxCollider>();
        Debug.LogWarning($"ObjectTouch: {touchTarget.name} has no Collider; a BoxCollider was added automatically.", this);
    }
}
