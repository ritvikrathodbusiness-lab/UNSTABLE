using UnityEngine;

[RequireComponent(typeof(ParticleSystem))]
public class MenuParticleConfigurator : MonoBehaviour
{
    [Header("References")]
    public Material particleMaterial;

    [Header("Particle Appearance")]
    [ColorUsage(true, true)]
    public Color cyanColor = new Color(0.1f, 0.8f, 1f, 0.5f);

    [ColorUsage(true, true)]
    public Color purpleColor = new Color(0.7f, 0.2f, 1f, 0.5f);

    public float minSize = 0.015f;
    public float maxSize = 0.05f;

    [Header("Particle Movement")]
    public float minSpeed = 0.05f;
    public float maxSpeed = 0.2f;
    public float noiseStrength = 0.15f;
    public float noiseFrequency = 0.3f;

    [Header("Spawn Settings")]
    public Vector3 spawnArea = new Vector3(20f, 12f, 3f);
    public int maxParticles = 100;
    public float emissionRate = 8f;
    public float minLifetime = 8f;
    public float maxLifetime = 12f;

    [ContextMenu("Configure Background Particles")]
    public void Configure()
    {
        ParticleSystem ps = GetComponent<ParticleSystem>();

        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        // Main
        var main = ps.main;

        main.duration = 10f;
        main.loop = true;
        main.prewarm = true;
        main.playOnAwake = true;

        main.startLifetime = new ParticleSystem.MinMaxCurve(
            minLifetime, maxLifetime
        );

        main.startSpeed = new ParticleSystem.MinMaxCurve(
            minSpeed, maxSpeed
        );

        main.startSize = new ParticleSystem.MinMaxCurve(
            minSize, maxSize
        );

        main.startColor = new ParticleSystem.MinMaxGradient(
            cyanColor, purpleColor
        );

        main.gravityModifier = 0f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = maxParticles;

        // Emission
        var emission = ps.emission;
        emission.enabled = true;
        emission.rateOverTime = emissionRate;
        emission.rateOverDistance = 0f;
        emission.SetBursts(new ParticleSystem.Burst[0]);

        // Shape
        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = spawnArea;

        // Smooth drifting movement
        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = noiseStrength;
        noise.frequency = noiseFrequency;
        noise.scrollSpeed = 0.1f;
        noise.damping = true;
        noise.octaveCount = 1;
        noise.quality = ParticleSystemNoiseQuality.Low;

        // Fade in and out
        var colorOverLifetime = ps.colorOverLifetime;
        colorOverLifetime.enabled = true;

        Gradient gradient = new Gradient();

        gradient.SetKeys(
            new GradientColorKey[]
            {
                new GradientColorKey(Color.white, 0f),
                new GradientColorKey(Color.white, 1f)
            },
            new GradientAlphaKey[]
            {
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(1f, 0.2f),
                new GradientAlphaKey(0.7f, 0.7f),
                new GradientAlphaKey(0f, 1f)
            }
        );

        colorOverLifetime.color = 
            new ParticleSystem.MinMaxGradient(gradient);

        // Subtle size animation
        var sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        sizeOverLifetime.separateAxes = false;

        AnimationCurve sizeCurve = new AnimationCurve(
            new Keyframe(0f, 0.3f),
            new Keyframe(0.2f, 1f),
            new Keyframe(0.7f, 0.8f),
            new Keyframe(1f, 0f)
        );

        sizeOverLifetime.size =
            new ParticleSystem.MinMaxCurve(1f, sizeCurve);

        // Disable unnecessary modules
        var collision = ps.collision;
        collision.enabled = false;

        var trails = ps.trails;
        trails.enabled = false;

        var lights = ps.lights;
        lights.enabled = false;

        var velocity = ps.velocityOverLifetime;
        velocity.enabled = false;

        var force = ps.forceOverLifetime;
        force.enabled = false;

        var rotation = ps.rotationOverLifetime;
        rotation.enabled = false;

        var subEmitters = ps.subEmitters;
        subEmitters.enabled = false;

        // Renderer
        ParticleSystemRenderer psRenderer =
            GetComponent<ParticleSystemRenderer>();

        psRenderer.renderMode = ParticleSystemRenderMode.Billboard;

        psRenderer.shadowCastingMode =
            UnityEngine.Rendering.ShadowCastingMode.Off;

        psRenderer.receiveShadows = false;

        if (particleMaterial != null)
            psRenderer.sharedMaterial = particleMaterial;

#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(ps);
        UnityEditor.EditorUtility.SetDirty(psRenderer);

        if (!Application.isPlaying)
        {
            UnityEditor.SceneManagement.EditorSceneManager
                .MarkSceneDirty(gameObject.scene);
        }
#endif

        ps.Play();

        Debug.Log("Menu background particles configured!");
    }

    [ContextMenu("Preview Particles")]
    public void Preview()
    {
        ParticleSystem ps = GetComponent<ParticleSystem>();

        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ps.Simulate(10f, true, true);
        ps.Play();
    }
}