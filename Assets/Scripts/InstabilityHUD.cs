
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class InstabilityHUD : MonoBehaviour
{
    [Header("Player Reference")]
    public AtomInstability atomInstability;

    [Header("UI References")]
    public Image barFill;
    public TMP_Text percentageText;
    public TMP_Text statusText;

    [Header("Stage Colors")]
    public Color stableColor =
        new Color(0.33f, 0.85f, 0.93f);

    public Color excitedColor =
        new Color(0.4f, 0.9f, 0.6f);

    public Color unstableColor =
        new Color(0.92f, 0.8f, 0.32f);

    public Color criticalColor =
        new Color(1f, 0.55f, 0.2f);

    public Color meltdownColor =
        new Color(1f, 0.2f, 0.2f);

    [Header("Animation")]
    public float fillSmoothSpeed = 5f;
    public float pulseSpeed = 8f;

    private float displayedInstability;
    private int previousPercentage = -1;
    private int previousStage = -1;

    void Update()
    {
        if (atomInstability == null)
            return;

        float instability =
            atomInstability.Instability;

        // Smoothly animate the fill.
        displayedInstability = Mathf.Lerp(
            displayedInstability,
            instability,
            1f - Mathf.Exp(
                -fillSmoothSpeed * Time.deltaTime
            )
        );

        if (barFill != null)
            barFill.fillAmount = displayedInstability;

        // Only update text when percentage changes.
        int percentage = Mathf.FloorToInt(
            instability * 100f
        );

        if (percentage != previousPercentage)
        {
            if (percentageText != null)
                percentageText.text = $"{percentage}%";

            previousPercentage = percentage;
        }

        int stage = GetStage(instability);

        // Only update status when stage changes.
        if (stage != previousStage)
        {
            UpdateStatus(stage);
            previousStage = stage;
        }

        Color currentColor = GetStageColor(stage);

        // Pulse during imminent meltdown.
        if (instability >= 0.9f)
        {
            float pulse =
                (Mathf.Sin(Time.unscaledTime *
                pulseSpeed) + 1f) * 0.5f;

            currentColor = Color.Lerp(
                meltdownColor * 0.6f,
                meltdownColor,
                pulse
            );

            currentColor.a = 1f;
        }

        if (barFill != null)
            barFill.color = currentColor;

        if (percentageText != null)
            percentageText.color = currentColor;

        if (statusText != null)
            statusText.color = currentColor;
    }

    int GetStage(float instability)
    {
        if (instability >= 1f) return 5;
        if (instability >= 0.9f) return 4;
        if (instability >= 0.7f) return 3;
        if (instability >= 0.45f) return 2;
        if (instability >= 0.2f) return 1;

        return 0;
    }

    Color GetStageColor(int stage)
    {
        switch (stage)
        {
            case 0: return stableColor;
            case 1: return excitedColor;
            case 2: return unstableColor;
            case 3: return criticalColor;
            default: return meltdownColor;
        }
    }

    void UpdateStatus(int stage)
    {
        if (statusText == null)
            return;

        switch (stage)
        {
            case 0:
                statusText.text = "STABLE";
                break;

            case 1:
                statusText.text = "EXCITED";
                break;

            case 2:
                statusText.text = "UNSTABLE";
                break;

            case 3:
                statusText.text = "CRITICAL INSTABILITY";
                break;

            case 4:
                statusText.text = "MELTDOWN IMMINENT";
                break;

            case 5:
                statusText.text = "CONTAINMENT FAILED";
                break;
        }
    }
}
