
using UnityEngine;

public class EnemyAtomAI : MonoBehaviour
{
    public float moveSpeed = 3f;
    public float wanderRadius = 10f;

    private Vector3 targetPoint;
    private float timer;

    private Atom atom;

    void Start()
    {
        atom = GetComponent<Atom>();

        PickNewTarget();
    }

    void Update()
    {
        // Stop wandering while fighting.
        if (atom != null && atom.opponent != null)
            return;

        // Move towards target.
        transform.position = Vector3.MoveTowards(
            transform.position,
            targetPoint,
            moveSpeed * Time.deltaTime
        );

        // Pick another destination.
        if (Vector3.Distance(transform.position, targetPoint) < 0.5f)
        {
            timer -= Time.deltaTime;

            if (timer <= 0f)
                PickNewTarget();
        }
    }

    void PickNewTarget()
    {
        Vector2 randomCircle =
            Random.insideUnitCircle * wanderRadius;

        targetPoint = new Vector3(
            transform.position.x + randomCircle.x,
            transform.position.y,
            transform.position.z + randomCircle.y
        );

        timer = Random.Range(1f, 2f);
    }
}
