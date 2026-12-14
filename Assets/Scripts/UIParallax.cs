using UnityEngine;

public class UIParallax : MonoBehaviour
{
    [Header("References")]
    public RectTransform background;
    public RectTransform foreground;

    [Header("Parallax Strength")]
    public Vector2 backgroundMovement = new Vector2(3f, 3f);
    public Vector2 foregroundMovement = new Vector2(8f, 8f);

    [Header("Settings")]
    public float smoothSpeed = 5f;
    public bool invertDirection = false;

    private Vector2 backgroundStart;
    private Vector2 foregroundStart;

    void Awake()
    {
        if (background != null)
            backgroundStart = background.anchoredPosition;

        if (foreground != null)
            foregroundStart = foreground.anchoredPosition;
    }

    void LateUpdate()
    {
        Vector2 mouse = Input.mousePosition;

        Vector2 offset = new Vector2(
            mouse.x / Screen.width * 2f - 1f,
            mouse.y / Screen.height * 2f - 1f
        );

        offset.x = Mathf.Clamp(offset.x, -1f, 1f);
        offset.y = Mathf.Clamp(offset.y, -1f, 1f);

        if (invertDirection)
            offset = -offset;

        float t = 1f - Mathf.Exp(
            -smoothSpeed * Time.unscaledDeltaTime
        );

        if (background != null)
        {
            Vector2 target = backgroundStart +
                Vector2.Scale(offset, backgroundMovement);

            background.anchoredPosition = Vector2.Lerp(
                background.anchoredPosition, target, t
            );
        }

        if (foreground != null)
        {
            Vector2 target = foregroundStart +
                Vector2.Scale(offset, foregroundMovement);

            foreground.anchoredPosition = Vector2.Lerp(
                foreground.anchoredPosition, target, t
            );
        }
    }
}