using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Memberikan efek kain tertiup angin secara real-time pada komponen UI Graphic (spanduk/bendera)
/// dengan mensubdivisi quad UI dan menggerakkan vertex memakai gelombang sinus lembut.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Graphic))]
public class WindFlutterUI : BaseMeshEffect
{
    public enum PinMode
    {
        BothEndsPinned,
        RightEdgePinned,
        LeftEdgePinned
    }

    [Header("Wind Settings")]
    [SerializeField] private PinMode pinMode = PinMode.BothEndsPinned;
    [SerializeField, Range(0f, 0.25f)] private float edgePinPadding = 0.08f;
    [SerializeField] private float amplitudeY = 6.5f;
    [SerializeField] private float amplitudeX = 2.2f;
    [SerializeField] private float windSpeed = 2.6f;
    [SerializeField] private float waveFrequency = 4.2f;
    [SerializeField] private float phaseOffset = 0f;
    [SerializeField, Range(0f, 0.25f)] private float shadingStrength = 0.08f;

    [Header("Mesh Subdivision")]
    [SerializeField, Range(4, 28)] private int horizontalSegments = 16;
    [SerializeField, Range(2, 10)] private int verticalSegments = 4;

    private readonly List<UIVertex> rawVertices = new List<UIVertex>();
    private readonly List<UIVertex> outputVertices = new List<UIVertex>();
    private readonly List<int> outputIndices = new List<int>();

    public void Configure(
        PinMode mode,
        float phase,
        float ampY = 6.5f,
        float ampX = 2.2f,
        float speed = 2.6f,
        float frequency = 4.2f,
        float pinPadding = 0.08f)
    {
        pinMode = mode;
        phaseOffset = phase;
        amplitudeY = ampY;
        amplitudeX = ampX;
        windSpeed = speed;
        waveFrequency = frequency;
        edgePinPadding = Mathf.Clamp(pinPadding, 0f, 0.25f);
    }

    private void Update()
    {
        if (graphic != null && graphic.IsActive())
            graphic.SetVerticesDirty();
    }

    public override void ModifyMesh(VertexHelper vh)
    {
        if (!IsActive() || vh.currentVertCount == 0)
            return;

        // Quad standar Image (4 vertex, 2 segitiga): subdivisi menjadi grid agar melengkung halus.
        if (vh.currentVertCount == 4)
        {
            rawVertices.Clear();
            vh.GetUIVertexStream(rawVertices);
            if (rawVertices.Count == 6)
            {
                BuildSubdividedQuad(vh);
                return;
            }
        }

        ApplyDeformInPlace(vh);
    }

    private void BuildSubdividedQuad(VertexHelper vh)
    {
        // Pada VertexHelper quad UI standar: 0 = BL, 1 = TL, 2 = TR, 3 = BR
        UIVertex bl = default, tl = default, tr = default, br = default;
        vh.PopulateUIVertex(ref bl, 0);
        vh.PopulateUIVertex(ref tl, 1);
        vh.PopulateUIVertex(ref tr, 2);
        vh.PopulateUIVertex(ref br, 3);

        outputVertices.Clear();
        outputIndices.Clear();

        int cols = Mathf.Max(2, horizontalSegments);
        int rows = Mathf.Max(1, verticalSegments);
        int stride = cols + 1;

        for (int r = 0; r <= rows; r++)
        {
            float v = (float)r / rows;
            for (int c = 0; c <= cols; c++)
            {
                float u = (float)c / cols;
                UIVertex vert = bl;
                Vector3 bottomPos = Vector3.Lerp(bl.position, br.position, u);
                Vector3 topPos = Vector3.Lerp(tl.position, tr.position, u);
                vert.position = Vector3.Lerp(bottomPos, topPos, v);

                Vector2 bottomUv = Vector2.Lerp(bl.uv0, br.uv0, u);
                Vector2 topUv = Vector2.Lerp(tl.uv0, tr.uv0, u);
                vert.uv0 = Vector2.Lerp(bottomUv, topUv, v);

                Color bottomCol = Color.Lerp(bl.color, br.color, u);
                Color topCol = Color.Lerp(tl.color, tr.color, u);
                vert.color = Color.Lerp(bottomCol, topCol, v);

                DeformVertex(ref vert, u, v);
                outputVertices.Add(vert);
            }
        }

        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < cols; c++)
            {
                int i0 = r * stride + c;
                int i1 = i0 + 1;
                int i2 = i0 + stride;
                int i3 = i2 + 1;

                outputIndices.Add(i0);
                outputIndices.Add(i2);
                outputIndices.Add(i3);

                outputIndices.Add(i0);
                outputIndices.Add(i3);
                outputIndices.Add(i1);
            }
        }

        vh.Clear();
        vh.AddUIVertexStream(outputVertices, outputIndices);
    }

    private void ApplyDeformInPlace(VertexHelper vh)
    {
        int count = vh.currentVertCount;
        float minX = float.MaxValue, maxX = float.MinValue;
        float minY = float.MaxValue, maxY = float.MinValue;

        UIVertex vert = default;
        for (int i = 0; i < count; i++)
        {
            vh.PopulateUIVertex(ref vert, i);
            Vector3 p = vert.position;
            if (p.x < minX) minX = p.x;
            if (p.x > maxX) maxX = p.x;
            if (p.y < minY) minY = p.y;
            if (p.y > maxY) maxY = p.y;
        }

        for (int i = 0; i < count; i++)
        {
            vh.PopulateUIVertex(ref vert, i);
            float u = Mathf.InverseLerp(minX, maxX, vert.position.x);
            float v = Mathf.InverseLerp(minY, maxY, vert.position.y);
            DeformVertex(ref vert, u, v);
            vh.SetUIVertex(vert, i);
        }
    }

    private void DeformVertex(ref UIVertex vert, float u, float v)
    {
        float pinWeight = EvaluatePinWeight(u);
        if (pinWeight <= 0.0001f)
            return;

        float t = Application.isPlaying ? Time.unscaledTime : 0f;
        float gust = 0.78f + 0.22f * Mathf.Sin(t * 0.7f + phaseOffset * 0.5f);

        float primary = Mathf.Sin(t * windSpeed + u * waveFrequency + phaseOffset);
        float secondary = Mathf.Sin(t * (windSpeed * 1.67f) + u * (waveFrequency * 1.85f) + v * 2.4f + phaseOffset * 1.3f);
        float combinedWave = (primary * 0.72f + secondary * 0.28f) * gust;

        float offsetY = combinedWave * amplitudeY * pinWeight;
        float offsetX = Mathf.Cos(t * (windSpeed * 0.9f) + u * waveFrequency + phaseOffset) * amplitudeX * pinWeight * gust;

        vert.position += new Vector3(offsetX, offsetY, 0f);

        if (shadingStrength > 0f)
        {
            float shade = 1f + combinedWave * shadingStrength * pinWeight;
            Color c = vert.color;
            c.r = Mathf.Clamp01(c.r * shade);
            c.g = Mathf.Clamp01(c.g * shade);
            c.b = Mathf.Clamp01(c.b * shade);
            vert.color = c;
        }
    }

    private float EvaluatePinWeight(float u)
    {
        switch (pinMode)
        {
            case PinMode.BothEndsPinned:
            {
                float span = Mathf.Max(0.1f, 1f - edgePinPadding * 2f);
                float norm = Mathf.Clamp01((u - edgePinPadding) / span);
                return Mathf.Sin(norm * Mathf.PI);
            }
            case PinMode.RightEdgePinned:
            {
                float span = Mathf.Max(0.1f, 1f - edgePinPadding);
                float norm = Mathf.Clamp01((1f - edgePinPadding - u) / span);
                return Mathf.Pow(norm, 1.15f);
            }
            case PinMode.LeftEdgePinned:
            {
                float span = Mathf.Max(0.1f, 1f - edgePinPadding);
                float norm = Mathf.Clamp01((u - edgePinPadding) / span);
                return Mathf.Pow(norm, 1.15f);
            }
            default:
                return 1f;
        }
    }
}
