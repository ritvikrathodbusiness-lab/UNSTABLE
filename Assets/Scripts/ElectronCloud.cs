using System.Collections.Generic;
using UnityEngine;

public class ElectronCloud : MonoBehaviour
{
    public GameObject electronPrefab;
    public Atom atom; 

    private int[] shellCaps = { 2, 8, 8, 8, 18, 18, 32 };
    
    // We keep a list of the Shell objects so we can rotate them
    private List<Transform> shells = new List<Transform>();

    void Start()
    {
        BuildElectrons();
    }

    public void BuildElectrons()
    {
        // Clear old
        foreach (Transform child in transform) Destroy(child.gameObject);
        shells.Clear();

        int remainingElectrons = atom.ballCount;
        float nucleusRadius = 0.5f * 1.25f * Mathf.Pow(atom.ballCount, 1f / 3f);
        float currentRadius = nucleusRadius + 1.5f; 

        for (int shellIndex = 0; shellIndex < shellCaps.Length; shellIndex++)
        {
            if (remainingElectrons <= 0) break;

            int countInThisShell = Mathf.Min(remainingElectrons, shellCaps[shellIndex]);
            remainingElectrons -= countInThisShell;

            // Create the shell pivot
            GameObject shellObj = new GameObject($"Shell_{shellIndex}");
            shellObj.transform.SetParent(transform, false);
            
            // Tilt the shell
            shellObj.transform.localRotation = Quaternion.Euler(
                Random.Range(0f, 180f), 
                Random.Range(0f, 180f), 
                Random.Range(0f, 180f)
            );

            // Place the electrons in a ring
            for (int i = 0; i < countInThisShell; i++)
            {
                GameObject e = Instantiate(electronPrefab, shellObj.transform);
                
                // Calculate angle for this electron
                float angle = (360f / countInThisShell) * i * Mathf.Deg2Rad;
                
                // Position it on the XZ plane at the current radius
                e.transform.localPosition = new Vector3(Mathf.Cos(angle) * currentRadius, 0, Mathf.Sin(angle) * currentRadius);
            }
            
            shells.Add(shellObj.transform);
            currentRadius += 1.2f;
        }
    }

    void Update()
    {
        // Just rotate the parent shells. No trig, no child updates.
        for (int i = 0; i < shells.Count; i++)
        {
            // Alternate rotation direction based on shell index
            float speed = 20f + (i * 5f); 
            float dir = (i % 2 == 0) ? 1f : -1f;
            
            shells[i].Rotate(Vector3.up, speed * dir * Time.deltaTime);
        }
    }
}