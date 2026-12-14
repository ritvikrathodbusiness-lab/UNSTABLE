using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;

[RequireComponent(typeof(Atom))]
[RequireComponent(typeof(AtomInstability))]
public class MeltdownController : MonoBehaviour
{
      [Header("Meltdown Timing")]
    public float buildupDuration = 3f;
    public float aftermathDuration = 2f;
    public float finalGrowthDelay = 0.5f;
    public float combatDeathBuildupDuration = 0.6f;

    [Header("World Destruction")]
    public float shockwaveDelay = 0.2f;
    public float shockwaveDuration = 1.5f;
    public float explosionZoomMultiplier = 1.25f;
    private readonly List<Atom> cinematicEnemies = new List<Atom>();

    [Header("Nucleus Buildup")]
    public float maxVibrationAmplitude = 0.8f;
    public float vibrationFrequency = 45f;
    public float contractionAmount = 0.45f;
    public float energyCoreSizeMultiplier = 4f;

    [Header("Camera")]
    public CameraController cameraController;
    public float cinematicZoomMultiplier = 1.6f;
    public float explosionShakeIntensity = 1.2f;
    public float explosionShakeDuration = 1.5f;

    [Header("Final VFX")]
    public ParticleSystem finalExplosion;
    public ParticleSystem finalShockwave;
    public Transform energyCore;

    [Header("Explosion Appearance")]
    public int explosionParticleCount = 1500;
    public float minExplosionSpeed = 15f;
    public float maxExplosionSpeed = 40f;
    public float minParticleSize = 0.3f;
    public float maxParticleSize = 1.2f;

    public Color explosionColor =
        new Color(0.3f, 0.85f, 1f);

    [Header("Screen Flash")]
    public Image screenFlash;
    public float flashDuration = 0.7f;

    [Header("Runtime")]
    [SerializeField] private bool meltdownStarted;

  



    private Atom myAtom;
    private AtomInstability instability;
    private PlayerController playerController;
    private PlayerAbsorption playerAbsorption;

    private Vector3[] originalPositions;
    private float nucleusRadius;

    public bool IsMeltingDown => meltdownStarted;

    void Awake()
    {
        myAtom = GetComponent<Atom>();
        instability = GetComponent<AtomInstability>();
        playerController = GetComponent<PlayerController>();
        playerAbsorption = GetComponent<PlayerAbsorption>();

        if (cameraController == null &&
            Camera.main != null)
        {
            cameraController =
                Camera.main.GetComponent<CameraController>();
        }

        if (energyCore != null)
            energyCore.gameObject.SetActive(false);

        SetFlashAlpha(0f);
    }

   void LateUpdate()
{
    if (meltdownStarted)
        return;

    if (myAtom.ballCount <= 0)
        return;

    if (GameManager.Instance != null &&
        GameManager.Instance.IsGameEnded)
        return;

    if (instability.Instability < 1f)
    {
        return;
    }

    // At 100%, containment has failed. Do not delay for absorption.
    StartMeltdown();
}

    public void StartMeltdown()
    {
        if (meltdownStarted ||
            myAtom.ballCount <= 0)
        {
            return;
        }

        meltdownStarted = true;

        StartCoroutine(MeltdownSequence(false, 0f));
    }

    public void StartCombatDeath(float deathRadius)
    {
        if (meltdownStarted) return;
        if (GameManager.Instance != null && GameManager.Instance.IsGameEnded) return;
        meltdownStarted = true;
        StartCoroutine(MeltdownSequence(true, deathRadius));
    }

    IEnumerator MeltdownSequence(bool combatDeath, float deathRadius)
    {
        GameManager.Instance?.StopSurvivalTimer();
        SoundManager.Instance?.PlayMeltdownBuildup();
        // Stop player input.
        if (playerController != null)
            playerController.enabled = false;

        if (playerAbsorption != null)
            playerAbsorption.enabled = false;

        // Remove player from combat.
        myAtom.enabled = false;

        // Freeze combat and spawning before the cinematic.
        cinematicEnemies.Clear();
        foreach (Atom atom in Atom.AllAtoms)
            if (atom != null && atom.faction == Faction.Enemy)
                cinematicEnemies.Add(atom);
        foreach (Atom atom in cinematicEnemies)
            if (atom != null) atom.enabled = false;

        // Preserve the final instability value.
        instability.enabled = false;

        if (HUDManager.Instance != null)
        {
            HUDManager.Instance.SetAbsorptionPrompt(false);
        }

        nucleusRadius = combatDeath
            ? Mathf.Max(0.5f, deathRadius)
            : myAtom.GetRadius();

        if (combatDeath)
        {
            if (myAtom.electronCloud != null)
                myAtom.electronCloud.gameObject.SetActive(false);
            AtomLabel deathLabel = GetComponentInChildren<AtomLabel>();
            if (deathLabel != null) deathLabel.gameObject.SetActive(false);
        }

        CacheNucleusPositions();

        // Zoom out for the cinematic.
        if (cameraController != null &&
            Camera.main != null)
        {
            cameraController.SetCinematicZoom(
                Camera.main.orthographicSize *
                cinematicZoomMultiplier
            );
        }

        if (energyCore != null)
        {
            energyCore.localScale =
                Vector3.one * 0.01f;

            energyCore.gameObject.SetActive(true);
        }

        float elapsed = 0f;

        // Energy buildup.
        float duration = combatDeath ? combatDeathBuildupDuration : buildupDuration;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float progress = Mathf.Clamp01(
                elapsed / Mathf.Max(
                    0.01f, duration
                )
            );

            AnimateNucleus(progress, elapsed);
            AnimateEnergyCore(progress);

            yield return null;
        }

        // Final explosion.
        Explode();
        if (cameraController != null && Camera.main != null)
            cameraController.SetCinematicZoom(Camera.main.orthographicSize * explosionZoomMultiplier);
        Coroutine destruction = StartCoroutine(DestroyWorld());

        // Fade the screen flash.
        elapsed = 0f;

        while (elapsed < flashDuration)
        {
            elapsed += Time.deltaTime;

            float progress = Mathf.Clamp01(
                elapsed / Mathf.Max(
                    0.01f, flashDuration
                )
            );

            SetFlashAlpha(1f - progress);

            yield return null;
        }

        SetFlashAlpha(0f);

        // Allow the explosion to finish.
        yield return new WaitForSeconds(
            Mathf.Max(
                0f,
                Mathf.Max(aftermathDuration, shockwaveDelay + shockwaveDuration + 0.8f) - flashDuration
            )
        );

        yield return destruction;

        GameManager.Instance?.GameOver();
    }

    IEnumerator DestroyWorld()
    {
        Vector3 origin = transform.position;
        yield return new WaitForSeconds(Mathf.Max(0f, shockwaveDelay));
        float radius = 1f;
        foreach (Atom atom in cinematicEnemies)
            if (atom != null)
                radius = Mathf.Max(radius, Vector3.Distance(origin, atom.transform.position));

        float elapsed = 0f;
        float duration = Mathf.Max(0.01f, shockwaveDuration);
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float waveRadius = radius * Mathf.Clamp01(elapsed / duration);
            for (int i = cinematicEnemies.Count - 1; i >= 0; i--)
            {
                Atom atom = cinematicEnemies[i];
                if (atom != null && Vector3.Distance(origin, atom.transform.position) > waveRadius)
                    continue;
                if (atom != null) atom.Disintegrate(origin);
                cinematicEnemies.RemoveAt(i);
            }
            yield return null;
        }
        // Clear any remaining enemies and detached grey husks.
        foreach (Atom atom in cinematicEnemies)
            if (atom != null) atom.Disintegrate(origin);
        cinematicEnemies.Clear();
        Ball[] husks = Ball.AllHusks.ToArray();
        foreach (Ball husk in husks)
            if (husk != null)
            {
                VFXManager.Instance?.PlayDisintegration(husk.transform.position, origin, Color.gray, 4, 0.2f);
                husk.gameObject.SetActive(false);
                Destroy(husk.gameObject);
            }
    }

    void CacheNucleusPositions()
    {
        originalPositions =
            new Vector3[myAtom.balls.Count];

        for (int i = 0;
             i < myAtom.balls.Count;
             i++)
        {
            Ball ball = myAtom.balls[i];

            if (ball == null)
                continue;

            originalPositions[i] =
                ball.transform.localPosition;
        }
    }

    void AnimateNucleus(float progress, float elapsed)
    {
        float amplitude = Mathf.Lerp(
            0.1f,
            maxVibrationAmplitude,
            progress
        );

        float contraction = Mathf.Lerp(
            1f,
            contractionAmount,
            Mathf.Pow(progress, 3f)
        );

        int count = Mathf.Min(
            myAtom.balls.Count,
            originalPositions.Length
        );

        for (int i = 0; i < count; i++)
        {
            Ball ball = myAtom.balls[i];

            if (ball == null)
                continue;

            float phase =
                elapsed * vibrationFrequency +
                i * 2.39f;

            Vector3 vibration = new Vector3(
                Mathf.Sin(phase),
                Mathf.Cos(phase * 1.3f),
                Mathf.Sin(phase * 1.7f)
            ) * amplitude;

            ball.transform.localPosition =
                originalPositions[i] *
                contraction + vibration;
        }
    }

    void AnimateEnergyCore(float progress)
    {
        if (energyCore == null)
            return;

        float pulse =
            1f + Mathf.Sin(Time.time * 25f) * 0.08f;

        float size = Mathf.Lerp(
            0.01f,
            nucleusRadius * energyCoreSizeMultiplier,
            Mathf.Pow(progress, 1.5f)
        );

        energyCore.localScale =
            Vector3.one * size * pulse;
    }

    void Explode()
    {
        Vector3 position = transform.position;

        // Hide nucleus without triggering Ball.Die().
        foreach (Ball ball in myAtom.balls)
        {
            if (ball != null)
                ball.gameObject.SetActive(false);
        }

        if (myAtom.electronCloud != null)
        {
            myAtom.electronCloud
                .gameObject.SetActive(false);
        }

        AtomLabel label =
            GetComponentInChildren<AtomLabel>();

        if (label != null)
            label.gameObject.SetActive(false);

        if (energyCore != null)
            energyCore.gameObject.SetActive(false);

        SoundManager.Instance?.PlayFinalExplosion();
        PlayFinalExplosion(position);

        if (finalShockwave != null)
        {
            finalShockwave.transform.position =
                position;

            finalShockwave.Play();
        }

        CameraShake.Instance?.Shake(
            explosionShakeIntensity,
            explosionShakeDuration
        );

        SetFlashAlpha(1f);
    }

    void PlayFinalExplosion(Vector3 position)
    {
        if (finalExplosion == null)
            return;

        finalExplosion.Play();

        ParticleSystem.EmitParams emitParams =
            new ParticleSystem.EmitParams();

        int count = Mathf.Min(
            explosionParticleCount,
            finalExplosion.main.maxParticles
        );

        for (int i = 0; i < count; i++)
        {
            Vector3 direction =
                Random.onUnitSphere;

            emitParams.position =
                position +
                Random.insideUnitSphere *
                nucleusRadius * 0.5f;

            emitParams.velocity =
                direction * Random.Range(
                    minExplosionSpeed,
                    maxExplosionSpeed
                );

            emitParams.startSize =
                Random.Range(
                    minParticleSize,
                    maxParticleSize
                );

            emitParams.startLifetime =
                Random.Range(0.8f, 2.5f);

            emitParams.startColor = Color.Lerp(
                explosionColor,
                Color.white,
                Random.Range(0f, 0.7f)
            );

            finalExplosion.Emit(emitParams, 1);
        }
    }

    void SetFlashAlpha(float alpha)
    {
        if (screenFlash == null)
            return;

        Color color = screenFlash.color;
        color.a = Mathf.Clamp01(alpha);
        screenFlash.color = color;
    }
}