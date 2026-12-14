using UnityEngine;

public class NucleusScore : MonoBehaviour
{
    public static int HighestBallCount { get; private set; }

    private Atom atom;

    private void Awake()
    {
        atom = GetComponent<Atom>();
        HighestBallCount = atom.ballCount;
    }

    private void Update()
    {
        HighestBallCount = Mathf.Max(
            HighestBallCount,
            atom.ballCount
        );
    }
}