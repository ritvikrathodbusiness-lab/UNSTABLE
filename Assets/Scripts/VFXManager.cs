
using UnityEngine;
using System.Collections.Generic;

public class VFXManager : MonoBehaviour
{
    public static VFXManager Instance { get; private set; }

    [Header("Shared Particle Systems")]
    public ParticleSystem impactSparks;
    public ParticleSystem atomExplosion;
    public ParticleSystem disintegration;
    public int disintegrationBudget = 4000;
    public float minDebrisSize = 0.05f;
    public float maxDebrisSize = 0.15f;
    private int debrisEmitted;

    [Header("Spark Settings")]
    public int sparksPerHit = 5;
    public int maxSparkParticles = 2000;
    public int maxSparkBurstsPerSecond = 150;

    [Header("Spark Appearance")]
    public float minSparkSize = 0.03f;
    public float maxSparkSize = 0.06f;

    public float minSparkLifetime = 0.1f;
    public float maxSparkLifetime = 0.25f;

    public float minSparkSpeed = 5f;
    public float maxSparkSpeed = 10f;

    [Header("Explosion Colors")]
    public Color enemyExplosionColor =
        new Color(1f, 0.45f, 0.1f);

    public Color playerExplosionColor =
        new Color(0.1f, 0.85f, 1f);

    [Header("Explosion Settings")]
    public int minimumExplosionParticles = 25;
    public int explosionParticlesPerBall = 8;
    public int maxExplosionParticles = 250;

    [Header("Explosion Appearance")]
    public float minExplosionSize = 0.4f;
    public float maxExplosionSize = 0.8f;

    public float minExplosionSpeed = 3f;
    public float maxExplosionSpeed = 7f;

    public float minExplosionLifetime = 0.4f;
    public float maxExplosionLifetime = 0.8f;

    [Header("Explosion Flash")]
    public bool enableCentralFlash = true;
    public float flashSizeMultiplier = 1.5f;
    public float flashLifetime = 0.2f;

    [Header("Optimization")]
    public bool skipOffscreenEffects = true;
    public float viewportPadding = 0.2f;

    private Camera mainCamera;

    private float budgetTimer;
    private int sparkBurstsThisSecond;

    // ========================================
    // INITIALIZATION
    // ========================================

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        mainCamera = Camera.main;

        SetupParticleSystem();
        if (disintegration != null)
        {
            disintegration.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = disintegration.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = Mathf.Max(1, disintegrationBudget);
            main.loop = true;
            main.playOnAwake = false;
            var emission = disintegration.emission;
            emission.enabled = false;
        }
    }

    void SetupParticleSystem()
    {
        if (impactSparks == null)
        {
            Debug.LogError("Impact Sparks is not assigned!");
            return;
        }

        impactSparks.Stop(
            true,
            ParticleSystemStopBehavior.StopEmittingAndClear
        );

        var main = impactSparks.main;

        main.maxParticles = maxSparkParticles;
        main.simulationSpace =
            ParticleSystemSimulationSpace.World;

        main.loop = true;
        main.playOnAwake = false;

        var emission = impactSparks.emission;

        emission.enabled = true;
        emission.rateOverTime = 0f;
        emission.rateOverDistance = 0f;

        emission.SetBursts(
            new ParticleSystem.Burst[0]
        );

        impactSparks.Play();
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    void Update()
    {
        budgetTimer += Time.deltaTime;

        if (budgetTimer >= 1f)
        {
            budgetTimer = 0f;
            sparkBurstsThisSecond = 0;
        }
    }

    // ========================================
    // IMPACT SPARKS
    // ========================================

    public void PlayHitSparks(
        Vector3 position,
        Color color)
    {
        if (impactSparks == null)
            return;

        if (sparkBurstsThisSecond >=
            maxSparkBurstsPerSecond)
            return;

        if (!IsVisible(position))
            return;

        int availableParticles =
            maxSparkParticles -
            impactSparks.particleCount;

        int count = Mathf.Min(
            sparksPerHit,
            availableParticles
        );

        if (count <= 0)
            return;

        sparkBurstsThisSecond++;

        if (!impactSparks.isPlaying)
            impactSparks.Play();

        ParticleSystem.EmitParams emitParams =
            new ParticleSystem.EmitParams();

        emitParams.position = position;
        emitParams.startColor = color;

        for (int i = 0; i < count; i++)
        {
            emitParams.startSize = Random.Range(
                minSparkSize,
                maxSparkSize
            );

            emitParams.startLifetime = Random.Range(
                minSparkLifetime,
                maxSparkLifetime
            );

            emitParams.velocity =
                Random.onUnitSphere * Random.Range(
                    minSparkSpeed,
                    maxSparkSpeed
                );

            impactSparks.Emit(emitParams, 1);
        }
    }

    // ========================================
    // ATOM EXPLOSION
    // ========================================

    public void PlayAtomExplosion(
        Vector3 position,
        float atomRadius,
        List<Vector3> ballOffsets,
        List<Color> ballColors,
        bool isPlayer)
    {
        if (atomExplosion == null)
            return;

        if (ballOffsets == null ||
            ballOffsets.Count == 0)
            return;

        // Always show the player's explosion.
        if (!isPlayer && !IsVisible(position))
            return;

        if (!atomExplosion.isPlaying)
            atomExplosion.Play();

        int availableParticles =
            atomExplosion.main.maxParticles -
            atomExplosion.particleCount;

        int particleCount = Mathf.Min(
            Mathf.Clamp(
                ballOffsets.Count *
                explosionParticlesPerBall,
                minimumExplosionParticles,
                maxExplosionParticles
            ),
            availableParticles
        );

        if (particleCount <= 0)
            return;

        // Choose color based on the destroyed atom.
        Color explosionColor = isPlayer
            ? playerExplosionColor
            : enemyExplosionColor;

        ParticleSystem.EmitParams emitParams =
            new ParticleSystem.EmitParams();

        emitParams.startColor = explosionColor;

        for (int i = 0; i < particleCount; i++)
        {
            int index = i % ballOffsets.Count;

            Vector3 offset = ballOffsets[index];

            Vector3 direction = offset.normalized;

            if (direction.sqrMagnitude < 0.01f)
                direction = Random.onUnitSphere;

            direction = (
                direction +
                Random.insideUnitSphere * 0.6f
            ).normalized;

            // Spawn particles throughout the nucleus.
            emitParams.position =
                position +
                offset +
                Random.insideUnitSphere * 0.2f;

            emitParams.velocity =
                direction * Random.Range(
                    minExplosionSpeed,
                    maxExplosionSpeed
                );

            emitParams.startSize = Random.Range(
                minExplosionSize,
                maxExplosionSize
            );

            emitParams.startLifetime = Random.Range(
                minExplosionLifetime,
                maxExplosionLifetime
            );

            atomExplosion.Emit(emitParams, 1);
        }

        // ====================================
        // CENTRAL FLASH
        // ====================================

        if (enableCentralFlash &&
            atomExplosion.particleCount <
            atomExplosion.main.maxParticles)
        {
            emitParams.position = position;
            emitParams.velocity = Vector3.zero;

            emitParams.startSize = Mathf.Max(
                1f,
                atomRadius * flashSizeMultiplier
            );

            emitParams.startLifetime = flashLifetime;
            emitParams.startColor = explosionColor;

            atomExplosion.Emit(emitParams, 1);
        }
    }

    // ========================================
    // VISIBILITY CHECK
    // ========================================

    bool IsVisible(Vector3 position)
    {
        if (!skipOffscreenEffects ||
            mainCamera == null)
            return true;

        Vector3 viewport =
            mainCamera.WorldToViewportPoint(position);

        return viewport.z > 0f &&
               viewport.x >= -viewportPadding &&
               viewport.x <= 1f + viewportPadding &&
               viewport.y >= -viewportPadding &&
               viewport.y <= 1f + viewportPadding;
    }
    public void PlayDisintegration(Vector3 position, Vector3 origin, Color color, int count, float spread)
    {
        if (disintegration == null) return;
        count = Mathf.Min(count, disintegrationBudget - debrisEmitted,
            disintegration.main.maxParticles - disintegration.particleCount);
        if (count <= 0) return;
        if (!disintegration.isPlaying) disintegration.Play();
        Vector3 outward = (position - origin).normalized;
        color.a = 1f;
        ParticleSystem.EmitParams e = new ParticleSystem.EmitParams();
        e.startColor = color;
        for (int i = 0; i < count; i++)
        {
            e.position = position + Random.insideUnitSphere * spread;
            e.velocity = (outward + Random.insideUnitSphere * 0.7f).normalized * Random.Range(8f, 20f);
            e.startSize = Random.Range(minDebrisSize, maxDebrisSize);
            e.startLifetime = Random.Range(1.5f, 3f);
            disintegration.Emit(e, 1);
        }
        debrisEmitted += count;
    }
}
