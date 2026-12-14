using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public class InstabilityScreenEffect : MaskableGraphic
{
    [Header("Player")]
    public AtomInstability atomInstability;

    [Header("Thresholds (0 to 1)")]
    [Range(0f, 0.99f)] public float vignetteStartThreshold = 0.7f;
    [Range(0f, 0.99f)] public float lightningStartThreshold = 0.85f;

    [Header("Red Vignette")]
    public Color vignetteColor = new Color(1f, 0f, 0.03f);
    [Range(0f, 1f)] public float maxVignetteOpacity = 0.5f;
    [Range(0.05f, 0.45f)] public float vignetteDepth = 0.25f;
    [Min(0f)] public float pulseSpeed = 3f;

    [Header("Lightning")]
    public Color lightningColor = new Color(1f, 0.08f, 0.12f);
    [Range(1, 16)] public int maxLightningBolts = 8;
    [Range(1f, 20f)] public float lightningRefreshRate = 12f;
    [Min(0.5f)] public float lightningThickness = 3f;
    [Range(0.03f, 0.3f)] public float lightningReach = 0.15f;
    [Range(0f, 1f)] public float branchChance = 0.65f;
    [Min(0.1f)] public float fadeSpeed = 5f;

    [Header("Preview")]
    public bool previewEffect;
    [Range(0f, 1f)] public float previewInstability = 0.95f;

    private const int Segments = 9;
    private const int MaxBolts = 16;
    private readonly Vector2[,] points = new Vector2[MaxBolts, Segments + 1];
    private readonly Vector2[,] branches = new Vector2[MaxBolts, 4];
    private readonly bool[] hasBranch = new bool[MaxBolts];
    private readonly float[] brightness = new float[MaxBolts];
    private System.Random random = new System.Random();
    private float vignetteIntensity, lightningIntensity, refreshTimer;
    private bool generated;

    protected override void OnEnable()
    {
        base.OnEnable();
        raycastTarget = false;
        generated = false;
        refreshTimer = 0f;
    }

    private void Update()
    {
        float value = previewEffect ? previewInstability :
            (atomInstability != null && atomInstability.isActiveAndEnabled ? atomInstability.Instability : 0f);
        float dt = Time.unscaledDeltaTime;
        float v = Mathf.InverseLerp(vignetteStartThreshold, 1f, value);
        float l = Mathf.InverseLerp(lightningStartThreshold, 1f, value);
        bool wasVisible = vignetteIntensity > 0f || lightningIntensity > 0f;
        vignetteIntensity = Mathf.MoveTowards(vignetteIntensity, v, fadeSpeed * dt);
        lightningIntensity = Mathf.MoveTowards(lightningIntensity, l, fadeSpeed * dt);
        if (lightningIntensity > 0f)
        {
            refreshTimer -= dt;
            if (!generated || refreshTimer <= 0f)
            {
                GenerateBolts();
                refreshTimer = 1f / Mathf.Max(1f, lightningRefreshRate);
                generated = true;
            }
        }
        else generated = false;
        if (wasVisible || vignetteIntensity > 0f || lightningIntensity > 0f)
            SetVerticesDirty();
    }

    private float Rand(float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());

    private void GenerateBolts()
    {
        for (int b = 0; b < MaxBolts; b++)
        {
            int corner = b % 4;
            bool horizontal = random.Next(2) == 0;
            float along = Rand(0.01f, 0.14f);
            float length = Rand(0.16f, 0.34f);
            for (int i = 0; i <= Segments; i++)
            {
                float t = i / (float)Segments;
                float inward = Mathf.Sin(t * Mathf.PI) * lightningReach * Rand(0.35f, 1f);
                if (i == Segments) inward = lightningReach * Rand(0.1f, 0.4f);
                float a = along + length * t + (i == 0 ? 0f : Rand(-0.018f, 0.018f));
                points[b, i] = CornerPoint(corner, horizontal, a, inward);
            }
            hasBranch[b] = Rand(0f, 1f) < branchChance;
            int root = random.Next(2, Segments - 1);
            Vector2 start = points[b, root];
            branches[b, 0] = start;
            Vector2 direction = new Vector2(corner % 2 == 0 ? 1f : -1f, corner < 2 ? 1f : -1f);
            for (int j = 1; j < 4; j++)
            {
                Vector2 p = start + Vector2.Scale(direction, new Vector2(j * Rand(0.008f, 0.025f), j * Rand(0.008f, 0.025f)));
                branches[b, j] = new Vector2(Mathf.Clamp01(p.x), Mathf.Clamp01(p.y));
            }
            brightness[b] = Rand(0.55f, 1f);
        }
    }

    private Vector2 CornerPoint(int corner, bool horizontal, float along, float inward)
    {
        float x = horizontal ? along : inward;
        float y = horizontal ? inward : along;
        if (corner % 2 == 1) x = 1f - x;
        if (corner >= 2) y = 1f - y;
        return new Vector2(Mathf.Clamp01(x), Mathf.Clamp01(y));
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Rect r = rectTransform.rect;
        if (r.width <= 0f || r.height <= 0f) return;
        if (vignetteIntensity > 0f) DrawVignette(vh, r);
        if (!generated || lightningIntensity <= 0f) return;
        int count = Mathf.Clamp(Mathf.CeilToInt(maxLightningBolts * lightningIntensity), 1, MaxBolts);
        for (int b = 0; b < count; b++)
        {
            float alpha = lightningIntensity * brightness[b];
            for (int i = 0; i < Segments; i++)
                DrawLightning(vh, ToLocal(r, points[b, i]), ToLocal(r, points[b, i + 1]), lightningThickness, alpha);
            if (hasBranch[b])
                for (int j = 0; j < 3; j++)
                    DrawLightning(vh, ToLocal(r, branches[b, j]), ToLocal(r, branches[b, j + 1]), lightningThickness * 0.55f, alpha * 0.7f);
        }
    }

    private void DrawVignette(VertexHelper vh, Rect r)
    {
        // Nested rectangular rings with transparent inner edges.
        float pulse = 0.85f + 0.15f * Mathf.Sin(Time.unscaledTime * pulseSpeed);
        float alpha = maxVignetteOpacity * vignetteIntensity * pulse;
        const int rings = 6;
        for (int k = 0; k < rings; k++)
        {
            float t0 = k / (float)rings, t1 = (k + 1) / (float)rings;
            float d0 = t0 * vignetteDepth, d1 = t1 * vignetteDepth;
            Color c0 = WithAlpha(vignetteColor, alpha * (1f - t0) * (1f - t0));
            Color c1 = WithAlpha(vignetteColor, alpha * (1f - t1) * (1f - t1));
            for (int side = 0; side < 4; side++)
            {
                int next = (side + 1) % 4;
                Quad(vh, RingCorner(r, side, d0), RingCorner(r, next, d0), RingCorner(r, next, d1), RingCorner(r, side, d1), c0, c0, c1, c1);
            }
        }
    }

    private Vector2 RingCorner(Rect r, int i, float d)
    {
        return ToLocal(r, new Vector2(i == 0 || i == 3 ? d : 1f - d, i < 2 ? d : 1f - d));
    }

    private Vector2 ToLocal(Rect r, Vector2 p) => new Vector2(r.xMin + p.x * r.width, r.yMin + p.y * r.height);
    private Color WithAlpha(Color c, float a) { c.a = Mathf.Clamp01(a); return c; }

    private void DrawLightning(VertexHelper vh, Vector2 a, Vector2 b, float width, float alpha)
    {
        Line(vh, a, b, width * 4f, WithAlpha(lightningColor, alpha * 0.08f));
        Line(vh, a, b, width * 2f, WithAlpha(lightningColor, alpha * 0.2f));
        Line(vh, a, b, width, WithAlpha(lightningColor, alpha * 0.9f));
        Line(vh, a, b, width * 0.3f, WithAlpha(Color.Lerp(lightningColor, Color.white, 0.65f), alpha));
    }

    private void Line(VertexHelper vh, Vector2 a, Vector2 b, float width, Color c)
    {
        Vector2 d = b - a;
        if (d.sqrMagnitude < 0.0001f) return;
        Vector2 n = new Vector2(-d.y, d.x).normalized * width * 0.5f;
        Quad(vh, a - n, b - n, b + n, a + n, c, c, c, c);
    }

    private void Quad(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color ca, Color cb, Color cc, Color cd)
    {
        int index = vh.currentVertCount;
        vh.AddVert(a, ca, Vector2.zero);
        vh.AddVert(b, cb, Vector2.zero);
        vh.AddVert(c, cc, Vector2.zero);
        vh.AddVert(d, cd, Vector2.zero);
        vh.AddTriangle(index, index + 1, index + 2);
        vh.AddTriangle(index, index + 2, index + 3);
    }
}
