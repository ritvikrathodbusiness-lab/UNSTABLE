
using UnityEngine;

[RequireComponent(typeof(ParticleSystem))]
public class AtomExplosionConfigurator : MonoBehaviour
{
    [Header("Particle Material")]
    public Material particleMaterial;

    [Header("Configuration")]
    public int maxParticles = 3000;

    [ContextMenu("Configure Atom Explosion")]
    public void Configure()
    {
        ParticleSystem ps = GetComponent<ParticleSystem>();

        ps.Stop(
            true,
            ParticleSystemStopBehavior.StopEmittingAndClear
        );

        // ----------------------------------------
        // MAIN MODULE
        // ----------------------------------------

        var main = ps.main;

        main.duration = 2f;
        main.loop = true;
        main.playOnAwake = false;
        main.prewarm = false;

        main.startLifetime =
            new ParticleSystem.MinMaxCurve(0.5f, 1.2f);

        main.startSpeed =
            new ParticleSystem.MinMaxCurve(8f, 18f);

        main.startSize =
            new ParticleSystem.MinMaxCurve(0.3f, 0.8f);

        main.startColor = Color.white;
        main.startRotation = 0f;
        main.gravityModifier = 0f;

        main.simulationSpace =
            ParticleSystemSimulationSpace.World;

        main.scalingMode =
            ParticleSystemScalingMode.Local;

        main.maxParticles = maxParticles;

        main.cullingMode =
            ParticleSystemCullingMode.AlwaysSimulate;

        // ----------------------------------------
        // EMISSION
        // ----------------------------------------

        var emission = ps.emission;

        emission.enabled = true;
        emission.rateOverTime = 0f;
        emission.rateOverDistance = 0f;

        emission.SetBursts(
            new ParticleSystem.Burst[0]
        );

        // ----------------------------------------
        // SHAPE
        // ----------------------------------------

        var shape = ps.shape;
        shape.enabled = false;

        // ----------------------------------------
        // COLOR OVER LIFETIME
        // ----------------------------------------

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
                new GradientAlphaKey(1f, 0f),
                new GradientAlphaKey(1f, 0.25f),
                new GradientAlphaKey(0f, 1f)
            }
        );

        colorOverLifetime.color =
            new ParticleSystem.MinMaxGradient(gradient);

        // ----------------------------------------
        // SIZE OVER LIFETIME
        // ----------------------------------------

        var sizeOverLifetime = ps.sizeOverLifetime;

        sizeOverLifetime.enabled = true;
        sizeOverLifetime.separateAxes = false;

        AnimationCurve sizeCurve = new AnimationCurve(
            new Keyframe(0f, 1f),
            new Keyframe(0.25f, 0.9f),
            new Keyframe(0.65f, 0.4f),
            new Keyframe(1f, 0f)
        );

        sizeOverLifetime.size =
            new ParticleSystem.MinMaxCurve(1f, sizeCurve);

        // ----------------------------------------
        // DISABLE UNNECESSARY MODULES
        // ----------------------------------------

        var velocity = ps.velocityOverLifetime;
        velocity.enabled = false;

        var limitVelocity = ps.limitVelocityOverLifetime;
        limitVelocity.enabled = false;

        var force = ps.forceOverLifetime;
        force.enabled = false;

        var rotation = ps.rotationOverLifetime;
        rotation.enabled = false;

        var noise = ps.noise;
        noise.enabled = false;

        var collision = ps.collision;
        collision.enabled = false;

        var trigger = ps.trigger;
        trigger.enabled = false;

        var trails = ps.trails;
        trails.enabled = false;

        var lights = ps.lights;
        lights.enabled = false;

        var subEmitters = ps.subEmitters;
        subEmitters.enabled = false;

        var textureSheet = ps.textureSheetAnimation;
        textureSheet.enabled = false;

        // ----------------------------------------
        // RENDERER
        // ----------------------------------------

        ParticleSystemRenderer psRenderer =
            GetComponent<ParticleSystemRenderer>();

        psRenderer.renderMode =
            ParticleSystemRenderMode.Stretch;

        psRenderer.cameraVelocityScale = 0f;
        psRenderer.velocityScale = 0.15f;
        psRenderer.lengthScale = 2f;

        psRenderer.freeformStretching = true;
        psRenderer.rotateWithStretchDirection = true; 
        
        psRenderer.alignment =
            ParticleSystemRenderSpace.View;

        psRenderer.shadowCastingMode =
            UnityEngine.Rendering.ShadowCastingMode.Off;

        psRenderer.receiveShadows = false;

        if (particleMaterial != null)
        {
            psRenderer.sharedMaterial = particleMaterial;
        }

#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(ps);
        UnityEditor.EditorUtility.SetDirty(psRenderer);

        if (!Application.isPlaying)
        {
            UnityEditor.SceneManagement.EditorSceneManager
                .MarkSceneDirty(gameObject.scene);
        }
#endif

        Debug.Log("ATOM EXPLOSION CONFIGURED!", this);
    }

    // ----------------------------------------
    // TEST EXPLOSION
    // ----------------------------------------

    [ContextMenu("Test Explosion")]
    public void TestExplosion()
    {
        if (!Application.isPlaying)
        {
            Debug.LogWarning("Enter Play Mode to test the explosion.");
            return;
        }

        ParticleSystem ps = GetComponent<ParticleSystem>();

        if (!ps.isPlaying)
            ps.Play();

        ParticleSystem.EmitParams emitParams =
            new ParticleSystem.EmitParams();

        emitParams.position = transform.position;

        for (int i = 0; i < 100; i++)
        {
            emitParams.velocity =
                Random.onUnitSphere * Random.Range(8f, 18f);

            emitParams.startSize =
                Random.Range(0.3f, 0.8f);

            emitParams.startLifetime =
                Random.Range(0.5f, 1.2f);

            emitParams.startColor = Color.Lerp(
                new Color(1f, 0.45f, 0.1f),
                Color.white,
                Random.Range(0f, 0.6f)
            );

            ps.Emit(emitParams, 1);
        }

        // Central flash.
        emitParams.velocity = Vector3.zero;
        emitParams.startSize = 4f;
        emitParams.startLifetime = 0.15f;
        emitParams.startColor = Color.white;

        ps.Emit(emitParams, 1);
    }
}
