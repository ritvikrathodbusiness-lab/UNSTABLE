
using System.Collections.Generic;
using UnityEngine;

public enum Faction
{
    Player,
    Enemy
}

public class Atom : MonoBehaviour
{
    public static List<Atom> AllAtoms = new List<Atom>();

    [Header("Atom Settings")]
    public Faction faction = Faction.Player;
    public int ballCount = 2;
    public GameObject ballPrefab;
    public float ballRadius = 0.5f;

    [Header("Stat Multipliers")]
    public float hpMultiplier = 1f;
    public float damageMultiplier = 1f;
    public float attackSpeedMultiplier = 1f;

    [Header("Ball Tier Setup")]
    public UnitTierData defaultTier;

    public bool randomizeStartingTiers = false;

    public UnitTierData[] possibleTiers;
    public float[] tierWeights;

    [Header("Visuals")]
    public Material ballMaterial;
    public GameObject labelPrefab;
    public ElectronCloud electronCloud;

    [HideInInspector] public List<Ball> balls = new List<Ball>();
    [HideInInspector] public Atom opponent;

    [Header("Multiple Attackers (Player Only)")]
    public bool allowMultipleAttackers = false;
    [Min(0)] public int maxAttackers = 3; // 0 = unlimited when enabled.
    private readonly List<Atom> engagedAtoms = new List<Atom>();
    public IReadOnlyList<Atom> EngagedAtoms => engagedAtoms;
    public int AttackerCount => engagedAtoms.Count;
    public bool IsEngagedWith(Atom other) => other != null && engagedAtoms.Contains(other);

    private AtomLabel label;
    private float battleCheckTimer;

    private float radiusBeforeBattle;

    private List<Vector3> explosionBallOffsets =
        new List<Vector3>();

    private List<Color> explosionBallColors =
        new List<Color>();    // ------------------------------------------------
    // INITIALIZATION
    // ------------------------------------------------

    void OnEnable()
    {
        if (!AllAtoms.Contains(this))
            AllAtoms.Add(this);
    }

    void OnDisable()
    {
        AllAtoms.Remove(this);

        EndBattle();
    }

    void Start()
    {
        SpawnBalls();

        if(GetComponent<PlayerController>() == true)
        {
        SetupLabel();
        }
    }

    void Update()
    {
        if (Time.time >= battleCheckTimer)
        {
            CheckForBattle();
            battleCheckTimer = Time.time + 0.2f;
        }

        // Update all living balls.
        for (int i = 0; i < balls.Count; i++)
        {
            Ball ball = balls[i];

            if (ball != null && ball.currentHp > 0)
            {
                ball.Tick(Time.deltaTime);
            }
        }
    }

    // ------------------------------------------------
    // ATOM SIZE
    // ------------------------------------------------

    public float GetRadius()
    {
        return ballRadius * 1.25f *
               Mathf.Pow(Mathf.Max(0, ballCount), 1f / 3f);
    }

    // ------------------------------------------------
    // BATTLE SYSTEM
    // ------------------------------------------------

    int CombatLimit => faction == Faction.Player && allowMultipleAttackers
        ? (maxAttackers <= 0 ? int.MaxValue : maxAttackers) : 1;

    void CheckForBattle()
    {
        if (ballCount <= 0) { EndBattle(); return; }

        for (int i = engagedAtoms.Count - 1; i >= 0; i--)
        {
            Atom other = engagedAtoms[i];
            if (other == null || !other.isActiveAndEnabled || other.ballCount <= 0)
            {
                EndBattleWith(other);
                continue;
            }
            float distance = GetRadius() + other.GetRadius() + 5.5f;
            if ((transform.position - other.transform.position).sqrMagnitude > distance * distance)
                EndBattleWith(other);
        }

        // Supports changing the toggle or limit during Play Mode.
        while (engagedAtoms.Count > CombatLimit)
            EndBattleWith(engagedAtoms[engagedAtoms.Count - 1]);

        if (engagedAtoms.Count >= CombatLimit) return;
        for (int i = 0; i < AllAtoms.Count; i++)
        {
            Atom other = AllAtoms[i];
            if (other == null || other == this || other.faction == faction ||
                !other.isActiveAndEnabled || other.ballCount <= 0 ||
                other.engagedAtoms.Count >= other.CombatLimit || IsEngagedWith(other)) continue;

            float distance = GetRadius() + other.GetRadius() + 1.5f;
            if ((transform.position - other.transform.position).sqrMagnitude <= distance * distance)
            {
                StartBattle(other);
                if (engagedAtoms.Count >= CombatLimit) break;
            }
        }
    }

    void StartBattle(Atom enemy)
    {
        if (enemy == null || enemy == this || enemy.faction == faction ||
            IsEngagedWith(enemy) || engagedAtoms.Count >= CombatLimit ||
            enemy.engagedAtoms.Count >= enemy.CombatLimit) return;

        bool firstBattle = engagedAtoms.Count == 0;
        bool enemyFirstBattle = enemy.engagedAtoms.Count == 0;
        if (firstBattle) CaptureExplosionData();
        if (enemyFirstBattle) enemy.CaptureExplosionData();
        engagedAtoms.Add(enemy);
        enemy.engagedAtoms.Add(this);
        RefreshOpponent();
        enemy.RefreshOpponent();

        // Joining enemies must not reset attacks already in progress.
        if (firstBattle)
            foreach (Ball ball in balls)
                if (ball != null) ball.BeginCombatImmediately();
        if (enemyFirstBattle)
            foreach (Ball ball in enemy.balls)
                if (ball != null) ball.BeginCombatImmediately();
    }

    void RefreshOpponent()
    {
        // Retain the original public reference for other scripts.
        opponent = engagedAtoms.Count > 0 ? engagedAtoms[0] : null;
    }

    void EndBattleWith(Atom other)
    {
        engagedAtoms.Remove(other);
        RefreshOpponent();
        if (other != null)
        {
            other.engagedAtoms.Remove(this);
            other.RefreshOpponent();
        }
    }

    void EndBattle()
    {
        while (engagedAtoms.Count > 0)
            EndBattleWith(engagedAtoms[engagedAtoms.Count - 1]);
        opponent = null;
    }

    // ------------------------------------------------
    // BALL DEATH
    // ------------------------------------------------

    


    public void OnBallDied(Ball deadBall)
    {
        // Fallback if death occurs outside normal combat.
        if (explosionBallOffsets.Count == 0)
        {
            CaptureExplosionData();
        }

        if (!balls.Remove(deadBall)) return;

        ballCount = balls.Count;

        // Player loses a ball.
        if (faction == Faction.Player)
        {
            CameraShake.Instance?.PlayerBallLost();
        }

        if (label != null)
            label.UpdateLabelText();

        if (electronCloud != null)
            electronCloud.BuildElectrons();

        if (ballCount <= 0)
        {
            EndBattle();
            if (faction == Faction.Player)
            {
                MeltdownController meltdown = GetComponent<MeltdownController>();
                if (meltdown != null && meltdown.isActiveAndEnabled)
                {
                    meltdown.StartCombatDeath(Mathf.Max(ballRadius, radiusBeforeBattle));
                    return;
                }
            }

            // Play explosion using original shape and colors.
            if (VFXManager.Instance != null)
            {
                VFXManager.Instance.PlayAtomExplosion(
                    transform.position,
                    radiusBeforeBattle,
                    explosionBallOffsets,
                    explosionBallColors,
                    faction == Faction.Player
                );
            }

            EndBattle();

            if (faction == Faction.Enemy)
            {
                CameraShake.Instance?.EnemyAtomDeath();
                SoundManager.Instance?.PlayEnemyDestroyed();

                Destroy(gameObject);
            }
            else
            {
                GameManager.Instance?.GameOver();

                enabled = false;

                PlayerAbsorption absorption = GetComponent<PlayerAbsorption>();

                if (absorption != null)
                    absorption.enabled = false;
                    
                CameraShake.Instance?.Shake(0.5f, 0.5f);

                PlayerController pc =
                    GetComponent<PlayerController>();

                if (pc != null)
                    pc.enabled = false;

                if (electronCloud != null)
                    electronCloud.gameObject.SetActive(false);

                if (label != null)
                    label.gameObject.SetActive(false);
            }
        }
    }



    // ------------------------------------------------
    // TIER SELECTION
    // ------------------------------------------------

    UnitTierData GetStartingTier()
    {
        if (!randomizeStartingTiers ||
            possibleTiers == null ||
            possibleTiers.Length == 0)
        {
            return defaultTier;
        }

        float totalWeight = 0f;

        for (int i = 0; i < possibleTiers.Length; i++)
        {
            if (possibleTiers[i] == null)
                continue;

            float weight = tierWeights != null &&
                           i < tierWeights.Length
                ? Mathf.Max(0f, tierWeights[i])
                : 1f;

            totalWeight += weight;
        }

        if (totalWeight <= 0f)
            return defaultTier;

        float roll = Random.Range(0f, totalWeight);

        for (int i = 0; i < possibleTiers.Length; i++)
        {
            UnitTierData tier = possibleTiers[i];

            if (tier == null)
                continue;

            float weight = tierWeights != null &&
                           i < tierWeights.Length
                ? Mathf.Max(0f, tierWeights[i])
                : 1f;

            roll -= weight;

            if (roll < 0f)
                return tier;
        }

        return defaultTier;
    }

    // ------------------------------------------------
    // CREATE BALL
    // ------------------------------------------------

    Ball CreateBall(UnitTierData tier)
    {
        if (ballPrefab == null)
        {
            Debug.LogError("Ball Prefab is missing!");
            return null;
        }

        GameObject newBallObj = Instantiate(
            ballPrefab,
            transform
        );

        newBallObj.transform.localPosition = Vector3.zero;

        Ball ball = newBallObj.GetComponentInChildren<Ball>();

        if (ball == null)
        {
            Debug.LogError(
                "Ball component missing from Ball Prefab!"
            );

            Destroy(newBallObj);
            return null;
        }

        ball.Initialize(
            this,
            tier,
            hpMultiplier,
            damageMultiplier,
            attackSpeedMultiplier,
            ballMaterial
        );

        balls.Add(ball);

        return ball;
    }

    // ------------------------------------------------
    // SPAWNING
    // ------------------------------------------------

    void SpawnBalls()
    {
        // Remove existing ball children.
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Transform child = transform.GetChild(i);

            if (child.GetComponentInChildren<Ball>() != null)
            {
                Destroy(child.gameObject);
            }
        }

        balls.Clear();

        int startingCount = Mathf.Max(0, ballCount);

        for (int i = 0; i < startingCount; i++)
        {
            UnitTierData selectedTier = GetStartingTier();

            CreateBall(selectedTier);
        }

        RebuildNucleus();
    }

    // ------------------------------------------------
    // ADD BALLS
    // ------------------------------------------------

    // Used when absorbing a specific tier.
    public void AddBall(UnitTierData tier, AtomInstability.AbsorptionBudget budget = null)
    {

        if (!isActiveAndEnabled)
    return;
        if (tier == null)
            tier = defaultTier;

        Ball newBall = CreateBall(tier);

        if (newBall == null)
            return;

        RebuildNucleus();

        if (faction == Faction.Player)
        {
            GetComponent<AtomInstability>()?.StabilizeFromAbsorption(tier, budget);
            SoundManager.Instance?.PlayAbsorptionComplete();
        }

        Debug.Log(
            $"Added {tier?.tierName ?? "Default"} ball to {name}"
        );
    }

    // Backwards compatibility with AddBalls(1).
    public void AddBalls(int amount)
    {

        if (!isActiveAndEnabled)
    return;
    
        for (int i = 0; i < amount; i++)
        {
            CreateBall(defaultTier);
        }

        RebuildNucleus();
    }

    void RebuildNucleus()
    {
        ballCount = balls.Count;

        Vector3[] directions = FibonacciSphere(ballCount);

        float nucleusRadius = GetRadius();

        for (int i = 0; i < balls.Count; i++)
        {
            if (balls[i] != null)
            {
                balls[i].targetLocalPosition =
                    directions[i] * nucleusRadius;
            }
        }

        if (label != null)
            label.UpdateLabelText();

        if (electronCloud != null)
            electronCloud.BuildElectrons();
    }

    // ------------------------------------------------
    // LABEL
    // ------------------------------------------------

    void SetupLabel()
    {
        if (labelPrefab == null)
            return;

        GameObject labelObj = Instantiate(
            labelPrefab,
            transform
        );

        float heightOffset = 2f + ballCount * 0.1f;

        labelObj.transform.localPosition =
            new Vector3(0f, heightOffset, 0f);

        label = labelObj.GetComponent<AtomLabel>();

        if (label != null)
            label.Initialize(this);
    }

    // ------------------------------------------------
    // FIBONACCI SPHERE FORMATION
    // ------------------------------------------------

    Vector3[] FibonacciSphere(int count)
    {
        Vector3[] points = new Vector3[count];

        if (count <= 0)
            return points;

        if (count == 1)
        {
            points[0] = Vector3.zero;
            return points;
        }

        float goldenAngle =
            Mathf.PI * (3f - Mathf.Sqrt(5f));

        for (int i = 0; i < count; i++)
        {
            float t = (i + 0.5f) / count;

            float y = 1f - 2f * t;

            float r = Mathf.Sqrt(
                Mathf.Max(0f, 1f - y * y)
            );

            float theta = goldenAngle * i;

            points[i] = new Vector3(
                Mathf.Cos(theta) * r,
                y,
                Mathf.Sin(theta) * r
            );
        }

        return points;
    }


void CaptureExplosionData()
{
    radiusBeforeBattle = GetRadius();

    explosionBallOffsets.Clear();
    explosionBallColors.Clear();

    foreach (Ball ball in balls)
    {
        if (ball == null)
            continue;

        // Store the original nucleus formation position.
        Vector3 offset = transform.TransformVector(
            ball.targetLocalPosition
        );

        explosionBallOffsets.Add(offset);

        Color ballColor = Color.white;

        MeshRenderer mr =
            ball.GetComponentInChildren<MeshRenderer>();

        if (mr != null && mr.sharedMaterial != null)
        {
            Material mat = mr.sharedMaterial;

            if (mat.HasProperty("_BaseColor"))
            {
                ballColor = mat.GetColor("_BaseColor");
            }
            else if (mat.HasProperty("_Color"))
            {
                ballColor = mat.GetColor("_Color");
            }
        }

        ballColor.a = 1f;

        explosionBallColors.Add(ballColor);
    }
}

    public void Disintegrate(Vector3 origin)
    {
        if (faction != Faction.Enemy || !gameObject.activeInHierarchy) return;
        int perBall = Mathf.Clamp(100 / Mathf.Max(1, balls.Count), 1, 6);
        int remaining = 100;
        foreach (Ball ball in balls)
        {
            if (ball == null) continue;
            Color color = Color.white;
            MeshRenderer mr = ball.GetComponentInChildren<MeshRenderer>();
            if (mr != null && mr.sharedMaterial != null)
            {
                Material mat = mr.sharedMaterial;
                if (mat.HasProperty("_BaseColor")) color = mat.GetColor("_BaseColor");
                else if (mat.HasProperty("_Color")) color = mat.GetColor("_Color");
            }
            int count = Mathf.Min(perBall, remaining);
            if (count > 0)
                VFXManager.Instance?.PlayDisintegration(ball.transform.position, origin, color, count, ballRadius);
            remaining -= count;
        }
        gameObject.SetActive(false);
        Destroy(gameObject);
    }
}
