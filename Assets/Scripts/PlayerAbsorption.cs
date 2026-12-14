using UnityEngine;

[RequireComponent(typeof(Atom))]
public class PlayerAbsorption : MonoBehaviour
{
    [Header("Absorption Settings")]
    public float absorbRange = 6f;
    [Min(0f)] public float absorptionCooldown = 3f;

    private Atom myAtom;
    private AtomInstability atomInstability;
    private float nextAbsorptionTime;
    private float cooldownUsed;

    public float CooldownRemaining => Mathf.Max(0f, nextAbsorptionTime - Time.time);

    void Awake()
    {
        myAtom = GetComponent<Atom>();
        atomInstability = GetComponent<AtomInstability>();
    }

    void Update()
    {
        if (myAtom == null || myAtom.ballCount <= 0 || !myAtom.isActiveAndEnabled ||
            (GameManager.Instance != null && GameManager.Instance.IsGameEnded))
        {
            HUDManager.Instance?.SetAbsorptionPrompt(false);
            return;
        }

        float remaining = CooldownRemaining;
        if (remaining > 0f)
        {
            HUDManager.Instance?.SetAbsorptionState(false, remaining, cooldownUsed);
            return;
        }

        bool available = HasAvailableHusks();
        if (available && Input.GetMouseButtonDown(1))
        {
            if (AbsorbNearbyHusks() > 0)
            {
                SoundManager.Instance?.PlayAbsorptionActivate();
                cooldownUsed = Mathf.Max(0f, absorptionCooldown);
                nextAbsorptionTime = Time.time + cooldownUsed;
            }
            available = HasAvailableHusks();
        }
        HUDManager.Instance?.SetAbsorptionState(available, CooldownRemaining, cooldownUsed);
    }

    bool HasAvailableHusks()
    {
        float range = absorbRange + myAtom.GetRadius();
        float sqrRange = range * range;
        Vector3 position = transform.position;
        for (int i = 0; i < Ball.AllHusks.Count; i++)
        {
            Ball husk = Ball.AllHusks[i];
            if (husk == null || !husk.CanBeAbsorbed) continue;
            if ((husk.transform.position - position).sqrMagnitude <= sqrRange) return true;
        }
        return false;
    }

    int AbsorbNearbyHusks()
    {
        float range = absorbRange + myAtom.GetRadius();
        float sqrRange = range * range;
        Vector3 position = transform.position;
        int started = 0;
        var budget = atomInstability != null ? atomInstability.BeginAbsorption() : null;
        for (int i = Ball.AllHusks.Count - 1; i >= 0; i--)
        {
            Ball husk = Ball.AllHusks[i];
            if (husk == null || !husk.CanBeAbsorbed) continue;
            if ((husk.transform.position - position).sqrMagnitude > sqrRange) continue;
            husk.StartAbsorb(myAtom, budget);
            if (husk.IsBeingAbsorbedBy(myAtom)) started++;
        }
        return started;
    }

    void OnDisable()
    {
        HUDManager.Instance?.SetAbsorptionPrompt(false);
    }
}
