using UnityEngine;

public class MenuAtom : MonoBehaviour
{
    public Camera menuCamera;
    public Transform rotatingVisual;
    [Header("Motion")]
    public float followDistance = 0.35f;
    public float followSpeed = 4f;
    public float floatAmplitude = 0.12f;
    public float floatSpeed = 1.5f;
    public Vector3 rotationSpeed = new Vector3(10, 25, 5);
    [Header("Excitement")]
    public float idleVibration = 0.01f;
    public float excitedVibration = 0.09f;
    public float vibrationSpeed = 35f;
    private Vector3 origin;
    private Vector3 offset;
    private bool excited;
    private float vibration;
    void Awake()
    {
        origin = transform.position;
        if (!menuCamera) menuCamera = Camera.main;
        if (!rotatingVisual) rotatingVisual = transform;
    }
    public void SetExcited(bool value) { excited = value; }
    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        float time = Time.unscaledTime;
        float t = 1f - Mathf.Exp(-followSpeed * dt);
        Vector3 right = menuCamera ? menuCamera.transform.right : Vector3.right;
        Vector3 up = menuCamera ? menuCamera.transform.up : Vector3.up;
        Vector3 mouse = Input.mousePosition;
        float x = Mathf.Clamp(mouse.x / Mathf.Max(1, Screen.width) * 2f - 1f, -1f, 1f);
        float y = Mathf.Clamp(mouse.y / Mathf.Max(1, Screen.height) * 2f - 1f, -1f, 1f);
        offset = Vector3.Lerp(offset, (right * x + up * y) * followDistance, t);
        vibration = Mathf.Lerp(vibration, excited ? excitedVibration : idleVibration, t);
        transform.position = origin + offset + up * (Mathf.Sin(time * floatSpeed) * floatAmplitude) + (right * Mathf.Sin(time * vibrationSpeed) + up * Mathf.Cos(time * vibrationSpeed * 1.3f)) * vibration;
        rotatingVisual.Rotate(rotationSpeed * dt * (excited ? 2f : 1f), Space.Self);
    }
}
