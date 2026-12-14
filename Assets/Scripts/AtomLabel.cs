
using UnityEngine;
using TMPro;

public class AtomLabel : MonoBehaviour
{
    public TextMeshProUGUI textMesh;
    public TextMeshPro textMesh3D;

    [Header("Label Scaling")]
    public float referenceBallCount = 2f;
    public float scaleGrowth = 0.7f;
    public float minScaleMultiplier = 0.8f;
    public float maxScaleMultiplier = 5f;
    public float scaleSmoothSpeed = 8f;

    [Header("Label Position")]
    public float baseHeight = 1.5f;
    public float radiusHeightMultiplier = 1.5f;
    public float labelHeightMultiplier = 0.4f;
    public float positionSmoothSpeed = 8f;

    private Atom myAtom;
    private Transform cam;

    private Vector3 originalScale;
    private Vector3 targetScale;

    private float currentHeight;
    private float targetHeight;

    public void Initialize(Atom atom)
    {
        myAtom = atom;

        if (Camera.main != null)
            cam = Camera.main.transform;

        if (textMesh == null)
            textMesh = GetComponent<TextMeshProUGUI>();

        if (textMesh3D == null)
            textMesh3D = GetComponent<TextMeshPro>();

        originalScale = transform.localScale;
        targetScale = originalScale;

        UpdateLabelText();

        // Start at the correct size and height.
        transform.localScale = targetScale;
        currentHeight = targetHeight;

        UpdateLabelPosition();
    }

    void LateUpdate()
    {
        if (myAtom == null)
            return;

        // Smooth label scaling.
        transform.localScale = Vector3.Lerp(
            transform.localScale,
            targetScale,
            1f - Mathf.Exp(
                -scaleSmoothSpeed * Time.deltaTime
            )
        );

        // Smooth label height.
        currentHeight = Mathf.Lerp(
            currentHeight,
            targetHeight,
            1f - Mathf.Exp(
                -positionSmoothSpeed * Time.deltaTime
            )
        );

        UpdateLabelPosition();

        // Always face the camera.
        if (cam != null)
        {
            transform.LookAt(
                transform.position +
                cam.rotation * Vector3.forward,
                cam.rotation * Vector3.up
            );
        }
    }

    public void UpdateLabelText()
    {
        if (myAtom == null)
            return;

        string name = "";

        string symbol = "";

        string fullText =
            $"{myAtom.ballCount}";

        if (textMesh != null)
            textMesh.text = fullText;

        if (textMesh3D != null)
            textMesh3D.text = fullText;

        UpdateLabelScale();
    }

    void UpdateLabelScale()
    {
        float ballCount = Mathf.Max(
            1f,
            myAtom.ballCount
        );

        float sizeRatio = Mathf.Pow(
            ballCount / Mathf.Max(1f, referenceBallCount),
            1f / 3f
        );

        float scaleMultiplier =
            1f + (sizeRatio - 1f) * scaleGrowth;

        scaleMultiplier = Mathf.Clamp(
            scaleMultiplier,
            minScaleMultiplier,
            maxScaleMultiplier
        );

        targetScale = originalScale * scaleMultiplier;

        // Calculate height based on nucleus size
        // and label size.
        targetHeight =
            baseHeight +
            myAtom.GetRadius() * radiusHeightMultiplier +
            scaleMultiplier * labelHeightMultiplier;
    }

    void UpdateLabelPosition()
    {
        Vector3 upDirection = cam != null
            ? cam.up
            : Vector3.up;

        transform.position =
            myAtom.transform.position +
            upDirection * currentHeight;
    }
}
