
using UnityEngine;

public class CameraShake : MonoBehaviour
{
    public static CameraShake Instance { get; private set; }

    [Header("Player Attack")]
    public float attackIntensity = 0.04f;
    public float attackDuration = 0.08f;
    public float attackCooldown = 0.15f;

    [Header("Player Ball Lost")]
    public float ballLostIntensity = 0.12f;
    public float ballLostDuration = 0.15f;

    [Header("Enemy Atom Death")]
    public float enemyDeathIntensity = 0.25f;
    public float enemyDeathDuration = 0.25f;

    [Header("Zoom Compensation")]
    public bool compensateForZoom = true;
    public float referenceOrthographicSize = 8f;

    private float shakeTimer;
    private float shakeDuration;
    private float shakeIntensity;

    private float lastAttackShake = -100f;

    private Camera cam;

    void Awake()
    {
        Instance = this;
        cam = GetComponent<Camera>();
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public void PlayerAttack()
    {
        if (Time.time - lastAttackShake < attackCooldown)
            return;

        lastAttackShake = Time.time;

        Shake(attackIntensity, attackDuration);
    }

    public void PlayerBallLost()
    {
        Shake(ballLostIntensity, ballLostDuration);
    }

    public void EnemyAtomDeath()
    {
        Shake(enemyDeathIntensity, enemyDeathDuration);
    }

    public void Shake(float intensity, float duration)
    {
        if (intensity <= 0f || duration <= 0f)
            return;

        // Weaker shakes cannot override stronger shakes.
        if (shakeTimer > 0f && intensity < shakeIntensity)
            return;

        shakeIntensity = intensity;
        shakeDuration = duration;
        shakeTimer = duration;
    }

    public Vector3 GetShakeOffset()
    {
        if (shakeTimer <= 0f)
            return Vector3.zero;

        float strength = shakeIntensity *
                         (shakeTimer / shakeDuration);

        if (compensateForZoom && cam != null && cam.orthographic)
        {
            strength *= cam.orthographicSize /
                Mathf.Max(0.01f, referenceOrthographicSize);
        }

        Vector2 offset = Random.insideUnitCircle * strength;

        shakeTimer = Mathf.Max(
            0f,
            shakeTimer - Time.deltaTime
        );

        return transform.right * offset.x +
               transform.up * offset.y;
    }
}
