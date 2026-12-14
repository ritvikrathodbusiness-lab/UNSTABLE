using UnityEngine;

public class MenuTitleHue : MonoBehaviour
{
    [Header("References")]
    public Renderer targetRenderer;
    [Min(0)] public int materialIndex = 0;

    [Header("Hue Animation")]
    [Range(0f, 1f)] public float startingHue = 0.55f;
    [Min(0f)] public float hueSpeed = 0.025f;

    [Range(0f, 1f)] public float saturation = 0.35f;
    [Range(0f, 1f)] public float brightness = 0.9f;

    [Header("Optional Emission")]
    public bool animateEmission = false;
    [Min(0f)] public float emissionIntensity = 0.3f;

    private MaterialPropertyBlock propertyBlock;
    private float hue;

    private static readonly int BaseColorID =
        Shader.PropertyToID("_BaseColor");

    private static readonly int EmissionColorID =
        Shader.PropertyToID("_EmissionColor");

    void Awake()
    {
        if (targetRenderer == null)
            targetRenderer = GetComponentInChildren<Renderer>();

        if (targetRenderer == null ||
            materialIndex >= targetRenderer.sharedMaterials.Length)
        {
            Debug.LogWarning("Menu title renderer or material is missing.");
            enabled = false;
            return;
        }

        propertyBlock = new MaterialPropertyBlock();
        hue = startingHue;
    }

    void Update()
    {
        hue = Mathf.Repeat(
            hue + hueSpeed * Time.unscaledDeltaTime,
            1f
        );

        Color color = Color.HSVToRGB(
            hue,
            saturation,
            brightness
        );

        targetRenderer.GetPropertyBlock(
            propertyBlock,
            materialIndex
        );

        propertyBlock.SetColor(BaseColorID, color);

        if (animateEmission)
        {
            propertyBlock.SetColor(
                EmissionColorID,
                color * emissionIntensity
            );
        }

        targetRenderer.SetPropertyBlock(
            propertyBlock,
            materialIndex
        );
    }
}