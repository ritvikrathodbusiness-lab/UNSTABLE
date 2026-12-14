using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class HUDManager : MonoBehaviour
{
    public static HUDManager Instance { get; private set; }

    [Header("Absorption UI")]
    public GameObject absorptionPrompt;
    public TMP_Text absorptionPromptText;
    public Image cooldownFill;
    public Color readyColor = new Color(0.4f, 0.9f, 1f);
    public Color cooldownColor = new Color(0.65f, 0.7f, 0.75f);

    private int lastTenths = -1;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
        if (absorptionPromptText == null && absorptionPrompt != null)
            absorptionPromptText = absorptionPrompt.GetComponentInChildren<TMP_Text>(true);
        SetAbsorptionPrompt(false);
    }

    public void SetAbsorptionPrompt(bool visible)
    {
        SetAbsorptionState(visible, 0f, 0f);
    }

    public void SetAbsorptionState(bool available, float remaining, float duration)
    {
        bool cooling = remaining > 0f;
        bool visible = available || cooling;
        if (absorptionPrompt != null && absorptionPrompt.activeSelf != visible)
            absorptionPrompt.SetActive(visible);
        if (cooldownFill != null)
        {
            cooldownFill.fillAmount = cooling && duration > 0f ? Mathf.Clamp01(1f - remaining / duration) : 1f;
            cooldownFill.color = cooling ? cooldownColor : readyColor;
        }
        if (!visible)
        {
            lastTenths = -1;
            return;
        }
        int tenths = cooling ? Mathf.CeilToInt(remaining * 10f) : 0;
        if (absorptionPromptText != null && tenths != lastTenths)
        {
            absorptionPromptText.text = cooling ? $"ABSORPTION RECHARGING ({tenths / 10f:0.0}s)" : "RIGHT CLICK TO ABSORB";
            absorptionPromptText.color = cooling ? cooldownColor : readyColor;
        }
        lastTenths = tenths;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }
}
