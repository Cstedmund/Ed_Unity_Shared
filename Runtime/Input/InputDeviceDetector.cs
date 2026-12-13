// Last edited: 2026-10-27
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;

namespace Porkychopie {
    /// <summary>
    /// Watches the Input System device list and reports which kinds of hardware are connected.
    /// Touchscreen, keyboard/mouse and gamepad are the headline groups. VR headsets and their
    /// controllers are detected through XR; Meta Quest Touch (and other VR) controllers derive
    /// from <see cref="XRController"/> and are therefore also counted as gamepads, so gamepad
    /// code can drive them without a VR-specific branch.
    /// </summary>
    [DefaultExecutionOrder(-900)]
    public class InputDeviceDetector : MonoBehaviour {

        #region Inspector
        [UnityEngine.Tooltip("Log every connect, disconnect and state change to the console.")]
        public bool logDeviceChanges = false;
        [UnityEngine.Tooltip("Log the full connected-device list once on start.")]
        public bool logOnStart = true;
        #endregion

        #region Types
        [Flags]
        public enum DeviceFlags {
            None = 0,
            Touchscreen = 1 << 0,
            Keyboard = 1 << 1,
            Mouse = 1 << 2,
            Gamepad = 1 << 3,
            XRController = 1 << 4,
            XRHeadset = 1 << 5,
        }
        #endregion

        #region Singleton
        public static InputDeviceDetector Instance { get; private set; }

        void Awake() {
            if (Instance != null && Instance != this) {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        #endregion

        #region State
        /// <summary>Every category currently present, combined with bitwise OR.</summary>
        public DeviceFlags Connected { get; private set; }

        public bool HasTouchscreen => Has(DeviceFlags.Touchscreen);
        public bool HasKeyboard => Has(DeviceFlags.Keyboard);
        public bool HasMouse => Has(DeviceFlags.Mouse);
        public bool HasKeyboardMouse => HasKeyboard || HasMouse;
        /// <summary>True for a standard gamepad, a joystick or any VR controller.</summary>
        public bool HasGamepad => Has(DeviceFlags.Gamepad);
        public bool HasXRController => Has(DeviceFlags.XRController);
        public bool HasXRHeadset => Has(DeviceFlags.XRHeadset);

        /// <summary>Raised whenever the connected-device set changes.</summary>
        public event Action<DeviceFlags> OnDevicesChanged;

        readonly List<InputDevice> devices = new();
        /// <summary>Live list of connected, enabled devices. Rebuilt by <see cref="Refresh"/>.</summary>
        public IReadOnlyList<InputDevice> Devices => devices;

        bool Has(DeviceFlags flag) => (Connected & flag) != 0;
        #endregion

        #region Lifecycle
        void OnEnable() {
            InputSystem.onDeviceChange += HandleDeviceChange;
            Refresh();
            if (logOnStart) LogDevices();
        }

        void OnDisable() {
            InputSystem.onDeviceChange -= HandleDeviceChange;
        }
        #endregion

        #region Detection
        void HandleDeviceChange(InputDevice device, InputDeviceChange change) {
            if (logDeviceChanges) Debug.Log($"[InputDeviceDetector] {change}: {Describe(device)}");

            switch (change) {
                case InputDeviceChange.Added:
                case InputDeviceChange.Removed:
                case InputDeviceChange.Reconnected:
                case InputDeviceChange.Disconnected:
                case InputDeviceChange.Enabled:
                case InputDeviceChange.Disabled:
                    Refresh();
                    break;
            }
        }

        /// <summary>Rescan the device list and, if the set changed, raise <see cref="OnDevicesChanged"/>.</summary>
        public void Refresh() {
            DeviceFlags previous = Connected;
            Connected = DeviceFlags.None;
            devices.Clear();

            foreach (InputDevice device in InputSystem.devices) {
                if (device == null || !device.enabled) continue;

                devices.Add(device);
                Connected |= Classify(device);
            }

            if (Connected != previous) OnDevicesChanged?.Invoke(Connected);
        }

        static DeviceFlags Classify(InputDevice device) {
            DeviceFlags flags = DeviceFlags.None;

            if (device is Touchscreen) flags |= DeviceFlags.Touchscreen;
            if (device is Keyboard) flags |= DeviceFlags.Keyboard;
            if (device is Mouse) flags |= DeviceFlags.Mouse;
            if (device is Gamepad || device is Joystick) flags |= DeviceFlags.Gamepad;
            if (device is XRHMD) flags |= DeviceFlags.XRHeadset;

            // Meta Quest Touch, Vive, WMR and friends all inherit from XRController. Count them
            // as gamepads too so stick/button handling can be shared.
            if (device is XRController) flags |= DeviceFlags.XRController | DeviceFlags.Gamepad;

            return flags;
        }
        #endregion

        #region Debug
        public static string Describe(InputDevice device) {
            return device == null ? "null" : $"{device.displayName} [{device.layout}]";
        }

        public void LogDevices() {
            StringBuilder sb = new();
            sb.Append($"[InputDeviceDetector] Connected: {Connected} ({devices.Count} device(s))");
            foreach (InputDevice device in devices) sb.Append("\n  - ").Append(Describe(device));
            Debug.Log(sb.ToString());
        }
        #endregion
    }
}
