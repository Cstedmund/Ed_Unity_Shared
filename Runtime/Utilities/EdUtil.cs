// Last edited: 2026-10-28
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.Video;
using System.IO;

namespace Porkychopie {
    /// <summary>
    /// Core utility library. Everything here depends only on UnityEngine itself.
    /// Package-specific helpers were split out into their own scripts:
    /// LeanTweenUtil (LeanTween) · UIUtil (uGUI/EventSystem) · VideoUtil (UnityEngine.Video) ·
    /// TextureUtil (Texture2D/Sprite/ImageConversion).
    /// Sections: Device/Platform · Debug Drawing · Physics Casts · Math · Geometry ·
    /// Collections · Misc · Event.
    /// </summary>
    public static class EdUtil {

        #region Device / Platform
        public enum CurrentDevice {
            iPhone,
            iPad,
            Android,
            AndroidTablet,
            OtherDevice
        }

        static float DeviceDiagonalSizeInInches() {
            float screenWidth = Screen.width / Screen.dpi;
            float screenHeight = Screen.height / Screen.dpi;
            float diagonalInches = Mathf.Sqrt(Mathf.Pow(screenWidth, 2) + Mathf.Pow(screenHeight, 2));
            Debug.Log("Device Screen Size: " + diagonalInches);
            return diagonalInches;
        }

        public static CurrentDevice GetCurrentDevice() {
    #if UNITY_IOS
            string identifier = SystemInfo.deviceModel;
            if (identifier.StartsWith("iPhone")) {
                return CurrentDevice.iPhone;
            }
            if (identifier.StartsWith("iPad")) {
                return CurrentDevice.iPad;
            }
    #endif
    #if UNITY_ANDROID
            float aspectRatio = Mathf.Max(Screen.width, Screen.height) / Mathf.Min(Screen.width, Screen.height);
            bool isTablet = DeviceDiagonalSizeInInches() > 6.5f && aspectRatio < 2f;
            return isTablet ? CurrentDevice.AndroidTablet : CurrentDevice.Android;
    #endif
            return CurrentDevice.OtherDevice;
        }

        public static void OpenNativeGallery() {
    #if UNITY_IPHONE
            Application.OpenURL("photos-redirect://");
    #endif
    #if UNITY_ANDROID
            Application.OpenURL("content://media/internal/images/media");
    #endif
        }

        // Browser-based platform detection for WebGL builds. The UNITY_IOS / UNITY_ANDROID
        // defines above are NOT set in a WebGL build, even when that build runs inside a phone
        // browser, so the running platform has to be sniffed from the browser instead.

    #if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern int EdUtilIsIOSBrowser();
        [DllImport("__Internal")] static extern int EdUtilIsAndroidBrowser();
        [DllImport("__Internal")] static extern int EdUtilIsMobileBrowser();
    #endif

        /// <summary>
        /// True when a WebGL build is running inside an iOS browser (iPhone / iPad / iPod), which
        /// has no page Fullscreen API. Always false in the Editor and on non-WebGL builds.
        /// </summary>
        public static bool IsIOSBrowser() {
    #if UNITY_WEBGL && !UNITY_EDITOR
            return EdUtilIsIOSBrowser() != 0;
    #else
            return false;
    #endif
        }

        /// <summary>True when a WebGL build is running inside an Android browser. False elsewhere.</summary>
        public static bool IsAndroidBrowser() {
    #if UNITY_WEBGL && !UNITY_EDITOR
            return EdUtilIsAndroidBrowser() != 0;
    #else
            return false;
    #endif
        }

        /// <summary>True when a WebGL build is running inside any mobile browser. False elsewhere.</summary>
        public static bool IsMobileBrowser() {
    #if UNITY_WEBGL && !UNITY_EDITOR
            return EdUtilIsMobileBrowser() != 0;
    #else
            return false;
    #endif
        }
        #endregion

        #region Validation
        public static bool IsValidUrl(this string url) {
            if (string.IsNullOrEmpty(url)) {
                return false;
            }

            // Checks if the URI can be created and ensures it is an absolute URI with a valid HTTP/HTTPS scheme
            return Uri.TryCreate(url, UriKind.Absolute, out Uri uriResult)
                   && (uriResult.Scheme == Uri.UriSchemeHttp || uriResult.Scheme == Uri.UriSchemeHttps);
        }

        #endregion

        #region Debug Drawing

        public static void DrawRay(Vector3 origin, Vector3 direction, float length, Color color) {
    #if UNITY_EDITOR
            Debug.DrawLine(origin, origin + direction.normalized * length, color);
    #endif
        }

        public static void DrawSuspension(Vector3 origin, Vector3 direction, float length, Color color, float capSize = 0.1f) {
    #if UNITY_EDITOR
            Vector3 dir = direction.normalized;
            Vector3 end = origin + dir * length;
            DrawSuspension(origin, end, color, capSize);
    #endif
        }

        public static void DrawSuspension(Vector3 origin, Vector3 end, Color color, float capSize = 0.1f) {
    #if UNITY_EDITOR
            Vector3 dir = (end - origin).normalized;
            Debug.DrawLine(origin, end, color);

            Vector3 right = Vector3.Cross(dir, Vector3.right);
            if (right.sqrMagnitude < 0.001f)
                right = Vector3.Cross(dir, Vector3.forward);
            right.Normalize();

            Debug.DrawLine(origin - right * capSize, origin + right * capSize, color);
            Debug.DrawLine(end - right * capSize, end + right * capSize, color);
    #endif
        }

        public static void DrawDebugCircle(Vector3 center, Quaternion rotation, float radius, Color color, int segments = 32) {
    #if UNITY_EDITOR
            segments = Mathf.Max(3, segments);
            Vector3 prev = center + rotation * PointOnCircle(0f, radius);
            for (int i = 1; i <= segments; i++) {
                float angle = i * (360f / segments);
                Vector3 next = center + rotation * PointOnCircle(angle, radius);
                Debug.DrawLine(prev, next, color);
                prev = next;
            }
    #endif
        }

        /// <summary>Alias of <see cref="DrawDebugCircle"/> kept for backwards compatibility.</summary>
        public static void DrawWheelCircle(Vector3 center, Quaternion rotation, float radius, Color color, int segments = 32) {
            DrawDebugCircle(center, rotation, radius, color, segments);
        }

        public static void DrawLine(Vector3 a, Vector3 b, Color color, float duration = 0f) {
    #if UNITY_EDITOR
            Debug.DrawLine(a, b, color, duration);
    #endif
        }

        public static void DrawPoint(Vector3 point, Color color, float size = 0.1f, float duration = 0f) {
    #if UNITY_EDITOR
            Debug.DrawLine(point - Vector3.up * size, point + Vector3.up * size, color, duration);
            Debug.DrawLine(point - Vector3.right * size, point + Vector3.right * size, color, duration);
            Debug.DrawLine(point - Vector3.forward * size, point + Vector3.forward * size, color, duration);
    #endif
        }

        #endregion

        #region Physics Casts

        public static bool RaycastWithDebug(Vector3 origin, Vector3 direction, out RaycastHit hit, float distance, LayerMask layer, Color colorHit, Color colorNotHit, bool showHit = false, bool enableLine = true) {
            bool hasHit = Physics.Raycast(origin, direction, out hit, distance, layer);
            DrawCastResult(origin, direction, distance, hasHit, hit.point, colorHit, colorNotHit, enableLine);
            if (hasHit && showHit) {
                DebugDrawWireSphere(hit.point, distance * 0.02f, colorHit);
            }
            return hasHit;
        }

        public static bool RaycastWithDebug(Vector3 origin, Vector3 direction, out RaycastHit hit, float distance, Color colorHit, Color colorNotHit, bool showHit = false, bool enableLine = true) {
            return RaycastWithDebug(origin, direction, out hit, distance, ~0, colorHit, colorNotHit, showHit, enableLine);
        }

        public static bool SphereCastWithDebug(Vector3 origin, float radius, Vector3 direction, out RaycastHit hit, float distance, LayerMask layer, Color colorHit, Color colorNotHit, bool showHit = false, bool enableLine = true) {
            bool hasHit = Physics.SphereCast(origin, radius, direction, out hit, distance, layer);
            DrawCastResult(origin, direction, distance, hasHit, hit.point, colorHit, colorNotHit, enableLine);
            if (hasHit && showHit) {
                // 命中點 normal
                DrawLine(hit.point, hit.point + hit.normal * 0.1f, Color.white);
                DebugDrawWireSphere(hit.point, radius, hasHit ? colorHit : colorNotHit);
            }
            return hasHit;
        }

        static void DrawCastResult(Vector3 origin, Vector3 direction, float distance, bool hasHit, Vector3 hitPoint, Color colorHit, Color colorNotHit, bool enableLine) {
    #if UNITY_EDITOR
            if (!enableLine) return;
            Vector3 end = hasHit ? hitPoint : origin + direction.normalized * distance;
            Debug.DrawLine(origin, end, hasHit ? colorHit : colorNotHit);
    #endif
        }

        static void DebugDrawWireSphere(Vector3 center, float radius, Color color) {
    #if UNITY_EDITOR
            // Gizmos only work inside OnDrawGizmos; draw a 3D cross + circle approximation instead.
            DrawDebugCircle(center, Quaternion.identity, radius, color);
            DrawDebugCircle(center, Quaternion.Euler(90f, 0f, 0f), radius, color);
            DrawDebugCircle(center, Quaternion.Euler(0f, 90f, 0f), radius, color);
            DrawLine(center - Vector3.up * radius, center + Vector3.up * radius, color);
    #endif
        }

        #endregion

        #region Math

        public static Color ColorInHex(string hex) {
            if (ColorUtility.TryParseHtmlString(hex, out Color parsed)) {
                return parsed;
            }
            Debug.LogWarning($"ColorInHex: invalid hex '{hex}', falling back to white.");
            return Color.white;
        }

        public static float RoundtoDp(this float num, int dp = 2) {
            float mult = Mathf.Pow(10f, dp);
            return Mathf.Round(num * mult) / mult;
        }

        public static string RoundtoDpStr(this float num, int dp = 2) {
            return num.ToString("F" + dp, CultureInfo.InvariantCulture);
        }

        public static float ArcsinInDegrees(float degree) {
            return Mathf.Asin(degree) * Mathf.Rad2Deg;
        }

        public static float TanInDegrees(float degree) {
            return Mathf.Tan(degree * Mathf.Deg2Rad);
        }

        /// <summary>World-space point on a circle in the XZ plane.</summary>
        public static Vector3 PointOnCircle(float angleDegrees, float radius) {
            float rad = angleDegrees * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(rad) * radius, 0f, Mathf.Sin(rad) * radius);
        }

        public static float NormalizeAngle(float angleDegrees, float range = 360f) {
            angleDegrees %= range;
            if (angleDegrees < 0f) angleDegrees += range;
            return angleDegrees;
        }

        public static double NormalizeAngle(double angleDegrees, double range = 360d) {
            angleDegrees %= range;
            if (angleDegrees < 0d) angleDegrees += range;
            return angleDegrees;
        }

        /// <summary>Spin around a tilted axis; the pole stays fixed in world space.</summary>
        public static Quaternion SpinQuaternion(float spinDeg, float tiltDeg, Vector3 tiltAxis) {
            Quaternion tilt = Quaternion.AngleAxis(tiltDeg, tiltAxis);
            Vector3 pole = tilt * Vector3.up;
            return Quaternion.AngleAxis(spinDeg, pole) * tilt;
        }

        public static float Remap(this float value, float inMin, float inMax, float outMin, float outMax) {
            float t = (value - inMin) / (inMax - inMin);
            return outMin + (outMax - outMin) * t;
        }

        public static bool IsEvenNum(this int number) {
            return (number & 1) == 0;
        }

        #endregion

        #region Geometry

        public static float DistanceLineSegmentPoint(this Vector3 point, Vector3 start, Vector3 end) {
            Vector3 wander = point - start;
            Vector3 span = end - start;
            if (span.sqrMagnitude <= Mathf.Epsilon) return (point - start).magnitude;

            float t = Mathf.Clamp01(Vector3.Dot(wander, span) / span.sqrMagnitude);
            return (start + t * span - point).magnitude;
        }

        public static bool FindIntersection(this LineRenderer lr1, LineRenderer lr2, out Vector3 intersection) {
            Vector3 p1 = lr1.GetPosition(0);
            Vector3 p2 = lr1.GetPosition(1);
            Vector3 q1 = lr2.GetPosition(0);
            Vector3 q2 = lr2.GetPosition(1);
            return LineLineIntersection(out intersection, p1, p2, q1, q2);
        }

        static bool LineLineIntersection(out Vector3 intersection, Vector3 line1p1, Vector3 line1p2, Vector3 line2p1, Vector3 line2p2) {
            Vector3 lineDirection1 = GetDirection(line1p1, line1p2);
            Vector3 lineDirection2 = GetDirection(line2p1, line2p2);

            Vector3 lineVec3 = line2p1 - line1p1;
            Vector3 crossVec1and2 = Vector3.Cross(lineDirection1, lineDirection2);
            Vector3 crossVec3and2 = Vector3.Cross(lineVec3, lineDirection2);
            float planarFactor = Vector3.Dot(lineVec3, crossVec1and2);

            // is coplanar, and not parallel
            if (Mathf.Abs(planarFactor) < 0.0001f && crossVec1and2.sqrMagnitude > 0.0001f) {
                float s = Vector3.Dot(crossVec3and2, crossVec1and2) / crossVec1and2.sqrMagnitude;
                intersection = line1p1 + lineDirection1 * s;
                if (IsPointOnLineSegment(line1p1, line1p2, intersection)) {
                    return true;
                }
            }
            intersection = Vector3.zero;
            return false;
        }

        public static Vector3 GetDirection(Vector3 start, Vector3 end) {
            return (end - start).normalized;
        }

        public static bool IsPointOnLineSegment(Vector3 start, Vector3 end, Vector3 point) {
            Vector3 lineVec = end - start;
            Vector3 pointVec = point - start;
            float dot = Vector3.Dot(lineVec.normalized, pointVec.normalized);
            if (Mathf.Abs(dot - 1.0f) > 0.0001f) return false;

            return pointVec.magnitude <= lineVec.magnitude && Vector3.Dot(pointVec, lineVec) >= 0f;
        }

        /// <summary>World-space bounds enclosing the object: all child renderers, or colliders as a fallback.</summary>
        public static bool TryGetBounds(this GameObject obj, out Bounds bounds) {
            bounds = default;
            if (obj == null) return false;

            bool has = false;
            foreach (Renderer renderer in obj.GetComponentsInChildren<Renderer>()) {
                if (renderer == null) continue;
                if (has) bounds.Encapsulate(renderer.bounds);
                else { bounds = renderer.bounds; has = true; }
            }
            if (has) return true;

            foreach (Collider collider in obj.GetComponentsInChildren<Collider>()) {
                if (collider == null) continue;
                if (has) bounds.Encapsulate(collider.bounds);
                else { bounds = collider.bounds; has = true; }
            }
            return has;
        }

        /// <summary>
        /// Camera distance at which a sphere of <paramref name="radius"/> exactly fills the view
        /// (whichever of the vertical/horizontal FOV is tighter), times <paramref name="padding"/>.
        /// This is the value Unity's scene-view "F" is built on, so the object stays fully visible.
        /// </summary>
        public static float DistanceToFit(float radius, Camera camera, float padding = 1.1f) {
            if (camera == null) return 0f;
            radius = Mathf.Max(radius, camera.nearClipPlane);

            float halfVertical = camera.fieldOfView * 0.5f * Mathf.Deg2Rad;
            float halfHorizontal = Mathf.Atan(Mathf.Tan(halfVertical) * camera.aspect);
            float halfAngle = Mathf.Min(halfVertical, halfHorizontal);

            return radius * Mathf.Max(1f, padding) / Mathf.Sin(halfAngle);
        }

        #endregion

        #region Collections / Misc

        public static void ShuffleList<T>(this List<T> inputList) {
            for (int i = 0; i < inputList.Count - 1; i++) {
                T temp = inputList[i];
                int rand = UnityEngine.Random.Range(i, inputList.Count);
                inputList[i] = inputList[rand];
                inputList[rand] = temp;
            }
        }

        /// <summary>Returns the component if present, otherwise adds it.</summary>
        public static T GetOrAdd<T>(this GameObject go) where T : Component {
            if (go == null) return null;
            T c = go.GetComponent<T>();
            return c != null ? c : go.AddComponent<T>();
        }

        /// <summary>Returns the component on the given component's GameObject if present, otherwise adds it.</summary>
        public static T GetOrAdd<T>(this Component component) where T : Component {
            return component != null ? component.gameObject.GetOrAdd<T>() : null;
        }

        public static bool IsObjectOnScreen(this GameObject obj) {
            Vector3 goscreen = Camera.main.WorldToScreenPoint(obj.transform.position);
            float distX = Vector3.Distance(new Vector3(Screen.width / 2f, 0f, 0f), new Vector3(goscreen.x, 0f, 0f));
            float distY = Vector3.Distance(new Vector3(0f, Screen.height / 2f, 0f), new Vector3(0f, goscreen.y, 0f));
            return distX <= Screen.width / 2f && distY <= Screen.height / 2f;
        }

        public static bool IsObjectOnScreen2(this GameObject obj) {
            var planes = GeometryUtility.CalculateFrustumPlanes(Camera.main);
            foreach (var plane in planes) {
                if (plane.GetDistanceToPoint(obj.transform.position) < 0) {
                    return false;
                }
            }
            return true;
        }

        #endregion

        #region Event
        [Serializable]
        public class InspectionFunction : UnityEvent<object> {
            public object value;
        }

        public static void InvokeFunc(this InspectionFunction function) {
            try {
                function.Invoke(function.value);
            } catch (System.Exception exception) {
                Debug.LogWarning($"Couldn't invoke action. Error: {exception}");
            }
        }

        public static void EventTriggerContainType(this EventTrigger targetTrigger, EventTriggerType checkingType, out bool isContain, out EventTrigger.Entry outEntry) {
            foreach (var entry in targetTrigger.triggers) {
                if (entry.eventID == checkingType) {
                    isContain = true;
                    outEntry = entry;
                    return;
                }
            }
            isContain = false;
            outEntry = null;
        }
        #endregion

        #region Video

        public static IEnumerator PlayVideo(this VideoPlayer videoPlayer, VideoClip clip, RawImage videoBox, Action<VideoPlayer> callBackAction, bool isloop = false) {
            videoPlayer.Prepare();
            videoPlayer.loopPointReached += (VideoPlayer vp) => callBackAction(vp);
            while (!videoPlayer.isPrepared) {
                yield return null;
            }
            videoPlayer.clip = clip;
            videoBox.enabled = true;
            videoBox.texture = videoPlayer.texture;
            videoPlayer.isLooping = isloop;
            videoBox.SizeToParent();
            videoPlayer.Play();
        }
        #endregion

        #region Texture
        public static Texture2D LoadTextureFromPath(string path) {
            if (string.IsNullOrEmpty(path)) {
                Debug.LogError("Texture path is null or empty");
                return null;
            }
            if (!File.Exists(path)) {
                Debug.LogError($"File not found: {path}");
                return null;
            }

            byte[] bytes = File.ReadAllBytes(path);
            var texture = new Texture2D(2048, 2048, TextureFormat.RGB24, false);
            texture.LoadImage(bytes);
            return texture;
        }

        public static Sprite ConvertToSprite(this Texture2D texture) {
            return Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), Vector2.zero);
        }

        public static void UniversialApplyRendererMat(this GameObject obj, Material material, Texture2D texture2D = null) {
            if (obj.TryGetComponent<SkinnedMeshRenderer>(out var skinned)) {
                material.mainTexture = texture2D == null ? material.mainTexture : texture2D;
                skinned.material = material;
            } else if (obj.TryGetComponent<MeshRenderer>(out var meshRenderer)) {
                material.mainTexture = texture2D == null ? material.mainTexture : texture2D;
                meshRenderer.material = material;
            } else {
                Debug.LogWarning("Object do not contain skin or mesh renderer");
            }
        }

        public static void UniversialApplyRendererTexture(this GameObject obj, Texture2D texture2D) {
            if (obj.TryGetComponent<SkinnedMeshRenderer>(out var skinned)) {
                skinned.material.mainTexture = texture2D;
            } else if (obj.TryGetComponent<MeshRenderer>(out var meshRenderer)) {
                meshRenderer.material.mainTexture = texture2D;
            } else {
                Debug.LogWarning("Object do not contain skin or mesh renderer");
            }
        }
        #endregion
    }
}
