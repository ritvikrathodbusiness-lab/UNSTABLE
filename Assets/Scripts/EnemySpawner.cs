
using UnityEngine;

[System.Serializable]
public class EnemyTierSpawnSettings
{
    [Header("Tier")]
    public UnitTierData tier;
    public bool enabled = true;

    [Header("Unlock")]
    public float unlockTime = 0f;

    [Header("Population")]
    public int initialEnemies = 0;
    public int maxAliveEnemies = 5;
    public float spawnInterval = 4f;

    [Header("Enemy Size")]
    public int minBalls = 1;
    public int maxBalls = 4;

    [Header("Late Game Size")]
    public int lateGameMinBalls = 4;
    public int lateGameMaxBalls = 8;
}

public class EnemySpawner : MonoBehaviour
{
    [Header("References")]
    public Atom playerAtom;
    public Atom enemyPrefab;

    [Header("Enemy Groups")]
    public EnemyTierSpawnSettings stable;
    public EnemyTierSpawnSettings excited;
    public EnemyTierSpawnSettings strange;
    public EnemyTierSpawnSettings radioactive;

    [Header("Difficulty Progression")]
    public float easyStartDuration = 60f;
    public float difficultyRampDuration = 240f;

    [Header("Spawn Position")]
    public float spawnMinDistance = 12f;
    public float spawnMaxDistance = 22f;
    public float minimumSpawnSpacing = 5f;

    private EnemyTierSpawnSettings[] groups;
    private float[] nextSpawnTimes;

    private float gameStartTime;

    // ----------------------------------------
    // INITIALIZATION
    // ----------------------------------------

    void Start()
    {
        gameStartTime = Time.time;

        groups = new EnemyTierSpawnSettings[]
        {
            stable,
            excited,
            strange,
            radioactive
        };

        nextSpawnTimes = new float[groups.Length];

        if (playerAtom == null)
            FindPlayer();

        if (playerAtom == null || enemyPrefab == null)
        {
            Debug.LogError("EnemySpawner references missing!");
            enabled = false;
            return;
        }

        for (int i = 0; i < groups.Length; i++)
        {
            EnemyTierSpawnSettings group = groups[i];

            nextSpawnTimes[i] = Time.time +
                Random.Range(0f, Mathf.Max(0.1f, group.spawnInterval));

            if (!group.enabled || group.tier == null)
                continue;

            // Only spawn initial enemies if already unlocked.
            if (group.unlockTime > 0f)
                continue;

            int initialCount = Mathf.Min(
                group.initialEnemies,
                group.maxAliveEnemies
            );

            for (int j = 0; j < initialCount; j++)
            {
                SpawnEnemy(group);
            }
        }
    }

    // ----------------------------------------
    // UPDATE
    // ----------------------------------------

    void Update()
    {
        if (playerAtom == null)
            FindPlayer();

        if (playerAtom == null || !playerAtom.isActiveAndEnabled || playerAtom.ballCount <= 0)
            return;

        for (int i = 0; i < groups.Length; i++)
        {
            EnemyTierSpawnSettings group = groups[i];

            if (!group.enabled || group.tier == null)
                continue;

            // Check unlock time.
            float elapsed = Time.time - gameStartTime;

            if (elapsed < group.unlockTime)
                continue;

            // Check this group's population.
            int aliveCount = CountEnemies(group.tier);

            if (aliveCount >= group.maxAliveEnemies)
                continue;

            // Independent spawn timer for each tier.
            if (Time.time < nextSpawnTimes[i])
                continue;

            SpawnEnemy(group);

            nextSpawnTimes[i] = Time.time +
                Mathf.Max(0.1f, group.spawnInterval);
        }
    }

    // ----------------------------------------
    // DIFFICULTY PROGRESSION
    // ----------------------------------------

    float GetDifficultyProgress()
    {
        float elapsed = Time.time - gameStartTime;

        if (elapsed < easyStartDuration)
            return 0f;

        if (difficultyRampDuration <= 0f)
            return 1f;

        return Mathf.Clamp01(
            (elapsed - easyStartDuration) /
            difficultyRampDuration
        );
    }

    int GetEnemyMinBalls(EnemyTierSpawnSettings group)
    {
        return Mathf.RoundToInt(
            Mathf.Lerp(
                group.minBalls,
                group.lateGameMinBalls,
                GetDifficultyProgress()
            )
        );
    }

    int GetEnemyMaxBalls(EnemyTierSpawnSettings group)
    {
        return Mathf.Max(
            GetEnemyMinBalls(group),
            Mathf.RoundToInt(
                Mathf.Lerp(
                    group.maxBalls,
                    group.lateGameMaxBalls,
                    GetDifficultyProgress()
                )
            )
        );
    }

    // ----------------------------------------
    // COUNT ENEMIES BY TIER
    // ----------------------------------------

    int CountEnemies(UnitTierData tier)
    {
        int count = 0;

        foreach (Atom atom in Atom.AllAtoms)
        {
            if (atom == null ||
                atom.faction != Faction.Enemy ||
                atom.ballCount <= 0 ||
                !atom.gameObject.activeInHierarchy)
                continue;

            if (atom.defaultTier == tier)
                count++;
        }

        return count;
    }

    // ----------------------------------------
    // SPAWN ENEMY
    // ----------------------------------------

    void SpawnEnemy(EnemyTierSpawnSettings group)
    {
        Vector3 position = GetSpawnPosition();

        Atom enemy = Instantiate(
            enemyPrefab,
            position,
            Quaternion.identity
        );

        // Configure before Atom.Start() runs.
        enemy.faction = Faction.Enemy;

        enemy.defaultTier = group.tier;

        // IMPORTANT:
        // Every ball in this atom uses the SAME tier.
        enemy.randomizeStartingTiers = false;

        enemy.possibleTiers = null;
        enemy.tierWeights = null;

        int minBalls = GetEnemyMinBalls(group);
        int maxBalls = GetEnemyMaxBalls(group);

        enemy.ballCount = Random.Range(
            minBalls,
            maxBalls + 1
        );

        enemy.name =
            $"{group.tier.tierName}_Enemy_{enemy.ballCount}";

        Debug.Log(
            $"SPAWNED {enemy.name} | " +
            $"Tier: {group.tier.tierName} | " +
            $"Population: {CountEnemies(group.tier)} / " +
            $"{group.maxAliveEnemies}"
        );
    }

    // ----------------------------------------
    // PLAYER REFERENCE
    // ----------------------------------------

    void FindPlayer()
    {
        foreach (Atom atom in Atom.AllAtoms)
        {
            if (atom != null && atom.faction == Faction.Player)
            {
                playerAtom = atom;
                return;
            }
        }
    }

    // ----------------------------------------
    // SPAWN POSITION
    // ----------------------------------------

    Vector3 GetSpawnPosition()
    {
        Vector3 playerPosition = playerAtom.transform.position;

        for (int attempt = 0; attempt < 25; attempt++)
        {
            Vector2 direction = Random.insideUnitCircle;

            if (direction.sqrMagnitude < 0.001f)
                direction = Vector2.right;

            direction.Normalize();

            float distance = Random.Range(
                spawnMinDistance,
                spawnMaxDistance
            );

            Vector3 position = playerPosition + new Vector3(
                direction.x * distance,
                0f,
                direction.y * distance
            );

            position.y = playerPosition.y;

            if (IsSpawnPositionClear(position))
                return position;
        }

        return playerPosition +
               Vector3.forward * spawnMaxDistance;
    }

    bool IsSpawnPositionClear(Vector3 position)
    {
        foreach (Atom atom in Atom.AllAtoms)
        {
            if (atom == null)
                continue;

            float distance = Vector3.Distance(
                position,
                atom.transform.position
            );

            if (distance < minimumSpawnSpacing)
                return false;
        }

        return true;
    }
}
