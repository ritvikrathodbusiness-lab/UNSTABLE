
using UnityEngine;

[RequireComponent(typeof(Atom))]
public class AtomCombatVFX : MonoBehaviour
{

    [Header("Position")]
    public float heightOffset = -0.5f;

    private Atom atom;
    private bool wasFighting;

    void Awake()
    {
        atom = GetComponent<Atom>();
    }

    void Update()
    {
        bool isFighting =
            atom.opponent != null &&
            atom.ballCount > 0;

        if (!isFighting)
        {
            wasFighting = false;
            return;
        }

        // Emit immediately when combat begins.
        if (!wasFighting)
        {
            wasFighting = true;
            return;
        }
    }

    
}
