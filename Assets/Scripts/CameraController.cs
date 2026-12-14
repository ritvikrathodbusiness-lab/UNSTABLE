
using UnityEngine;

[RequireComponent(typeof(Camera))]
public class CameraController : MonoBehaviour
{
    [Header("References")]
    public Transform target;

    [Header("Camera Follow")]
    public float smoothTime = 0.3f;
    public float followDistance = 20f;
    public float pitch = 60f;

    [Header("Orthographic Zoom")]
    public float baseOrthographicSize = 8f;
    public float zoomPerBall = 0.25f;

    public float minOrthographicSize = 8f;
    public float maxOrthographicSize = 25f;

    public float zoomSmoothTime = 0.3f;

    private Camera cam;
    private Atom targetAtom;
    private CameraShake cameraShake;

    private Vector3 velocity = Vector3.zero;
    private float zoomVelocity;

    private Vector3 smoothPosition;

    private bool cinematicZoomActive;
    private float cinematicZoomSize;

    void Awake()
    {
        cam = GetComponent<Camera>();
        cam.orthographic = true;

        cameraShake = GetComponent<CameraShake>();

        smoothPosition = transform.position;

        if (target != null)
        {
            targetAtom = target.GetComponent<Atom>();
        }
    }

    void LateUpdate()
    {
        if (target == null)
            return;

        if (targetAtom == null)
        {
            targetAtom = target.GetComponent<Atom>();
        }

        // Get current ball count.
        int ballCount = targetAtom != null
            ? targetAtom.ballCount
            : 1;

        // Calculate desired orthographic zoom.
        float targetSize = baseOrthographicSize +
                           (zoomPerBall * ballCount);

        targetSize = Mathf.Clamp(
            targetSize,
            minOrthographicSize,
            maxOrthographicSize
        );

        if (cinematicZoomActive)
        {
            targetSize = cinematicZoomSize;
        }
        // Smoothly zoom the camera.
        cam.orthographicSize = Mathf.SmoothDamp(
            cam.orthographicSize,
            targetSize,
            ref zoomVelocity,
            zoomSmoothTime
        );

        // Calculate camera position.
        Quaternion rotation = Quaternion.Euler(pitch, 0f, 0f);

        Vector3 offset = rotation *
                         new Vector3(0f, 0f, -followDistance);

        Vector3 targetPosition = target.position + offset;

        // Smooth follow without including camera shake.
        smoothPosition = Vector3.SmoothDamp(
            smoothPosition,
            targetPosition,
            ref velocity,
            smoothTime
        );

        transform.position = smoothPosition;

        transform.LookAt(target);

        // Apply camera shake after movement and rotation.
        if (cameraShake != null && cameraShake.isActiveAndEnabled)
        {
            transform.position += cameraShake.GetShakeOffset();
        }
    }

    public void SetCinematicZoom(float size)
    {
        cinematicZoomActive = true;
        cinematicZoomSize = Mathf.Max(1f, size);
    }
}
