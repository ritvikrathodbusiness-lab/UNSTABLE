
using UnityEngine;

[RequireComponent(typeof(ParticleSystem))]
public class FinalExplosionConfigurator : MonoBehaviour
{
    public Material particleMaterial;

    [ContextMenu("Configure Final Explosion")]
    public void Configure()
    {
        ParticleSystem ps =
            GetComponent<ParticleSystem>();

        ps.Stop(
            true,
            ParticleSystemStopBehavior
                .StopEmittingAndClear
        );

        var main = ps.main;

        main.duration = 5f;
        main.loop = true;
        main.playOnAwake = false;
        main.startLifetime = 2f;
        main.startSpeed = 25f;
        main.startSize = 0.8f;
        main.startColor = Color.white;

        main.simulationSpace =
            ParticleSystemSimulationSpace.World;

        main.maxParticles = 2000;
        main.gravityModifier = 0f;

        main.cullingMode =
            ParticleSystemCullingMode.AlwaysSimulate;

        var emission = ps.emission;
        emission.enabled = true;
        emission.rateOverTime = 0f;
        emission.rateOverDistance = 0f;

        emission.SetBursts(
            new ParticleSystem.Burst[0]
        );

        var shape = ps.shape;
        shape.enabled = false;

        var color = ps.colorOverLifetime;
        color.enabled = true;

        Gradient gradient = new Gradient();

        gradient.SetKeys(
            new GradientColorKey[]
            {
                new GradientColorKey(
                    Color.white, 0f
                ),
                new GradientColorKey(
                    Color.white, 1f
                )
            },
            new GradientAlphaKey[]
            {
                new GradientAlphaKey(1f, 0f),
                new GradientAlphaKey(1f, 0.2f),
                new GradientAlphaKey(0f, 1f)
            }
        );

        color.color =
            new ParticleSystem.MinMaxGradient(
                gradient
            );

        var size = ps.sizeOverLifetime;
        size.enabled = true;

        size.size =
            new ParticleSystem.MinMaxCurve(
                1f,
                new AnimationCurve(
                    new Keyframe(0f, 1f),
                    new Keyframe(0.3f, 0.8f),
                    new Keyframe(1f, 0f)
                )
            );

        var limit = ps.limitVelocityOverLifetime;
        limit.enabled = true;
        limit.limit = 12f;
        limit.dampen = 0.15f;

        var collision = ps.collision;
        collision.enabled = false;

        var trails = ps.trails;
        trails.enabled = false;

        var lights = ps.lights;
        lights.enabled = false;

        var renderer =
            GetComponent<ParticleSystemRenderer>();

        renderer.renderMode =
            ParticleSystemRenderMode.Stretch;

        renderer.cameraVelocityScale = 0f;
        renderer.velocityScale = 0.15f;
        renderer.lengthScale = 2f;

        renderer.freeformStretching = true;
        renderer.rotateWithStretchDirection = true;

        renderer.shadowCastingMode =
            UnityEngine.Rendering
                .ShadowCastingMode.Off;

        renderer.receiveShadows = false;

        if (particleMaterial != null)
        {
            renderer.sharedMaterial =
                particleMaterial;
        }

#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(ps);

        UnityEditor.EditorUtility.SetDirty(
            renderer
        );

        if (!Application.isPlaying)
        {
            UnityEditor.SceneManagement
                .EditorSceneManager.MarkSceneDirty(
                    gameObject.scene
                );
        }
#endif

        Debug.Log("FINAL EXPLOSION CONFIGURED!");
    }
}
