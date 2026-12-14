using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections;

public class FirstRunTutorial : MonoBehaviour
{
    [System.Serializable]
    public class Slide
    {
        public Sprite background;
        public Sprite foreground;

        [Tooltip("Normalized button rectangle from bottom left.")]
        public Rect buttonArea =
            new Rect(0.325f, 0.215f, 0.35f, 0.08f);
    }

    [Header("Tutorial Settings")]
    [SerializeField] private bool alwaysShowForTesting;

    [SerializeField] private Slide[] slides =
    {
        new Slide(),
        new Slide(),
        new Slide()
    };

    [SerializeField] private bool previewButtonArea;
    [SerializeField] private bool pauseAudio = false;

    [Header("Parallax Settings")]
    [SerializeField] private bool enableParallax = true;

    [SerializeField] private Vector2 backgroundMovement =
        new Vector2(5f, 5f);

    [SerializeField] private Vector2 foregroundMovement =
        new Vector2(15f, 15f);

    [SerializeField] private float smoothSpeed = 5f;
    [SerializeField] private bool invertDirection;

    [Header("Appearance")]
    [SerializeField] private Color backdropColor =
        new Color32(8, 12, 20, 255);

    [Range(0.5f, 0.98f)]
    [SerializeField] private float slideScreenCoverage = 0.9f;

    private const string Key =
        "Unstable_TutorialCompleted_v1";

    private GameObject overlay;

    private Image backgroundImage;
    private Image foregroundImage;
    private Image hitImage;

    private RectTransform backgroundRect;
    private RectTransform foregroundRect;
    private RectTransform hitRect;

    private AspectRatioFitter fitter;

    private int page;
    private bool showing;
    private bool finishing;

    private bool previousAudioPause;
    private float previousScale;

    private PlayerController movement;
    private PlayerAbsorption absorption;

    private bool movementWasEnabled;
    private bool absorptionWasEnabled;

    void Start()
    {
        if (!alwaysShowForTesting &&
            PlayerPrefs.GetInt(Key, 0) == 1)
            return;

        if (slides == null || slides.Length == 0)
            return;

        foreach (var slide in slides)
        {
            if (slide == null ||
                slide.background == null ||
                slide.foreground == null)
            {
                Debug.LogWarning(
                    "Assign background and foreground for every tutorial slide."
                );

                return;
            }
        }

        if (FindFirstObjectByType<EventSystem>() == null)
        {
            Debug.LogWarning(
                "Tutorial requires an EventSystem."
            );

            return;
        }

        previousScale = Time.timeScale;
        previousAudioPause = AudioListener.pause;

        Time.timeScale = 0f;

        if (pauseAudio)
            AudioListener.pause = true;

        movement = FindFirstObjectByType<PlayerController>();
        absorption = FindFirstObjectByType<PlayerAbsorption>();

        if (movement != null)
        {
            movementWasEnabled = movement.enabled;
            movement.enabled = false;
        }

        if (absorption != null)
        {
            absorptionWasEnabled = absorption.enabled;
            absorption.enabled = false;
        }

        page = 0;
        showing = true;

        Build();
        ShowPage();
    }

    // ------------------------------------------------
    // CREATE UI
    // ------------------------------------------------

    RectTransform MakeRect(string objectName, Transform parent)
    {
        GameObject go = new GameObject(
            objectName,
            typeof(RectTransform)
        );

        RectTransform rect =
            go.GetComponent<RectTransform>();

        rect.SetParent(parent, false);

        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;

        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        return rect;
    }

    void Build()
    {
        overlay = new GameObject(
            "Tutorial Canvas",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster)
        );

        overlay.transform.SetParent(transform, false);

        Canvas canvas = overlay.GetComponent<Canvas>();

        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 30000;

        CanvasScaler scaler =
            overlay.GetComponent<CanvasScaler>();

        scaler.uiScaleMode =
            CanvasScaler.ScaleMode.ScaleWithScreenSize;

        scaler.referenceResolution =
            new Vector2(1920f, 1080f);

        scaler.matchWidthOrHeight = 0.5f;

        // Fullscreen backdrop.

        Image backdrop = MakeRect(
            "Backdrop",
            overlay.transform
        ).gameObject.AddComponent<Image>();

        backdrop.color = backdropColor;
        backdrop.raycastTarget = true;

        // Available slide area.

        RectTransform frame = MakeRect(
            "Slide Frame",
            backdrop.transform
        );

        float margin = (1f - slideScreenCoverage) * 0.5f;

        frame.anchorMin = new Vector2(margin, margin);
        frame.anchorMax = Vector2.one -
            new Vector2(margin, margin);

        // Aspect ratio container.

        RectTransform slideContainer = MakeRect(
            "Slide Container",
            frame
        );

        fitter = slideContainer.gameObject
            .AddComponent<AspectRatioFitter>();

        fitter.aspectMode =
            AspectRatioFitter.AspectMode.FitInParent;

        // Background layer.

        backgroundRect = MakeRect(
            "Background Layer",
            slideContainer
        );

        backgroundImage = backgroundRect.gameObject
            .AddComponent<Image>();

        backgroundImage.raycastTarget = false;

        // Foreground layer.

        foregroundRect = MakeRect(
            "Foreground Layer",
            slideContainer
        );

        foregroundImage = foregroundRect.gameObject
            .AddComponent<Image>();

        foregroundImage.raycastTarget = false;

        // Button follows foreground parallax.

        hitRect = MakeRect(
            "Invisible Next Button",
            foregroundRect
        );

        hitImage = hitRect.gameObject.AddComponent<Image>();

        Button button = hitRect.gameObject
            .AddComponent<Button>();

        button.targetGraphic = hitImage;

        button.transition =
            Selectable.Transition.None;

        Navigation nav = button.navigation;
        nav.mode = Navigation.Mode.None;
        button.navigation = nav;

        button.onClick.AddListener(Next);

        // Hover audio.

        EventTrigger trigger = hitRect.gameObject
            .AddComponent<EventTrigger>();

        EventTrigger.Entry hoverEntry =
            new EventTrigger.Entry();

        hoverEntry.eventID =
            EventTriggerType.PointerEnter;

        hoverEntry.callback.AddListener(
            _ => SoundManager.Instance?.PlayButtonHover()
        );

        trigger.triggers.Add(hoverEntry);
    }

    // ------------------------------------------------
    // DISPLAY SLIDE
    // ------------------------------------------------

    void ShowPage()
    {
        Slide slide = slides[page];

        backgroundImage.sprite = slide.background;
        foregroundImage.sprite = slide.foreground;

        fitter.aspectRatio =
            slide.background.rect.width /
            slide.background.rect.height;

        ApplyButtonArea();
    }

    void ApplyButtonArea()
    {
        Rect r = slides[page].buttonArea;

        hitRect.anchorMin =
            new Vector2(r.xMin, r.yMin);

        hitRect.anchorMax =
            new Vector2(r.xMax, r.yMax);

        hitRect.offsetMin = Vector2.zero;
        hitRect.offsetMax = Vector2.zero;

        hitImage.color = previewButtonArea
            ? new Color(0f, 1f, 0f, 0.35f)
            : Color.clear;
    }

    // ------------------------------------------------
    // PARALLAX
    // ------------------------------------------------

    void LateUpdate()
    {
        if (!showing || finishing || overlay == null)
            return;

        ApplyButtonArea();
        UpdateParallax();
    }

    void UpdateParallax()
    {
        Vector2 offset = Vector2.zero;

        if (enableParallax)
        {
            Vector2 mouse = Input.mousePosition;

            offset = new Vector2(
                mouse.x / Mathf.Max(1, Screen.width) * 2f - 1f,
                mouse.y / Mathf.Max(1, Screen.height) * 2f - 1f
            );

            offset.x = Mathf.Clamp(offset.x, -1f, 1f);
            offset.y = Mathf.Clamp(offset.y, -1f, 1f);

            if (invertDirection)
                offset = -offset;
        }

        float t = 1f - Mathf.Exp(
            -Mathf.Max(0f, smoothSpeed) *
            Time.unscaledDeltaTime
        );

        Vector2 backgroundTarget = Vector2.Scale(
            offset,
            backgroundMovement
        );

        Vector2 foregroundTarget = Vector2.Scale(
            offset,
            foregroundMovement
        );

        backgroundRect.anchoredPosition = Vector2.Lerp(
            backgroundRect.anchoredPosition,
            backgroundTarget,
            t
        );

        foregroundRect.anchoredPosition = Vector2.Lerp(
            foregroundRect.anchoredPosition,
            foregroundTarget,
            t
        );
    }

    // ------------------------------------------------
    // NEXT PAGE
    // ------------------------------------------------

    void Next()
    {
        if (!showing || finishing)
            return;

        SoundManager.Instance?.PlayButtonClick();

        if (page + 1 < slides.Length)
        {
            page++;
            ShowPage();
            return;
        }

        finishing = true;

        PlayerPrefs.SetInt(Key, 1);
        PlayerPrefs.Save();

        overlay.SetActive(false);

        StartCoroutine(ResumeNextFrame());
    }

    IEnumerator ResumeNextFrame()
    {
        yield return null;
        Restore();
    }

    // ------------------------------------------------
    // RESTORE GAMEPLAY
    // ------------------------------------------------

    void Restore()
    {
        if (!showing)
            return;

        showing = false;

        Time.timeScale = previousScale;

        if (pauseAudio)
            AudioListener.pause = previousAudioPause;

        if (movement != null)
            movement.enabled = movementWasEnabled;

        if (absorption != null)
            absorption.enabled = absorptionWasEnabled;

        if (overlay != null)
        {
            Destroy(overlay);
            overlay = null;
        }
    }

    void OnDisable()
    {
        if (overlay != null)
            overlay.SetActive(false);

        Restore();
    }

    void OnDestroy()
    {
        Restore();
    }

    [ContextMenu("Reset Tutorial Progress")]
    public void ResetProgress()
    {
        PlayerPrefs.DeleteKey(Key);
        PlayerPrefs.Save();
    }
}