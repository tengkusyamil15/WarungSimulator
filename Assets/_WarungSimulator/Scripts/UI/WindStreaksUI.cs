using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Efek animasi hembusan angin sepoi-sepoi bergaya film kartun 2D:
/// setiap hembusan meluncur menyusuri jalur lengkung & pusaran mulus secara progresif
/// (draw-on / draw-off), bukan sekadar garis kaku yang bergeser.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(CanvasRenderer))]
public class WindStreaksUI : MaskableGraphic
{
    [Header("Cartoon Breeze Settings")]
    [SerializeField, Range(2, 10)] private int maxSimultaneousGusts = 4;
    [SerializeField, Range(0, 12)] private int leafCount = 5;
    [SerializeField] private bool moveRightToLeft = true;
    [SerializeField] private Color streakColor = new Color(1f, 0.99f, 0.95f, 0.45f);
    [SerializeField] private Color leafColor = new Color(0.54f, 0.76f, 0.34f, 0.80f);

    private struct Gust
    {
        public Vector2 startPos;
        public float spanX;
        public float arcHeight;
        public float spiralRadius;
        public float thickness;
        public float duration;
        public float visibleRatio;
        public float elapsed;
        public float cooldown;
        public bool hasSpiral;
        public bool spiralUpward;
        public float alphaScale;
    }

    private struct Leaf
    {
        public Vector2 pos;
        public float speedX;
        public float driftY;
        public float size;
        public float angle;
        public float swayAmp;
        public float phase;
    }

    private readonly List<Gust> gusts = new List<Gust>();
    private readonly List<Leaf> leaves = new List<Leaf>();
    private bool initialized;

    protected override void Awake()
    {
        base.Awake();
        raycastTarget = false;
    }

    protected override void Start()
    {
        base.Start();
        InitParticles();
    }

    private void InitParticles()
    {
        if (initialized) return;
        initialized = true;

        Rect rect = GetPixelAdjustedRect();
        float halfW = Mathf.Max(450f, rect.width * 0.5f);
        float halfH = Mathf.Max(250f, rect.height * 0.5f);

        gusts.Clear();
        for (int i = 0; i < maxSimultaneousGusts; i++)
        {
            Gust g = CreateGust(halfW, halfH);
            // Sebar waktu muncul awal agar tidak tampil serentak
            g.cooldown = i * 0.65f;
            g.elapsed = 0f;
            gusts.Add(g);
        }

        leaves.Clear();
        for (int i = 0; i < leafCount; i++)
        {
            Leaf l = CreateLeaf(halfW, halfH);
            l.pos.x = Random.Range(-halfW, halfW);
            leaves.Add(l);
        }
    }

    private Gust CreateGust(float halfW, float halfH)
    {
        float span = Random.Range(420f, 700f);
        float startX = moveRightToLeft
            ? Random.Range(-halfW * 0.1f, halfW * 0.88f)
            : Random.Range(-halfW * 0.88f, halfW * 0.1f);

        return new Gust
        {
            startPos = new Vector2(startX, Random.Range(-halfH * 0.50f, halfH * 0.78f)),
            spanX = span,
            arcHeight = Random.Range(-32f, 38f),
            spiralRadius = Random.Range(24f, 40f),
            thickness = Random.Range(6f, 10f),
            duration = Random.Range(1.45f, 2.25f),
            visibleRatio = Random.Range(0.34f, 0.48f),
            elapsed = 0f,
            cooldown = Random.Range(0.35f, 1.4f),
            hasSpiral = Random.value > 0.25f,
            spiralUpward = Random.value > 0.35f,
            alphaScale = Random.Range(0.75f, 1f)
        };
    }

    private Leaf CreateLeaf(float halfW, float halfH)
    {
        float startX = moveRightToLeft ? halfW + 40f : -halfW - 40f;
        return new Leaf
        {
            pos = new Vector2(startX, Random.Range(-halfH * 0.55f, halfH * 0.80f)),
            speedX = Random.Range(140f, 240f),
            driftY = Random.Range(-22f, -6f),
            size = Random.Range(8f, 13f),
            angle = Random.Range(0f, 360f),
            swayAmp = Random.Range(22f, 40f),
            phase = Random.Range(0f, Mathf.PI * 2f)
        };
    }

    private void Update()
    {
        if (!Application.isPlaying) return;
        if (!initialized) InitParticles();

        Rect rect = GetPixelAdjustedRect();
        float halfW = Mathf.Max(450f, rect.width * 0.5f);
        float halfH = Mathf.Max(250f, rect.height * 0.5f);
        float dt = Time.unscaledDeltaTime;
        float t = Time.unscaledTime;
        float dir = moveRightToLeft ? -1f : 1f;

        for (int i = 0; i < gusts.Count; i++)
        {
            Gust g = gusts[i];
            if (g.cooldown > 0f)
            {
                g.cooldown -= dt;
                gusts[i] = g;
                continue;
            }

            g.elapsed += dt;
            float totalTime = g.duration * (1f + g.visibleRatio);
            if (g.elapsed >= totalTime)
                gusts[i] = CreateGust(halfW, halfH);
            else
                gusts[i] = g;
        }

        for (int i = 0; i < leaves.Count; i++)
        {
            Leaf l = leaves[i];
            l.pos.x += dir * l.speedX * dt;
            l.pos.y += (l.driftY + Mathf.Sin(t * 2.1f + l.phase) * l.swayAmp) * dt;
            l.angle = Mathf.Sin(t * 2.1f + l.phase) * 35f + (moveRightToLeft ? 15f : -15f);

            bool outOfBounds = moveRightToLeft
                ? l.pos.x < -halfW - 60f
                : l.pos.x > halfW + 60f;

            leaves[i] = outOfBounds ? CreateLeaf(halfW, halfH) : l;
        }

        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        if (!Application.isPlaying || gusts.Count == 0)
            return;

        for (int i = 0; i < gusts.Count; i++)
            DrawGust(vh, gusts[i]);

        Rect rect = GetPixelAdjustedRect();
        float halfW = Mathf.Max(450f, rect.width * 0.5f);
        for (int i = 0; i < leaves.Count; i++)
            DrawLeaf(vh, leaves[i], halfW);
    }

    private void DrawGust(VertexHelper vh, Gust g)
    {
        if (g.cooldown > 0f) return;

        float rawProgress = g.elapsed / Mathf.Max(0.1f, g.duration);
        float head = Mathf.Clamp01(rawProgress);
        float tail = Mathf.Clamp01(rawProgress - g.visibleRatio);
        float span = head - tail;
        if (span <= 0.01f) return;

        // Fade in di awal kemunculan, fade out mulus saat berakhir
        float lifeNorm = rawProgress / (1f + g.visibleRatio);
        float lifeFade = Mathf.Sin(Mathf.Clamp01(lifeNorm) * Mathf.PI);
        float baseAlpha = streakColor.a * g.alphaScale * Mathf.Clamp01(lifeFade * 1.4f);
        if (baseAlpha <= 0.01f) return;

        const int segments = 32;
        int startVert = vh.currentVertCount;

        Vector2 prevPoint = EvaluateGustPoint(g, tail);
        for (int i = 0; i <= segments; i++)
        {
            float localU = (float)i / segments;
            float s = Mathf.Lerp(tail, head, localU);
            Vector2 p = EvaluateGustPoint(g, s);
            Vector2 next = i < segments
                ? EvaluateGustPoint(g, Mathf.Lerp(tail, head, (float)(i + 1) / segments))
                : p;

            Vector2 tangent = i < segments ? next - p : p - prevPoint;
            if (tangent.sqrMagnitude < 0.0001f) tangent = Vector2.left;
            tangent.Normalize();
            Vector2 normal = new Vector2(-tangent.y, tangent.x);

            // Ekor runcing halus, kepala sedikit lebih berisi seperti sapuan kuas kartun
            float shape = Mathf.Pow(Mathf.Sin(localU * Mathf.PI), 0.72f);
            float halfThick = g.thickness * 0.5f * shape;
            Color col = new Color(streakColor.r, streakColor.g, streakColor.b, baseAlpha * shape);

            AddVert(vh, p + normal * halfThick, col);
            AddVert(vh, p - normal * halfThick, col);
            prevPoint = p;
        }

        for (int i = 0; i < segments; i++)
        {
            int idx = startVert + i * 2;
            vh.AddTriangle(idx, idx + 2, idx + 3);
            vh.AddTriangle(idx, idx + 3, idx + 1);
        }
    }

    private Vector2 EvaluateGustPoint(Gust g, float s)
    {
        float dir = moveRightToLeft ? -1f : 1f;
        float bodyLimit = g.hasSpiral ? 0.68f : 1f;

        if (s <= bodyLimit)
        {
            float u = s / bodyLimit;
            float x = g.startPos.x + dir * u * g.spanX;
            // Kurva S lembut (turunan = 0 di awal dan akhir) agar menyambung mulus ke spiral
            float ease = 0.5f - 0.5f * Mathf.Cos(u * Mathf.PI);
            float y = g.startPos.y + ease * g.arcHeight;
            return new Vector2(x, y);
        }

        // Titik sambung spiral tepat di ujung kurva tubuh (tangen mendatar searah dir)
        float entryX = g.startPos.x + dir * g.spanX;
        float entryY = g.startPos.y + g.arcHeight;

        float spiralT = (s - bodyLimit) / (1f - bodyLimit);
        float signY = g.spiralUpward ? 1f : -1f;
        float r0 = g.spiralRadius;
        float r = r0 * (1f - spiralT * spiralT * 0.65f);

        float totalSpin = Mathf.PI * 2.15f;
        float theta = spiralT * totalSpin;
        float cx = entryX;
        float cy = entryY + signY * r0;

        float sx = cx + dir * Mathf.Sin(theta) * r;
        float sy = cy - signY * Mathf.Cos(theta) * r;
        return new Vector2(sx, sy);
    }

    private void DrawLeaf(VertexHelper vh, Leaf l, float halfW)
    {
        float edgeFade = Mathf.Clamp01(1f - Mathf.Max(0f, Mathf.Abs(l.pos.x) - halfW * 0.78f) / (halfW * 0.35f));
        float a = leafColor.a * edgeFade;
        if (a <= 0.01f) return;

        Color col = new Color(leafColor.r, leafColor.g, leafColor.b, a);
        float rad = l.angle * Mathf.Deg2Rad;
        Vector2 forward = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * l.size;
        Vector2 right = new Vector2(-forward.y, forward.x) * 0.52f;

        // Bentuk daun melengkung halus (6 segmen oval meruncing)
        int center = vh.currentVertCount;
        AddVert(vh, l.pos, col);
        const int leafPts = 8;
        for (int i = 0; i < leafPts; i++)
        {
            float ang = (float)i / leafPts * Mathf.PI * 2f;
            float cos = Mathf.Cos(ang);
            float sin = Mathf.Sin(ang);
            // Ujung depan-belakang sedikit runcing
            float pinch = 1f - 0.25f * Mathf.Abs(cos);
            Vector2 pt = l.pos + forward * cos + right * (sin * pinch);
            AddVert(vh, pt, col);
        }

        for (int i = 0; i < leafPts; i++)
        {
            int next = (i + 1) % leafPts;
            vh.AddTriangle(center, center + 1 + i, center + 1 + next);
        }
    }

    private static void AddVert(VertexHelper vh, Vector2 pos, Color col)
    {
        UIVertex v = UIVertex.simpleVert;
        v.position = pos;
        v.color = col;
        vh.AddVert(v);
    }
}
