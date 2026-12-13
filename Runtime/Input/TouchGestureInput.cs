// Last edited: 2026-12-13
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace Porkychopie {
    /// <summary>
    /// 獨立的觸控手勢偵測器，只負責偵測觸控手勢並輸出數值，不處理鍵盤或滑鼠。
    /// 可由其他腳本（如 InputManager）呼叫使用。
    /// </summary>
    public class TouchGestureInput : MonoBehaviour {
        #region Inspector 設定
        [Header("單指設定")]
        [UnityEngine.Tooltip("左中右螢幕分區：左邊為移動搖桿，中間為環繞，右邊為視角旋轉")]
        [Range(1, 5)]
        public int leftColumnRatio = 1;
        [Range(1, 5)]
        public int middleColumnRatio = 1;
        [Range(1, 5)]
        public int rightColumnRatio = 1;

        [UnityEngine.Tooltip("像素移動距離對應全速的範圍")]
        public float moveRange = 120f;

        [Header("雙指設定")]
        [UnityEngine.Tooltip("兩根手指要在幾秒內同時落下才視為雙指手勢")]
        public float twoFingerSyncWindow = 0.1f;
        [UnityEngine.Tooltip("像素移動距離需超過此值才會決定是平移還是縮放")]
        public float twoFingerIntentThreshold = 12f;
        [UnityEngine.Tooltip("兩種動作的比例超過此值才會切換手勢模式")]
        public float twoFingerSwitchRatio = 1.5f;

        [Header("縮放設定")]
        [UnityEngine.Tooltip("每個螢幕高度的張開距離對應的縮放值")]
        public float pinchScale = 1f;
        [UnityEngine.Tooltip("縮放值限制")]
        public float maxPinchDelta = 0.5f;
        #endregion

        #region 輸出事件
        /// <summary>單指移動搖桿輸出 (左區域) - 範圍 (-1,-1) 到 (1,1)</summary>
        public event Action<Vector2> OnMoveStick;
        /// <summary>單指視角旋轉輸出 (右區域或中區域) - 像素位移</summary>
        public event Action<Vector2> OnLookDelta;
        /// <summary>單指環繞模式觸發</summary>
        public event Action OnOrbitStart;
        /// <summary>雙指平移輸出</summary>
        public event Action<Vector2> OnPanDelta;
        /// <summary>雙指縮放輸出 - 正值代表放大(張開)，負值代表縮小(收合)</summary>
        public event Action<float> OnPinchScale;
        /// <summary>雙指手勢開始</summary>
        public event Action OnTwoFingerStart;
        /// <summary>雙指手勢結束</summary>
        public event Action OnTwoFingerEnd;
        #endregion

        #region 輸出屬性（也可直接讀取）
        public Vector2 MoveStick { get; private set; }
        public Vector2 LookDelta { get; private set; }
        public Vector2 PanDelta { get; private set; }
        public float PinchScaleValue { get; private set; }
        public bool IsOrbiting { get; private set; }
        public bool IsTwoFingerActive { get; private set; }
        #endregion

        #region 內部狀態
        public enum TouchZone { Move, Orbit, Look, None }
        enum TwoFingerMode { None, Pan, Zoom }

        // 觸控追蹤
        readonly Dictionary<int, Vector2> touchOrigins = new Dictionary<int, Vector2>();
        readonly Dictionary<int, TouchZone> touchZones = new Dictionary<int, TouchZone>();
        readonly Dictionary<int, float> touchStartTimes = new Dictionary<int, float>();
        readonly List<int> liveTouches = new List<int>();
        readonly List<Vector2> livePositions = new List<Vector2>();
        readonly List<Vector2> liveDeltas = new List<Vector2>();
        readonly HashSet<int> pressedThisFrame = new HashSet<int>();
        readonly HashSet<int> uiTouches = new HashSet<int>();
        readonly List<RaycastResult> uiHits = new List<RaycastResult>();

        // 雙指狀態
        bool twoFingerActive;
        bool twoFingerNeedsSeed;
        int twoFingerIdA = -1;
        int twoFingerIdB = -1;
        Vector2 twoFingerMid;
        float twoFingerSpread;
        TwoFingerMode twoFingerMode;
        float twoFingerPanTravel;
        float twoFingerZoomTravel;
        Vector2 twoFingerPendingPan;
        float twoFingerPendingZoom;
        #endregion

        void Update() {
            // 重置每幀輸出
            MoveStick = Vector2.zero;
            LookDelta = Vector2.zero;
            PanDelta = Vector2.zero;
            PinchScaleValue = 0f;
            IsOrbiting = false;

            ProcessTouches();
        }

        void ProcessTouches() {
            pressedThisFrame.Clear();

            Touchscreen touchscreen = Touchscreen.current;
            if (touchscreen == null) {
                ForgetTouches();
                if (IsTwoFingerActive) {
                    IsTwoFingerActive = false;
                    OnTwoFingerEnd?.Invoke();
                }
                return;
            }

            liveTouches.Clear();
            livePositions.Clear();
            liveDeltas.Clear();

            // 收集當前按下的觸控
            foreach (TouchControl touch in touchscreen.touches) {
                if (!touch.press.isPressed) continue;

                liveTouches.Add(touch.touchId.ReadValue());
                livePositions.Add(touch.position.ReadValue());
                liveDeltas.Add(touch.delta.ReadValue());
            }

            if (liveTouches.Count == 0) {
                if (IsTwoFingerActive) {
                    IsTwoFingerActive = false;
                    OnTwoFingerEnd?.Invoke();
                }
                ForgetTouches();
                return;
            }

            // 記錄新觸控的起點和區域
            for (int i = 0; i < liveTouches.Count; i++) {
                int id = liveTouches[i];
                if (touchOrigins.ContainsKey(id)) continue;

                touchOrigins[id] = livePositions[i];
                touchZones[id] = ZoneAt(livePositions[i].x);
                touchStartTimes[id] = Time.unscaledTime;
                pressedThisFrame.Add(id);
                if (IsPointerOverUI(livePositions[i])) {
                    uiTouches.Add(id);
                }
            }

            // 處理觸控手勢
            if (liveTouches.Count > 1 && TryStartTwoFinger()) {
                int firstIndex = liveTouches.IndexOf(twoFingerIdA);
                int secondIndex = liveTouches.IndexOf(twoFingerIdB);
                if (firstIndex >= 0 && secondIndex >= 0) {
                    if (!IsTwoFingerActive) {
                        IsTwoFingerActive = true;
                        OnTwoFingerStart?.Invoke();
                    }
                    ReadTwoFinger(twoFingerIdA, twoFingerIdB, livePositions[firstIndex], livePositions[secondIndex]);

                    // 固定起點
                    touchOrigins[twoFingerIdA] = livePositions[firstIndex];
                    touchOrigins[twoFingerIdB] = livePositions[secondIndex];
                }
            } else {
                if (IsTwoFingerActive) {
                    IsTwoFingerActive = false;
                    OnTwoFingerEnd?.Invoke();
                }
                twoFingerActive = false;

                // 單指處理
                for (int i = 0; i < liveTouches.Count; i++) {
                    ReadSingleTouch(liveTouches[i], livePositions[i], liveDeltas[i]);
                }
            }

            ForgetEndedTouches();
        }

        bool TryStartTwoFinger() {
            if (twoFingerActive && liveTouches.Contains(twoFingerIdA) && liveTouches.Contains(twoFingerIdB)) {
                return true;
            }

            twoFingerActive = false;

            if (pressedThisFrame.Count == 0) return false;

            int freshId = -1;
            foreach (int id in pressedThisFrame) {
                freshId = id;
                break;
            }

            int otherId = -1;
            float closest = float.MaxValue;
            for (int i = 0; i < liveTouches.Count; i++) {
                int id = liveTouches[i];
                if (id == freshId) continue;
                if (!touchStartTimes.TryGetValue(freshId, out float freshTime)) return false;
                if (!touchStartTimes.TryGetValue(id, out float otherTime)) return false;

                float gap = Mathf.Abs(freshTime - otherTime);
                if (gap <= twoFingerSyncWindow && gap < closest) {
                    closest = gap;
                    otherId = id;
                }
            }

            if (otherId < 0) return false;

            twoFingerActive = true;
            twoFingerNeedsSeed = true;
            twoFingerIdA = freshId;
            twoFingerIdB = otherId;
            twoFingerMode = TwoFingerMode.None;
            twoFingerPanTravel = 0f;
            twoFingerZoomTravel = 0f;
            twoFingerPendingPan = Vector2.zero;
            twoFingerPendingZoom = 0f;
            return true;
        }

        TouchZone ZoneAt(float x) {
            float total = leftColumnRatio + middleColumnRatio + rightColumnRatio;
            float leftBound = Screen.width * (leftColumnRatio / total);
            float middleBound = Screen.width * ((leftColumnRatio + middleColumnRatio) / total);

            if (x < leftBound) return TouchZone.Move;
            if (x < middleBound) return TouchZone.Orbit;
            return TouchZone.Look;
        }

        void ReadSingleTouch(int id, Vector2 position, Vector2 delta) {
            if (uiTouches.Contains(id)) return;
            if (!touchZones.TryGetValue(id, out TouchZone zone)) zone = ZoneAt(position.x);

            switch (zone) {
                case TouchZone.Move:
                    if (touchOrigins.TryGetValue(id, out Vector2 origin)) {
                        MoveStick = Vector2.ClampMagnitude((position - origin) / Mathf.Max(1f, moveRange), 1f);
                        OnMoveStick?.Invoke(MoveStick);
                    }
                    break;

                case TouchZone.Orbit:
                    if (pressedThisFrame.Contains(id)) {
                        OnOrbitStart?.Invoke();
                    }
                    LookDelta += delta;
                    IsOrbiting = true;
                    OnLookDelta?.Invoke(delta);
                    break;

                case TouchZone.Look:
                    LookDelta += delta;
                    OnLookDelta?.Invoke(delta);
                    break;
            }
        }

        void ReadTwoFinger(int firstId, int secondId, Vector2 first, Vector2 second) {
            if (uiTouches.Contains(firstId) || uiTouches.Contains(secondId)) return;

            Vector2 mid = (first + second) * 0.5f;
            float spread = Vector2.Distance(first, second);

            if (twoFingerNeedsSeed) {
                twoFingerMid = mid;
                twoFingerSpread = spread;
                twoFingerNeedsSeed = false;
                return;
            }

            Vector2 panDelta = mid - twoFingerMid;
            float zoomDelta = spread - twoFingerSpread;
            float panTravel = panDelta.magnitude;
            float zoomTravel = Mathf.Abs(zoomDelta);

            if (twoFingerMode == TwoFingerMode.None) {
                twoFingerPendingPan += panDelta;
                twoFingerPendingZoom += zoomDelta;
                twoFingerPanTravel += panTravel;
                twoFingerZoomTravel += zoomTravel;

                if (twoFingerPanTravel >= twoFingerIntentThreshold || twoFingerZoomTravel >= twoFingerIntentThreshold) {
                    if (twoFingerZoomTravel > twoFingerPanTravel) {
                        twoFingerMode = TwoFingerMode.Zoom;
                        ApplyPinch(twoFingerPendingZoom);
                    } else {
                        twoFingerMode = TwoFingerMode.Pan;
                        PanDelta += twoFingerPendingPan;
                        OnPanDelta?.Invoke(twoFingerPendingPan);
                    }

                    twoFingerPendingPan = Vector2.zero;
                    twoFingerPendingZoom = 0f;
                }
            } else if (twoFingerMode == TwoFingerMode.Pan) {
                if (zoomTravel > panTravel * twoFingerSwitchRatio) {
                    twoFingerMode = TwoFingerMode.Zoom;
                    ApplyPinch(zoomDelta);
                } else {
                    PanDelta += panDelta;
                    OnPanDelta?.Invoke(panDelta);
                }
            } else // Zoom
              {
                if (panTravel > zoomTravel * twoFingerSwitchRatio) {
                    twoFingerMode = TwoFingerMode.Pan;
                    PanDelta += panDelta;
                    OnPanDelta?.Invoke(panDelta);
                } else {
                    ApplyPinch(zoomDelta);
                }
            }

            twoFingerMid = mid;
            twoFingerSpread = spread;
        }

        void ApplyPinch(float spreadDelta) {
            float zoom = spreadDelta / Mathf.Max(1f, Screen.height) * pinchScale;
            zoom = Mathf.Clamp(zoom, -maxPinchDelta, maxPinchDelta);
            PinchScaleValue += zoom;
            OnPinchScale?.Invoke(zoom);
        }

        void ForgetTouches() {
            touchOrigins.Clear();
            touchZones.Clear();
            touchStartTimes.Clear();
            uiTouches.Clear();
            pressedThisFrame.Clear();
            twoFingerActive = false;
            twoFingerNeedsSeed = false;
            twoFingerMode = TwoFingerMode.None;
            twoFingerIdA = -1;
            twoFingerIdB = -1;
        }

        void ForgetEndedTouches() {
            if (touchOrigins.Count == 0) return;

            List<int> staleTouches = new List<int>();
            foreach (KeyValuePair<int, Vector2> pair in touchOrigins) {
                bool stillLive = false;
                for (int i = 0; i < liveTouches.Count; i++) {
                    if (liveTouches[i] == pair.Key) {
                        stillLive = true;
                        break;
                    }
                }
                if (!stillLive) staleTouches.Add(pair.Key);
            }

            foreach (int id in staleTouches) {
                touchOrigins.Remove(id);
                touchZones.Remove(id);
                touchStartTimes.Remove(id);
                uiTouches.Remove(id);
            }
        }

        bool IsPointerOverUI(Vector2 screenPosition) {
            EventSystem events = EventSystem.current;
            if (events == null) return false;

            PointerEventData pointer = new PointerEventData(events) { position = screenPosition };
            uiHits.Clear();
            events.RaycastAll(pointer, uiHits);
            bool overUI = uiHits.Count > 0;
            uiHits.Clear();
            return overUI;
        }

        #region 公開方法
        /// <summary>清除所有觸控狀態</summary>
        public void ClearAllTouches() {
            ForgetTouches();
            if (IsTwoFingerActive) {
                IsTwoFingerActive = false;
                OnTwoFingerEnd?.Invoke();
            }
        }
        #endregion
    }
}
