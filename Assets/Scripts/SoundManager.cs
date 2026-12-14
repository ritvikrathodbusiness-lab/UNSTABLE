using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

public class SoundManager : MonoBehaviour
{
    public static SoundManager Instance { get; private set; }

    [Header("Music")]
    public AudioClip menuMusic;
    public AudioClip gameplayMusic;
    public int menuSceneIndex = 0;
    [Range(0f, 1f)] public float musicVolume = 0.4f;
    [Range(0f, 1f)] public float sfxVolume = 0.8f;

    [Header("UI")]
    public AudioClip buttonHover;
    public AudioClip buttonClick;

    [Header("Gameplay")]
    public AudioClip[] combatImpacts;
    public AudioClip absorptionActivate;
    public AudioClip absorptionComplete;
    public AudioClip enemyDestroyed;
    public AudioClip criticalWarning;
    public AudioClip meltdownBuildup;
    public AudioClip finalExplosion;
    public AudioClip gameOver;

    [Header("Sound Limits")]
    [Min(1)] public int maxSimultaneousSounds = 12;
    [Min(0f)] public float impactCooldown = 0.08f;
    [Min(0f)] public float absorptionCooldown = 0.12f;
    [Min(0f)] public float enemyDeathCooldown = 0.15f;
    [Min(0f)] public float warningCooldown = 2f;
    
    [Header("Combat Audio")]
    [Range(0f, 1f)] public float impactVolume = 0.35f;
    [Range(0.1f, 3f)] public float minImpactPitch = 1.15f;
    [Range(0.1f, 3f)] public float maxImpactPitch = 1.65f;

    private AudioSource musicSource;
    private AudioSource clickSource;
    private bool cinematicAudio;
    private readonly System.Random audioRandom = new System.Random();
    private AudioSource buildupSource;
    private readonly List<AudioSource> voices = new List<AudioSource>();
    private readonly Dictionary<AudioClip, float> lastPlayed = new Dictionary<AudioClip, float>();
    private float nextImpact, nextAbsorption, nextEnemyDeath, nextWarning;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        musicSource = CreateSource("Music", true);
        clickSource = CreateSource("UI Click", false);
        buildupSource = CreateSource("Meltdown Buildup", false);
        for (int i = 0; i < Mathf.Max(1, maxSimultaneousSounds); i++)
            voices.Add(CreateSource("SFX Voice " + i, false));
        SceneManager.sceneLoaded += OnSceneLoaded;
        UpdateVolumes();
        SelectMusic(SceneManager.GetActiveScene());
    }

    AudioSource CreateSource(string sourceName, bool loop)
    {
        GameObject child = new GameObject(sourceName);
        child.transform.SetParent(transform, false);
        AudioSource source = child.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = loop;
        source.spatialBlend = 0f;
        return source;
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        StopAllSFX();
        cinematicAudio = false;
        lastPlayed.Clear();
        nextImpact = nextAbsorption = nextEnemyDeath = nextWarning = 0f;
        SelectMusic(scene);
    }

    void SelectMusic(Scene scene)
    {
        PlayMusic(scene.buildIndex == menuSceneIndex ? menuMusic : gameplayMusic);
    }

    public void PlayMusic(AudioClip clip)
    {
        if (musicSource.clip == clip && musicSource.isPlaying) return;
        musicSource.Stop();
        musicSource.clip = clip;
        if (clip != null) musicSource.Play();
    }

    public void SetMusicVolume(float value)
    {
        musicVolume = Mathf.Clamp01(value);
        UpdateVolumes();
    }

    public void SetSFXVolume(float value)
    {
        sfxVolume = Mathf.Clamp01(value);
        UpdateVolumes();
    }

    void UpdateVolumes()
    {
        if (musicSource != null) musicSource.volume = musicVolume;
        if (buildupSource != null) buildupSource.volume = sfxVolume;
        if (clickSource != null) clickSource.volume = sfxVolume;
        foreach (AudioSource voice in voices) voice.volume = sfxVolume;
    }

    public void PlaySFX(
    AudioClip clip,
    float cooldown = 0f,
    float pitchVariation = 0f,
    bool important = false,
    float volumeMultiplier = 1f,
    float basePitch = 1f)
    {
        if (clip == null) return;
        float now = Time.unscaledTime;
        if (cooldown > 0f && lastPlayed.TryGetValue(clip, out float last) && now - last < cooldown) return;
        AudioSource selected = null;
        foreach (AudioSource voice in voices)
        {
            if (!voice.isPlaying) { selected = voice; break; }
        }
        if (selected == null)
        {
            if (!important) return;
            foreach (AudioSource voice in voices)
            {
                if (voice.priority > 64) { selected = voice; break; }
            }
            if (selected == null) return;
        }
        selected.Stop();
        selected.priority = important ? 64 : 128;
        selected.clip = clip;
        selected.volume = sfxVolume * volumeMultiplier;
        selected.pitch = Mathf.Clamp(
            basePitch + ((float)audioRandom.NextDouble() * 2f - 1f)
            * pitchVariation, 0.1f, 3f
        );
        selected.Play();
        lastPlayed[clip] = now;
    }

    public void PlayButtonHover() => PlaySFX(buttonHover, 0.08f, 0.05f);
    public void PlayButtonClick()
    {
        if (buttonClick == null || clickSource == null) return;
        clickSource.Stop();
        clickSource.clip = buttonClick;
        clickSource.Play();
    }

    public void PlayCombatImpact()
    {
        if (cinematicAudio ||
            Time.unscaledTime < nextImpact ||
            combatImpacts == null ||
            combatImpacts.Length == 0)
            return;

        nextImpact = Time.unscaledTime + impactCooldown;

        float pitch = Mathf.Lerp(
            minImpactPitch,
            maxImpactPitch,
            (float)audioRandom.NextDouble()
        );

        PlaySFX(
            combatImpacts[audioRandom.Next(combatImpacts.Length)],
            0f,
            0f,
            false,
            impactVolume,
            pitch
        );
    }

    public void PlayAbsorptionActivate()
    {
        if (!cinematicAudio) PlaySFX(absorptionActivate, 0.1f, 0.05f);
    }
    public void PlayAbsorptionComplete()
    {
        if (cinematicAudio || Time.unscaledTime < nextAbsorption) return;
        nextAbsorption = Time.unscaledTime + absorptionCooldown;
        PlaySFX(absorptionComplete, 0f, 0.12f);
    }

    public void PlayEnemyDestroyed()
    {
        if (cinematicAudio || Time.unscaledTime < nextEnemyDeath) return;
        nextEnemyDeath = Time.unscaledTime + enemyDeathCooldown;
        PlaySFX(enemyDestroyed, 0f, 0.1f);
    }

    public void PlayCriticalWarning()
    {
        if (cinematicAudio || Time.unscaledTime < nextWarning) return;
        nextWarning = Time.unscaledTime + warningCooldown;
        PlaySFX(criticalWarning, 0f, 0f, true);
    }

    public void PlayMeltdownBuildup()
    {
        cinematicAudio = true;
        StopAllSFX();
        musicSource.Stop();
        buildupSource.clip = meltdownBuildup;
        if (meltdownBuildup != null) buildupSource.Play();
    }

    public void PlayFinalExplosion()
    {
        cinematicAudio = true;
        StopAllSFX();
        PlaySFX(finalExplosion, 0f, 0f, true);
    }

    public void PlayGameOver() => PlaySFX(gameOver, 0f, 0f, true);

    public void StopAllSFX()
    {
        if (buildupSource != null) buildupSource.Stop();
        foreach (AudioSource voice in voices) voice.Stop();
    }

    void OnDestroy()
    {
        if (Instance != this) return;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        Instance = null;
    }
}
