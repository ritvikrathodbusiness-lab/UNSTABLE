using UnityEngine;

[RequireComponent(typeof(Atom))]
public class AtomInstability : MonoBehaviour
{
    [Header("Instability (percentage points)")]
    [Range(0f, 99f)] public float startingInstability = 0f;
    [Min(0f)] public float initialGainPerSecond = 2f;
    [Min(0f)] public float gainAcceleration = 0.035f;
    [Min(0f)] public float sizePenaltyPerBall = 0.05f;

    [Header("Reduction Per Absorbed Ball (%)")]
    [Range(0f, 100f)] public float stableReward = 10f;
    [Range(0f, 100f)] public float excitedReward = 15f;
    [Range(0f, 100f)] public float strangeReward = 20f;
    [Range(0f, 100f)] public float radioactiveReward = 25f;

    [Header("Absorption Balance")]
    [Range(0f, 100f)] public float maxReductionPerActivation = 25f;
    [Min(0)] public int diminishingReturnsStart = 5;
    [Min(0f)] public float diminishingReturnsFactor = 0.05f;

    public sealed class AbsorptionBudget
    {
        internal float remaining;
        internal float multiplier;
        internal AtomInstability owner;
    }

    public AbsorptionBudget BeginAbsorption()
    {
        return new AbsorptionBudget
        {
            owner = this,
            remaining = Mathf.Clamp(maxReductionPerActivation, 0f, 100f),
            multiplier = 1f / (1f + Mathf.Max(0, myAtom.ballCount - diminishingReturnsStart)
                * Mathf.Max(0f, diminishingReturnsFactor))
        };
    }

    [Header("Nucleus Vibration")]
    public float minVibrationAmplitude = 0.05f;
    public float maxVibrationAmplitude = 1.2f;
    public float minVibrationSpeed = 2f;
    public float maxVibrationSpeed = 40f;
    public float transitionSpeed = 3f;

    [Header("Runtime Debug")]
    [SerializeField] private float elapsedTime;
    [SerializeField, Range(0f, 1f)] private float instability;
    [SerializeField, Range(0f, 1f)] private float visualInstability;
    [SerializeField] private float currentGainRate;
    [SerializeField] private float lastAbsorptionReduction;
    private Atom myAtom;
    public float Instability => instability;
    public float VisualInstability => visualInstability;
    public float ElapsedTime => elapsedTime;
    public bool IsStabilizing => false;
    public float VibrationAmplitude { get; private set; }
    public float VibrationSpeed { get; private set; }
    public float VibrationPhase { get; private set; }

    void Awake()
    {
        myAtom = GetComponent<Atom>();
        instability = visualInstability = Mathf.Clamp(startingInstability, 0f, 99f) / 100f;
        elapsedTime = 0f;
        currentGainRate = Mathf.Max(0f, initialGainPerSecond) + Mathf.Max(0f, sizePenaltyPerBall) * Mathf.Max(0, myAtom.ballCount);
        VibrationAmplitude = minVibrationAmplitude;
        VibrationSpeed = minVibrationSpeed;
    }

    void Update()
    {
        if (myAtom == null || myAtom.faction != Faction.Player ||
            !myAtom.isActiveAndEnabled || myAtom.ballCount <= 0 ||
            (GameManager.Instance != null && GameManager.Instance.IsGameEnded)) return;

        float dt = Time.deltaTime;
        float acceleration = Mathf.Max(0f, gainAcceleration);
        float initialRate = Mathf.Max(0f, initialGainPerSecond);
        float sizeRate = Mathf.Max(0f, sizePenaltyPerBall) * myAtom.ballCount;
        float averageRate = initialRate + acceleration * (elapsedTime + dt * 0.5f) + sizeRate;
        elapsedTime += dt;
        currentGainRate = initialRate + acceleration * elapsedTime + sizeRate;
        instability = Mathf.Clamp01(instability + averageRate * dt / 100f);

        visualInstability = Mathf.MoveTowards(visualInstability, instability, transitionSpeed * dt);
        float intensity = visualInstability * visualInstability;
        VibrationAmplitude = Mathf.Lerp(minVibrationAmplitude, maxVibrationAmplitude, intensity);
        VibrationSpeed = Mathf.Lerp(minVibrationSpeed, maxVibrationSpeed, intensity);
        VibrationPhase += VibrationSpeed * dt;

        if (dt > 0f && instability >= 0.85f && instability < 1f)
            SoundManager.Instance?.PlayCriticalWarning();
    }

    public void StabilizeFromAbsorption(UnitTierData tier, AbsorptionBudget budget = null)
    {
        if (!isActiveAndEnabled || myAtom == null || !myAtom.isActiveAndEnabled ||
            myAtom.faction != Faction.Player || myAtom.ballCount <= 0 || instability >= 1f) return;
        if (budget == null || budget.owner != this || budget.remaining <= 0f) return;
        float reward = stableReward;
        switch (tier != null ? tier.tierName : "Stable")
        {
            case "Excited": reward = excitedReward; break;
            case "Strange": reward = strangeReward; break;
            case "Radioactive": reward = radioactiveReward; break;
        }
        float reduction = Mathf.Min(budget.remaining, Mathf.Max(0f, reward) * budget.multiplier);
        float before = instability;
        instability = Mathf.Clamp01(instability - reduction / 100f);
        lastAbsorptionReduction = (before - instability) * 100f;
        // Spend the awarded amount even if instability was already near zero.
        budget.remaining = Mathf.Max(0f, budget.remaining - reduction);
    }

    public void RecalculateInstability() { }
}
