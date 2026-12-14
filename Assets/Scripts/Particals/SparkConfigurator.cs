
using UnityEngine;

public class SparkConfigurator : MonoBehaviour
{
    public Material sparkMaterial;

    [ContextMenu("Configure Neon Sparks")]
    public void ConfigureSparks()
    {
        ParticleSystem ps = GetComponent<ParticleSystem>();

        if (ps == null)
        {
            Debug.LogError("No Particle System found!");
            return;
        }

#if UNITY_EDITOR
        UnityEditor.Undo.RecordObject(ps, "Configure Sparks");
        UnityEditor.Undo.RecordObject(
            ps.GetComponent<ParticleSystemRenderer>(),
            "Configure Spark Renderer");
#endif

        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        // MAIN
        var main = ps.main;

        main.duration = 1f;
        main.loop = true;
        main.playOnAwake = false;

        main.startLifetime =
            new ParticleSystem.MinMaxCurve(0.25f, 0.5f);

        main.startSpeed =
            new ParticleSystem.MinMaxCurve(5f, 10f);

        main.startSize =
            new ParticleSystem.MinMaxCurve(0.3f, 0.6f);

        main.startColor = Color.white;
        main.gravityModifier = 0f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 2000;

        // EMISSION
        var emission = ps.emission;
        emission.enabled = true;
        emission.rateOverTime = 0f;
        emission.rateOverDistance = 0f;
        emission.SetBursts(new ParticleSystem.Burst[0]);

        // SHAPE
        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.1f;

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
                new GradientAlphaKey(1f, 0.3f),
                new GradientAlphaKey(0f, 1f)
            }
        );

        color.color = new ParticleSystem.MinMaxGradient(gradient);

        // SIZE OVER LIFETIME
        var size = ps.sizeOverLifetime;
        size.enabled = true;

        AnimationCurve sizeCurve = new AnimationCurve(
            new Keyframe(0f, 1f),
            new Keyframe(0.4f, 0.8f),
            new Keyframe(1f, 0f)
        );

        size.size = new ParticleSystem.MinMaxCurve(1f, sizeCurve);

        // DISABLE EXPENSIVE MODULES
        var collision = ps.collision;
        collision.enabled = false;

        var trails = ps.trails;
        trails.enabled = false;

        var lights = ps.lights;
        lights.enabled = false;

        var noise = ps.noise;
        noise.enabled = false;

        // RENDERER
        var renderer = ps.GetComponent<ParticleSystemRenderer>();

        renderer.renderMode = ParticleSystemRenderMode.Stretch;
        renderer.cameraVelocityScale = 0f;
        renderer.velocityScale = 0.2f;
        renderer.lengthScale = 3f;
        renderer.maxParticleSize = 0.5f;

        renderer.shadowCastingMode =
            UnityEngine.Rendering.ShadowCastingMode.Off;

        renderer.receiveShadows = false;

        if (sparkMaterial != null)
            renderer.sharedMaterial = sparkMaterial;

#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(ps);
        UnityEditor.EditorUtility.SetDirty(renderer);

        UnityEditor.PrefabUtility
            .RecordPrefabInstancePropertyModifications(ps);

        UnityEditor.PrefabUtility
            .RecordPrefabInstancePropertyModifications(renderer);

        UnityEditor.SceneManagement.EditorSceneManager
            .MarkSceneDirty(gameObject.scene);
#endif

        Debug.Log("Neon Sparks configured successfully!");
    }

    [ContextMenu("Preview Sparks")]
    public void PreviewSparks()
    {
        ParticleSystem ps = GetComponent<ParticleSystem>();

        if (ps == null) return;

        ps.Play();
        ps.Emit(30);
    }
}
