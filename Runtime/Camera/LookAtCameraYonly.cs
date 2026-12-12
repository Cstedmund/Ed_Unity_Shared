using UnityEngine;

public class LookAtCameraYonly : MonoBehaviour
{
    [Tooltip("Camera to face. Leave empty to fall back to Camera.main.")]
    [SerializeField] private Camera cameraToLookAt;
    public bool OnlyY = false;
    [Tooltip("When true, rotate around this object's local Y axis instead of world Y.")]
    public bool followLocalY = false;

    void Start() {
        if (cameraToLookAt == null) cameraToLookAt = Camera.main;
    }

    void LateUpdate() {
        if (cameraToLookAt == null) cameraToLookAt = Camera.main;
        if (cameraToLookAt == null) return;

        if (followLocalY) {
            FollowLocalY();
            return;
        }

        Vector3 v = cameraToLookAt.transform.position;
        if (OnlyY) v.y = transform.position.y;
        transform.LookAt(v);
        transform.Rotate(0, 180, 0);
    }

    /// <summary>Face the camera by rotating only around the object's local Y axis.</summary>
    public void FollowLocalY() {
        if (cameraToLookAt == null) cameraToLookAt = Camera.main;
        if (cameraToLookAt == null) return;

        Vector3 dir = cameraToLookAt.transform.position - transform.position;
        dir = Vector3.ProjectOnPlane(dir, transform.up);
        if (dir.sqrMagnitude < 0.0001f) return;

        transform.rotation = Quaternion.LookRotation(dir.normalized, transform.up);
        transform.Rotate(0, 180, 0);
    }
}
