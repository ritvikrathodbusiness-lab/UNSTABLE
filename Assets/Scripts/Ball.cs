using UnityEngine;
using System.Collections.Generic;

public class Ball : MonoBehaviour
{
    [Header("Combat Stats")]
    public int maxHp = 10;
    public int currentHp = 10;
    public int damage = 2;
    public float attackCooldown = 1f;
    public float attackRange = 0.8f;
    public float combatSpeed = 4f;

    [Header("Formation")]
    public Vector3 targetLocalPosition;
    public float lerpSpeed = 8f;

    [Header("Attack Movement")]
    public float attackMoveMultiplier = 2.5f;
    public float returnSpeedMultiplier = 3f;
    public float attackSideOffset = 0.35f;

    [Header("Tier")]
    public UnitTierData tierData;

    [Header("Husk")]
    public Material huskMaterial;
    public float huskLifetime = 20f;
    public float absorbSpeed = 25f;

    [Header("Absorption Trail")]
    public Material absorptionTrailMaterial;
    public Color absorptionTrailColor = new Color(0.1f, 0.85f, 1f);
    public float absorptionTrailTime = 0.25f;
    public float absorptionTrailWidth = 0.15f;
    public float absorptionTrailMinDistance = 0.1f;

    private TrailRenderer absorptionTrail;

    [Header("Hit Flash")]
    public float hitFlashDuration = 0.1f;
    public float hitFlashIntensity = 2f;

    private MeshRenderer flashRenderer;
    private MaterialPropertyBlock flashProperties;

    private Color originalColor;
    private Color originalEmission;

    private float hitFlashTimer;

    private static readonly int BaseColorID =
        Shader.PropertyToID("_BaseColor");

    private static readonly int EmissionColorID =
        Shader.PropertyToID("_EmissionColor");

    [HideInInspector] public Atom myAtom;

    public static List<Ball> AllHusks = new List<Ball>();

    [HideInInspector] public bool isHusk = false;
    [HideInInspector] public bool isBeingAbsorbed = false;

    // ------------------------------------------------
    // INTERNAL VARIABLES
    // ------------------------------------------------

    private bool initialized = false;
    private bool hasDied = false;

    private Ball targetBall;

    private float nextAttackTime;
    private float retargetTimer;

    private float jiggleSpeed;
    private float jiggleOffset;

    private Vector3 attackOffsetFromTarget;

    private bool wasInCombat = false;

    private Atom targetAbsorbAtom;
    private AtomInstability.AbsorptionBudget absorptionBudget;

    private AtomInstability atomInstability;

    private enum CombatState
    {
        Idle,
        Attacking,
        Returning
    }

    private CombatState combatState = CombatState.Idle;

    // ------------------------------------------------
    // INITIALIZATION
    // ------------------------------------------------

    public void Initialize(
        Atom owner,
        UnitTierData tier,
        float hpMultiplier,
        float damageMultiplier,
        float attackSpeedMultiplier,
        Material fallbackMaterial)
    {
        if (initialized)
            return;

        myAtom = owner;
        tierData = tier;

        if (myAtom != null)
        {
            atomInstability =
                myAtom.GetComponent<AtomInstability>();
        }

        hpMultiplier = Mathf.Max(0.01f, hpMultiplier);
        damageMultiplier = Mathf.Max(0.01f, damageMultiplier);
        attackSpeedMultiplier = Mathf.Max(0.01f, attackSpeedMultiplier);

        float sizeMultiplier = 1f;

        if (tier != null)
        {
            maxHp = tier.maxHP;
            damage = tier.damage;
            attackCooldown = tier.attackCooldown;
            combatSpeed = tier.combatSpeed;

            sizeMultiplier = tier.sizeMultiplier;
        }

        maxHp = Mathf.Max(
            1,
            Mathf.RoundToInt(maxHp * hpMultiplier)
        );

        damage = Mathf.Max(
            1,
            Mathf.RoundToInt(damage * damageMultiplier)
        );

        attackCooldown = Mathf.Max(
            0.05f,
            attackCooldown / attackSpeedMultiplier
        );

        currentHp = maxHp;

        // Apply tier size.
        transform.localScale *= sizeMultiplier;

        // Player uses its atom material; enemies retain tier materials.
        MeshRenderer mr = GetComponentInChildren<MeshRenderer>();
        Material selectedMaterial = fallbackMaterial;
        if (myAtom != null && myAtom.faction == Faction.Enemy &&
            tier != null && tier.material != null)
            selectedMaterial = tier.material;
        if (mr != null && selectedMaterial != null)
            mr.sharedMaterial = selectedMaterial;

        SetupHitFlash();
        initialized = true;
    }

    void Start()
    {
        if (!initialized)
            currentHp = maxHp;

        jiggleSpeed = Random.Range(1.5f, 2.5f);
        jiggleOffset = Random.Range(0f, 10f);
    }

    // ------------------------------------------------
    // MAIN TICK
    // Called by Atom.cs
    // ------------------------------------------------

   public void Tick(float deltaTime)
{
    if (isHusk || hasDied)
        return;

    UpdateHitFlash(deltaTime);

    if (myAtom == null)
    {
        FormationUpdate(deltaTime);
        return;
    }

    bool inCombat = myAtom.AttackerCount > 0;

    if (inCombat)
    {
        if (!wasInCombat)
            BeginCombatImmediately();

        CombatUpdate(deltaTime);
    }
    else
    {
        wasInCombat = false;
        targetBall = null;

        if (combatState != CombatState.Idle)
            ReturnToFormation(deltaTime);
        else
            FormationUpdate(deltaTime);
    }
}

    // ------------------------------------------------
    // BEGIN COMBAT
    // ------------------------------------------------

    public void BeginCombatImmediately()
    {
        if (isHusk || hasDied)
            return;

        wasInCombat = true;

        targetBall = null;
        retargetTimer = 0f;

        // Small stagger between attacks.
        nextAttackTime = Time.time + Random.Range(0f, 0.15f);

        combatState = CombatState.Idle;
    }

    // ------------------------------------------------
    // FORMATION MOVEMENT
    // ------------------------------------------------

    
void FormationUpdate(float deltaTime)
{
    float amplitude = 0.05f;

    float phase =
        Time.time * jiggleSpeed + jiggleOffset;

    if (atomInstability != null)
    {
        amplitude =
            atomInstability.VibrationAmplitude;

        phase =
            atomInstability.VibrationPhase +
            jiggleOffset;
    }

    Vector3 jiggle = new Vector3(
        Mathf.Sin(phase) * amplitude,
        Mathf.Cos(phase * 1.3f) * amplitude,
        Mathf.Sin(phase * 1.7f) * amplitude
    );

    transform.localPosition = Vector3.Lerp(
        transform.localPosition,
        targetLocalPosition + jiggle,
        Mathf.Clamp01(deltaTime * lerpSpeed)
    );
}

    // ------------------------------------------------
    // COMBAT STATE MACHINE
    // ------------------------------------------------

    void CombatUpdate(float deltaTime)
    {
        switch (combatState)
        {
            case CombatState.Idle:
                WaitAndPrepareAttack();
                break;

            case CombatState.Attacking:
                MoveToAttackTarget(deltaTime);
                break;

            case CombatState.Returning:
                ReturnToFormation(deltaTime);
                break;
        }
    }

    // ------------------------------------------------
    // SELECT TARGET
    // ------------------------------------------------

    void WaitAndPrepareAttack()
    {
        if (Time.time < nextAttackTime)
            return;

        if (targetBall == null ||
            targetBall.currentHp <= 0 ||
            !myAtom.IsEngagedWith(targetBall.myAtom) ||
            targetBall.isHusk ||
            Time.time >= retargetTimer)
        {
            targetBall = FindNearestEnemyBall();

            retargetTimer = Time.time + 0.2f;
        }

        if (targetBall == null)
            return;

        Vector3 direction = (
            targetBall.transform.position - transform.position
        ).normalized;

        if (direction.sqrMagnitude < 0.001f)
            direction = Vector3.forward;

        Vector3 sideDirection =
            Vector3.Cross(Vector3.up, direction).normalized;

        float sideOffset = Random.Range(
            -attackSideOffset,
            attackSideOffset
        );

        float stoppingDistance =
            Mathf.Max(0.15f, attackRange * 0.5f);

        float maxSideOffset = stoppingDistance * 0.75f;

        sideOffset = Mathf.Clamp(
            sideOffset,
            -maxSideOffset,
            maxSideOffset
        );

        attackOffsetFromTarget =
            -direction * stoppingDistance +
            sideDirection * sideOffset;

        // Attack directly, without gathering at the center.
        combatState = CombatState.Attacking;
    }

    // ------------------------------------------------
    // ATTACK
    // ------------------------------------------------

   
void MoveToAttackTarget(float deltaTime)
{
    if (targetBall == null ||
        targetBall.currentHp <= 0 ||
            !myAtom.IsEngagedWith(targetBall.myAtom) ||
        targetBall.isHusk)
    {
        combatState = CombatState.Returning;
        return;
    }

    Vector3 attackPosition =
        targetBall.transform.position + attackOffsetFromTarget;

    float speed = combatSpeed * attackMoveMultiplier;

    transform.position = Vector3.MoveTowards(
        transform.position,
        attackPosition,
        speed * deltaTime
    );

    if ((transform.position - attackPosition).sqrMagnitude < 0.04f)
    {
        targetBall.TakeDamage(damage);

        // CAMERA SHAKE: Player successfully attacks.
        if (myAtom != null && myAtom.faction == Faction.Player)
        {
            CameraShake.Instance?.PlayerAttack();
        }

        nextAttackTime = Time.time +
            attackCooldown * Random.Range(0.85f, 1.15f);

        targetBall = null;

        combatState = CombatState.Returning;
    }
}

    // ------------------------------------------------
    // RETURN TO FORMATION
    // ------------------------------------------------

    void ReturnToFormation(float deltaTime)
    {
        Vector3 homePosition;

        if (transform.parent != null)
        {
            homePosition = transform.parent.TransformPoint(
                targetLocalPosition
            );
        }
        else
        {
            homePosition = targetLocalPosition;
        }

        float speed = combatSpeed * returnSpeedMultiplier;

        transform.position = Vector3.MoveTowards(
            transform.position,
            homePosition,
            speed * deltaTime
        );

        if ((transform.position - homePosition).sqrMagnitude < 0.01f)
        {
            transform.localPosition = targetLocalPosition;

            combatState = CombatState.Idle;
        }
    }

    // ------------------------------------------------
    // FIND NEAREST ENEMY
    // ------------------------------------------------

    Ball FindNearestEnemyBall()
    {
        if (myAtom == null) return null;
        Ball nearest = null;
        float minDist = Mathf.Infinity;
        Vector3 position = transform.position;
        var enemies = myAtom.EngagedAtoms;
        for (int i = 0; i < enemies.Count; i++)
        {
            Atom enemy = enemies[i];
            if (enemy == null || !enemy.isActiveAndEnabled || enemy.ballCount <= 0) continue;
            var enemyBalls = enemy.balls;
            for (int j = 0; j < enemyBalls.Count; j++)
            {
                Ball candidate = enemyBalls[j];
                if (candidate == null || candidate.currentHp <= 0 || candidate.isHusk || candidate.hasDied) continue;
                float dist = (position - candidate.transform.position).sqrMagnitude;
                if (dist < minDist)
                {
                    minDist = dist;
                    nearest = candidate;
                }
            }
        }
        return nearest;
    }

    // ------------------------------------------------
    // DAMAGE
    // ------------------------------------------------

    public void TakeDamage(int amount)
{
    if (hasDied || isHusk)
        return;

    currentHp -= amount;
    SoundManager.Instance?.PlayCombatImpact();

    // Impact sparks.
    if (VFXManager.Instance != null)
    {
        VFXManager.Instance.PlayHitSparks(
            transform.position,
            new Color(1f, 0.8f, 0.3f)
        );
    }

    if (currentHp <= 0)
    {
        Die();
    }
    else
    {
        // Flash only if the ball survives.
        PlayHitFlash();
    }
}

    // ------------------------------------------------
    // DEATH / HUSK CONVERSION
    // ------------------------------------------------

    void Die()
{
    if (hasDied)
        return;

    hasDied = true;

    // Remove hit flash before converting into a husk.
    hitFlashTimer = 0f;

    if (flashRenderer != null)
    {
        flashRenderer.SetPropertyBlock(null);
    }
        Atom owner = myAtom;

        bool enemyBall =
            owner != null && owner.faction == Faction.Enemy;

        if (enemyBall)
        {
            // Convert to husk.
            isHusk = true;

            if (!AllHusks.Contains(this))
                AllHusks.Add(this);

            // Detach from the enemy atom.
            transform.SetParent(null, true);

            // Drop slightly.
            transform.position += Vector3.down * 0.3f;

            // Disable collisions.
            Collider[] colliders =
                GetComponentsInChildren<Collider>();

            foreach (Collider col in colliders)
            {
                col.enabled = false;
            }

            // Disable physics interference.
            Rigidbody[] bodies =
                GetComponentsInChildren<Rigidbody>();

            foreach (Rigidbody rb in bodies)
            {
                rb.useGravity = false;
                rb.isKinematic = true;
            }

            // Change appearance to grey.
            MeshRenderer mr = GetComponentInChildren<MeshRenderer>();

            if (mr != null)
            {
                if (huskMaterial != null)
                    mr.material = huskMaterial;
                else
                    mr.material.color = Color.gray;
            }

            Destroy(gameObject, huskLifetime);
        }

        // Notify owning atom.
        if (owner != null)
            owner.OnBallDied(this);

        // Player balls are permanently destroyed.
        if (!enemyBall)
        {
            Destroy(gameObject);
        }
    }

    // ------------------------------------------------
    // ABSORPTION UPDATE
    // ------------------------------------------------

    void Update()
    {
        if (!isHusk || !isBeingAbsorbed)
            return;

        if (targetAbsorbAtom == null)
        {
            isBeingAbsorbed = false;
            absorptionBudget = null;
            StopAbsorptionTrail();
            return;
        }

        Vector3 targetPosition =
            targetAbsorbAtom.transform.position;

        transform.position = Vector3.MoveTowards(
            transform.position,
            targetPosition,
            absorbSpeed * Time.deltaTime
        );

        if ((transform.position - targetPosition).sqrMagnitude < 0.25f)
        {
            CompleteAbsorption();
        }
    }

    // ------------------------------------------------
    // COMPLETE ABSORPTION
    // ------------------------------------------------

    void CompleteAbsorption()
    {
        if (!isBeingAbsorbed || targetAbsorbAtom == null)
            return;

        Atom receivingAtom = targetAbsorbAtom;

        AllHusks.Remove(this);

        isBeingAbsorbed = false;
        isHusk = false;

        targetAbsorbAtom = null;

        // Let the trail fade after the husk disappears.
        StopAbsorptionTrail();

        // Give the player the original ball tier.
        receivingAtom.AddBall(tierData, absorptionBudget);
        absorptionBudget = null;

        Debug.Log(
            $"HUSK ABSORBED: {tierData?.tierName ?? "Default"}"
        );

        Destroy(gameObject);
    }

    // ------------------------------------------------
    // START ABSORPTION
    // ------------------------------------------------

    void StartAbsorptionTrail()
    {
        if (absorptionTrailMaterial == null || absorptionTrail != null)
            return;

        GameObject trailObject = new GameObject("AbsorptionTrail");
        trailObject.transform.SetParent(transform, false);
        trailObject.transform.localPosition = Vector3.zero;
        trailObject.transform.localRotation = Quaternion.identity;
        trailObject.transform.localScale = Vector3.one;

        absorptionTrail = trailObject.AddComponent<TrailRenderer>();
        absorptionTrail.emitting = false;
        absorptionTrail.sharedMaterial = absorptionTrailMaterial;
        absorptionTrail.time = Mathf.Max(0.01f, absorptionTrailTime);
        absorptionTrail.minVertexDistance = Mathf.Max(0.01f, absorptionTrailMinDistance);
        absorptionTrail.startWidth = absorptionTrailWidth;
        absorptionTrail.endWidth = 0f;
        absorptionTrail.startColor = absorptionTrailColor;

        Color endColor = absorptionTrailColor;
        endColor.a = 0f;
        absorptionTrail.endColor = endColor;
        absorptionTrail.alignment = LineAlignment.View;
        absorptionTrail.numCornerVertices = 0;
        absorptionTrail.numCapVertices = 0;
        absorptionTrail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        absorptionTrail.receiveShadows = false;
        absorptionTrail.Clear();
        absorptionTrail.emitting = true;
        absorptionTrail.AddPosition(transform.position);
    }

    void StopAbsorptionTrail()
    {
        if (absorptionTrail == null)
            return;

        // Record the final position before detaching the trail.
        absorptionTrail.AddPosition(transform.position);
        absorptionTrail.emitting = false;
        absorptionTrail.transform.SetParent(null, true);
        Destroy(absorptionTrail.gameObject, absorptionTrail.time + 0.1f);
        absorptionTrail = null;
    }

    public bool IsBeingAbsorbedBy(Atom atom)
        {
            return isHusk &&
                isBeingAbsorbed &&
                targetAbsorbAtom == atom;
        }

   public bool CanBeAbsorbed
{
    get
    {
        return isHusk && !isBeingAbsorbed;
    }
}

    public void StartAbsorb(Atom atom, AtomInstability.AbsorptionBudget budget = null)
    {
       if (!CanBeAbsorbed ||
            atom == null ||
            atom.ballCount <= 0 ||
            !atom.isActiveAndEnabled)
        {
            return;
        }

        isBeingAbsorbed = true;
        targetAbsorbAtom = atom;
        absorptionBudget = budget;

        Rigidbody[] bodies =
            GetComponentsInChildren<Rigidbody>();

        foreach (Rigidbody rb in bodies)
        {
            rb.useGravity = false;
            rb.isKinematic = true;
        }

        StartAbsorptionTrail();

        Debug.Log("HUSK ABSORPTION STARTED!");
    }

    void SetupHitFlash()
{
    flashRenderer = GetComponentInChildren<MeshRenderer>();

    if (flashRenderer == null)
        return;

    flashProperties = new MaterialPropertyBlock();

    Material mat = flashRenderer.sharedMaterial;

    if (mat == null)
        return;

    originalColor = mat.HasProperty(BaseColorID)
        ? mat.GetColor(BaseColorID)
        : Color.white;

    originalEmission = mat.HasProperty(EmissionColorID)
        ? mat.GetColor(EmissionColorID)
        : Color.black;
}

void PlayHitFlash()
{
    if (flashRenderer == null || flashProperties == null)
        return;

    hitFlashTimer = hitFlashDuration;

    flashRenderer.GetPropertyBlock(flashProperties);

    flashProperties.SetColor(BaseColorID, Color.white);

    flashProperties.SetColor(
        EmissionColorID,
        Color.white * hitFlashIntensity
    );

    flashRenderer.SetPropertyBlock(flashProperties);
}

void UpdateHitFlash(float deltaTime)
{
    if (hitFlashTimer <= 0f)
        return;

    if (flashRenderer == null || flashProperties == null)
        return;

    hitFlashTimer = Mathf.Max(
        0f,
        hitFlashTimer - deltaTime
    );

    float t = hitFlashTimer /
              Mathf.Max(0.001f, hitFlashDuration);

    flashRenderer.GetPropertyBlock(flashProperties);

    flashProperties.SetColor(
        BaseColorID,
        Color.Lerp(originalColor, Color.white, t)
    );

    flashProperties.SetColor(
        EmissionColorID,
        Color.Lerp(
            originalEmission,
            Color.white * hitFlashIntensity,
            t
        )
    );

    flashRenderer.SetPropertyBlock(flashProperties);
}

    // ------------------------------------------------
    // CLEANUP
    // ------------------------------------------------

    void OnDestroy()
    {
        AllHusks.Remove(this);
    }
}
