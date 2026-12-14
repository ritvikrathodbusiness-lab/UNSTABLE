using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(Collider))]
public class MenuButton3D : MonoBehaviour
{
    [Header("References")]
    public Transform visual;
    public Renderer glowRenderer;
    public int glowMaterialIndex;
    public MenuAtom menuAtom;
    public bool exciteAtom;
    [Header("Animation")]
    public float hoverScale = 1.06f;
    public float pressedScale = 0.96f;
    public float animationSpeed = 12f;
    public float hoverEmissionMultiplier = 2f;
    public UnityEvent onClick;
    private Vector3 baseScale;
    private MaterialPropertyBlock block;
    private Color baseEmission;
    private bool hovered, pressed, hasEmission;
    private float glow = 1f;
    void Awake()
    {
        if (!visual) visual = transform;
        baseScale = visual.localScale;
        block = new MaterialPropertyBlock();
        if (glowRenderer)
        {
            var materials = glowRenderer.sharedMaterials;
            if (glowMaterialIndex >= 0 && glowMaterialIndex < materials.Length)
            {
                var mat = materials[glowMaterialIndex];
                hasEmission = mat && mat.HasProperty("_EmissionColor");
                if (hasEmission) baseEmission = mat.GetColor("_EmissionColor");
            }
        }
    }
    void Update()
    {
        float t = 1f - Mathf.Exp(-animationSpeed * Time.unscaledDeltaTime);
        visual.localScale = Vector3.Lerp(visual.localScale, baseScale * (pressed ? pressedScale : hovered ? hoverScale : 1f), t);
        glow = Mathf.Lerp(glow, hovered ? hoverEmissionMultiplier : 1f, t);
        if (hasEmission && glowRenderer)
        {
            glowRenderer.GetPropertyBlock(block, glowMaterialIndex);
            block.SetColor("_EmissionColor", baseEmission * glow);
            glowRenderer.SetPropertyBlock(block, glowMaterialIndex);
        }
    }
    void OnMouseEnter() { hovered = true; SoundManager.Instance?.PlayButtonHover(); if (exciteAtom && menuAtom) menuAtom.SetExcited(true); }
    void OnMouseExit() { hovered = false; pressed = false; if (exciteAtom && menuAtom) menuAtom.SetExcited(false); }
    void OnMouseDown() { pressed = true; }
    void OnMouseUpAsButton() { pressed = false; SoundManager.Instance?.PlayButtonClick(); onClick?.Invoke(); }
    void OnMouseUp() { pressed = false; }
    void OnDisable() { hovered = pressed = false; if (exciteAtom && menuAtom) menuAtom.SetExcited(false); }
}
