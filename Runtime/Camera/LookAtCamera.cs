// Last edited: 2026-10-27
using UnityEngine;

namespace Porkychopie {
    public class LookAtCamera : MonoBehaviour {
        public enum LookAxes { Free, X, Y, Z, XY, XZ, YZ }

        [UnityEngine.Tooltip("Axes that are allowed to rotate when facing the camera")]
        public LookAxes axes = LookAxes.Free;

        [UnityEngine.Tooltip("Flip the object 180 degrees after facing the camera")]
        public bool flip180 = true;

        [UnityEngine.Tooltip("When true, axis constraints are applied in parent-local space and the object follows parent rotation.")]
        public bool followLocal = false;

        [UnityEngine.Tooltip("Camera to face. Leave empty to fall back to MainCamera.")]
        [SerializeField] Camera cameraToLookAt;

        // LateUpdate so the billboard is solved after the camera has been moved this
        // frame, otherwise the label visibly trails behind CameraMovement.
        void LateUpdate() {
            if (cameraToLookAt == null) cameraToLookAt = Camera.main;
            if (cameraToLookAt == null) return;

            if (followLocal) {
                FollowLocal();
                return;
            }

            Vector3 dir = cameraToLookAt.transform.position - transform.position;
            dir = ApplyAxisMask(dir);
            if (dir.sqrMagnitude < 0.0001f) return;

            transform.LookAt(transform.position + dir.normalized);
            if (flip180) transform.Rotate(0, 180, 0);
        }

        /// <summary>Face the camera using parent-local axis constraints, so rotation stays aligned with the parent.</summary>
        public void FollowLocal() {
            if (cameraToLookAt == null) cameraToLookAt = Camera.main;
            if (cameraToLookAt == null) return;

            Vector3 dir = cameraToLookAt.transform.position - transform.position;
            Transform p = transform.parent;

            // XZ = only yaw around local Y (same as LookAtCameraYonly.FollowLocalY). Keep the object's own up to preserve tilt.
            if (axes == LookAxes.XZ) {
                dir = Vector3.ProjectOnPlane(dir, transform.up);
                if (dir.sqrMagnitude < 0.0001f) return;
                transform.rotation = Quaternion.LookRotation(dir.normalized, transform.up);
                if (flip180) transform.Rotate(0, 180, 0);
                return;
            }

            // General case: constrain direction in parent space (follows parent rotation), keep parent up.
            Vector3 localDir = p != null ? p.InverseTransformDirection(dir) : dir;
            localDir = ApplyAxisMask(localDir);
            if (localDir.sqrMagnitude < 0.0001f) return;

            Vector3 worldDir = p != null ? p.TransformDirection(localDir.normalized) : localDir.normalized;
            Vector3 up = p != null ? p.up : Vector3.up;
            if (Mathf.Abs(Vector3.Dot(worldDir.normalized, up.normalized)) > 0.999f)
                up = p != null ? p.forward : Vector3.forward;

            transform.rotation = Quaternion.LookRotation(worldDir, up);
            if (flip180) transform.Rotate(0, 180, 0);
        }

        private Vector3 ApplyAxisMask(Vector3 dir) {
            switch (axes) {
                case LookAxes.X: dir.y = dir.z = 0f; break;
                case LookAxes.Y: dir.x = dir.z = 0f; break;
                case LookAxes.Z: dir.x = dir.y = 0f; break;
                case LookAxes.XY: dir.z = 0f; break;
                case LookAxes.XZ: dir.y = 0f; break;
                case LookAxes.YZ: dir.x = 0f; break;
            }
            return dir;
        }
    }
}
