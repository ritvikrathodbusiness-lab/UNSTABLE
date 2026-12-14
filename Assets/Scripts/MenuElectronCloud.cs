using System.Collections.Generic;
using UnityEngine;

public class MenuElectronCloud : MonoBehaviour
{
    [Header("References")]
    public GameObject electronPrefab;
    public Material orbitMaterial;

    [Header("Orbit Settings")]
    [Min(1)] public int orbitCount = 3;
    [Min(1)] public int electronsPerOrbit = 1;
    public float orbitRadius = 1.3f;
    public float electronScale = 0.15f;
    public float rotationSpeed = 40f;

    [Header("Orbit Visuals")]
    public bool showOrbitLines = true;
    public float lineWidth = 0.015f;
    public int lineSegments = 64;

    public Color[] orbitColors =
    {
        Color.cyan,
        new Color(0.75f, 0.2f, 1f),
        Color.cyan
    };

    private List<Transform> shells = new List<Transform>();

    void Start()
    {
        BuildElectrons();
    }

    public void BuildElectrons()
    {
        foreach (Transform shell in shells)
        {
            if (shell != null)
                Destroy(shell.gameObject);
        }

        shells.Clear();

        if (electronPrefab == null)
        {
            Debug.LogWarning("Menu electron prefab is missing.");
            return;
        }

        for (int s = 0; s < orbitCount; s++)
        {
            GameObject shell = new GameObject($"Orbit_{s}");
            shell.transform.SetParent(transform, false);

            shell.transform.localRotation = Quaternion.Euler(
                55f,
                s * (180f / orbitCount),
                s * 15f
            );

            Color orbitColor = Color.cyan;

            if (orbitColors != null && orbitColors.Length > 0)
                orbitColor = orbitColors[s % orbitColors.Length];

            if (showOrbitLines && orbitMaterial != null)
                CreateOrbitLine(shell.transform, orbitColor);

            for (int i = 0; i < electronsPerOrbit; i++)
            {
                GameObject electron = Instantiate(
                    electronPrefab,
                    shell.transform
                );

                float angle =
                    (360f / electronsPerOrbit * i + s * 120f)
                    * Mathf.Deg2Rad;

                electron.transform.localPosition = new Vector3(
                    Mathf.Cos(angle) * orbitRadius,
                    0f,
                    Mathf.Sin(angle) * orbitRadius
                );

                electron.transform.localScale =
                    Vector3.one * electronScale;

                foreach (Collider col in
                         electron.GetComponentsInChildren<Collider>())
                {
                    col.enabled = false;
                }
            }

            shells.Add(shell.transform);
        }
    }

    void CreateOrbitLine(Transform parent, Color color)
    {
        GameObject ring = new GameObject("OrbitLine");
        ring.transform.SetParent(parent, false);

        LineRenderer line = ring.AddComponent<LineRenderer>();

        line.useWorldSpace = false;
        line.loop = true;
        line.positionCount = Mathf.Max(8, lineSegments);

        line.startWidth = lineWidth;
        line.endWidth = lineWidth;

        line.sharedMaterial = orbitMaterial;

        line.startColor = color;
        line.endColor = color;

        line.shadowCastingMode =
            UnityEngine.Rendering.ShadowCastingMode.Off;

        line.receiveShadows = false;

        for (int i = 0; i < line.positionCount; i++)
        {
            float angle =
                (float)i / line.positionCount * Mathf.PI * 2f;

            line.SetPosition(i, new Vector3(
                Mathf.Cos(angle) * orbitRadius,
                0f,
                Mathf.Sin(angle) * orbitRadius
            ));
        }
    }

    void Update()
    {
        for (int i = 0; i < shells.Count; i++)
        {
            if (shells[i] == null)
                continue;

            float direction = i % 2 == 0 ? 1f : -1f;
            float speed = rotationSpeed + i * 10f;

            shells[i].Rotate(
                Vector3.up,
                speed * direction * Time.deltaTime,
                Space.Self
            );
        }
    }
}