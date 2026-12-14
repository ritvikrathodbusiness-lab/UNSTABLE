using UnityEngine;

[RequireComponent(typeof(ParticleSystem))]
public class AtomDisintegrationConfigurator : MonoBehaviour
{
    [Header("Material")]
    public Material particleMaterial;

    [Header("Particle Budget")]
    public int maxParticles = 4000;

    [ContextMenu("Configure Atom Disintegration")]
    public void Configure()
    {
        ParticleSystem ps = GetComponent<ParticleSystem>();

        ps.Stop(
            true,
            ParticleSystemStopBehavior.StopEmittingAndClear
        );

        // MAIN MODULE
        var main = ps.main;

        main.duration = 5f;
        main.loop = true;
        main.playOnAwake = false;

        main.startLifetime = 2f;
        main.startSpeed = 10f;
        main.startSize = 0.1f;
        main.startColor = Color.white;

        main.gravityModifier = 0f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = maxParticles;

        main.cullingMode =
            ParticleSystemCullingMode.AlwaysSimulate;

        main.stopAction = ParticleSystemStopAction.None;

        // EMISSION
        // Particles are emitted manually by VFXManager.
        var emission = ps.emission;

        emission.rateOverTime = 0f;
        emission.rateOverDistance = 0f;
        emission.SetBursts(new ParticleSystem.Burst[0]);
        emission.enabled = false;

        // SHAPE
        var shape = ps.shape;
        shape.enabled = false;

        // COLOR OVER LIFETIME
        var color = ps.colorOverLifetime;
        color.enabled = true;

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
                new GradientAlphaKey(1f, 0.35f),
                new GradientAlphaKey(0f, 1f)
            }
        );

        color.color =
            new ParticleSystem.MinMaxGradient(gradient);

        // SIZE OVER LIFETIME
        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.separateAxes = false;

        size.size = new ParticleSystem.MinMaxCurve(
            1f,
            new AnimationCurve(
                new Keyframe(0f, 1f),
                new Keyframe(0.4f, 0.85f),
                new Keyframe(1f, 0f)
            )
        );

        // DISABLE UNNECESSARY MODULES
        var velocity = ps.velocityOverLifetime;
        velocity.enabled = false;

        var limit = ps.limitVelocityOverLifetime;
        limit.enabled = false;

        var force = ps.forceOverLifetime;
        force.enabled = false;

        var noise = ps.noise;
        noise.enabled = false;

        var collision = ps.collision;
        collision.enabled = false;

        var trails = ps.trails;
        trails.enabled = false;

        var lights = ps.lights;
        lights.enabled = false;

        var rotation = ps.rotationOverLifetime;
        rotation.enabled = false;

        var subEmitters = ps.subEmitters;
        subEmitters.enabled = false;

        var textureSheet = ps.textureSheetAnimation;
        textureSheet.enabled = false;

        // RENDERER
        ParticleSystemRenderer psRenderer =
            GetComponent<ParticleSystemRenderer>();

        psRenderer.renderMode =
            ParticleSystemRenderMode.Billboard;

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

        Debug.Log("ATOM DISINTEGRATION CONFIGURED!");
    }

    [ContextMenu("Test Disintegration")]
    public void TestDisintegration()
    {
        ParticleSystem ps = GetComponent<ParticleSystem>();

        ps.Stop(
            true,
            ParticleSystemStopBehavior.StopEmittingAndClear
        );

        ps.Play();

        ParticleSystem.EmitParams emitParams =
            new ParticleSystem.EmitParams();

        for (int i = 0; i < 300; i++)
        {
            emitParams.position =
                transform.position +
                Random.insideUnitSphere * 1.5f;

            emitParams.velocity =
                Random.onUnitSphere *
                Random.Range(8f, 20f);

            emitParams.startSize =
                Random.Range(0.05f, 0.15f);

            emitParams.startLifetime =
                Random.Range(1.5f, 3f);

            emitParams.startColor = Color.Lerp(
                new Color(0.3f, 0.85f, 1f),
                Color.white,
                Random.Range(0f, 0.5f)
            );

            ps.Emit(emitParams, 1);
        }

        Debug.Log("TEST DISINTEGRATION PLAYED!");
    }
}