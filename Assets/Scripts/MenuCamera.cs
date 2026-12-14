using UnityEngine;

public class MenuCamera : MonoBehaviour
{
    public float horizontalAngle = 1.5f;
    public float verticalAngle = 1f;
    public float smoothSpeed = 4f;
    private Quaternion initialRotation;
    void Awake() { initialRotation = transform.rotation; }
    void LateUpdate()
    {
        Vector3 mouse = Input.mousePosition;
        float x = Mathf.Clamp(mouse.x / Mathf.Max(1, Screen.width) * 2f - 1f, -1f, 1f);
        float y = Mathf.Clamp(mouse.y / Mathf.Max(1, Screen.height) * 2f - 1f, -1f, 1f);
        Quaternion target = initialRotation * Quaternion.Euler(-y * verticalAngle, x * horizontalAngle, 0f);
        transform.rotation = Quaternion.Slerp(transform.rotation, target, 1f - Mathf.Exp(-smoothSpeed * Time.unscaledDeltaTime));
    }
}
