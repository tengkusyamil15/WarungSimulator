using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class OrderBubbleUI : MonoBehaviour
{
    [Header("Look")]
    [Tooltip("Opsional: icon timer (sprite).")]
    [SerializeField] private Sprite timerIcon;
    [SerializeField] private float worldScale = 0.0025f;
    [Tooltip("Jarak bubble di atas kepala NPC (meter). Naikkan kalau mau lebih tinggi.")]
    [SerializeField] private float bubbleHeight = 0.6f;
    [SerializeField] private Color bubbleColor = new Color(1f, 0.973f, 0.906f, 1f);
    [SerializeField] private Color borderColor = new Color(0.231f, 0.165f, 0.125f, 1f);
    [SerializeField] private Color textColor = new Color(0.231f, 0.165f, 0.125f, 1f);

    private const float Width = 360f;
    private const float Padding = 16f;
    private const float RowHeight = 56f;
    private const float IconSize = 48f;
    private const float Border = 4f;

    private GameObject root;
    private RectTransform fillRect;
    private Image fillImage;
    private Transform anchor;
    private Camera cam;

    public void Show(Transform followAnchor, IReadOnlyList<ItemData> order)
    {
        Hide();
        if (followAnchor == null || order == null || order.Count == 0) return;
        anchor = followAnchor;

        // Gabungkan barang yang sama: "Mie x2"
        var items = new List<ItemData>();
        var counts = new List<int>();
        foreach (ItemData item in order)
        {
            if (item == null) continue;
            int idx = items.IndexOf(item);
            if (idx < 0) { items.Add(item); counts.Add(1); }
            else counts[idx]++;
        }
        if (items.Count == 0) return;

        int rows = items.Count;
        float height = rows * RowHeight + 64f;

        root = new GameObject("OrderBubble", typeof(RectTransform), typeof(Canvas));
        var rt = (RectTransform)root.transform;
        rt.sizeDelta = new Vector2(Width, height);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.localScale = Vector3.one * worldScale;
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 10;

        // Border -> ekor luar -> panel -> ekor dalam
        AddImage(MakeRect(rt, "Border", 0, 0, Width, height), borderColor);
        MakeDiamond(rt, "TailOuter", 26f, borderColor, height);
        AddImage(MakeRect(rt, "Panel", Border, Border, Width - 2 * Border, height - 2 * Border), bubbleColor);
        MakeDiamond(rt, "TailInner", 18f, bubbleColor, height);

        // Baris barang
        for (int i = 0; i < rows; i++)
        {
            float y = Padding + i * RowHeight;
            ItemData item = items[i];

            if (item.itemIcon != null)
            {
                Image icon = AddImage(MakeRect(rt, "Icon_" + i, Padding, y + 4f, IconSize, IconSize), Color.white, item.itemIcon);
                icon.preserveAspect = true;
            }

            RectTransform textRect = MakeRect(rt, "Text_" + i, 76f, y, Width - 76f - Padding, RowHeight);
            var tmp = textRect.gameObject.AddComponent<TextMeshProUGUI>();
            tmp.text = counts[i] > 1 ? item.itemName + " x" + counts[i] : item.itemName;
            tmp.color = textColor;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.MidlineLeft;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 16f;
            tmp.fontSizeMax = 28f;
            tmp.raycastTarget = false;
        }

        // Timer
        float timerY = Padding + rows * RowHeight + 8f;
        float barX = Padding;
        if (timerIcon != null)
        {
            Image ti = AddImage(MakeRect(rt, "TimerIcon", Padding, timerY, 24f, 24f), textColor, timerIcon);
            ti.preserveAspect = true;
            barX = 48f;
        }
        RectTransform back = MakeRect(rt, "TimerBack", barX, timerY + 5f, Width - barX - Padding, 14f);
        AddImage(back, new Color(0f, 0f, 0f, 0.2f));

        var fillGo = new GameObject("TimerFill", typeof(RectTransform));
        fillRect = (RectTransform)fillGo.transform;
        fillRect.SetParent(back, false);
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;
        fillImage = AddImage(fillRect, Color.green);

        SetTimer(1f);
        UpdateTransform();
    }

    public void SetTimer(float ratio)
    {
        if (fillRect == null) return;
        ratio = Mathf.Clamp01(ratio);
        fillRect.anchorMax = new Vector2(ratio, 1f);
        Color green = new Color(0.35f, 0.8f, 0.3f);
        Color yellow = new Color(0.98f, 0.8f, 0.2f);
        Color red = new Color(0.9f, 0.25f, 0.2f);
        fillImage.color = ratio > 0.5f
            ? Color.Lerp(yellow, green, (ratio - 0.5f) * 2f)
            : Color.Lerp(red, yellow, ratio * 2f);
    }

    public void Hide()
    {
        if (root != null) Destroy(root);
        root = null;
        fillRect = null;
        fillImage = null;
    }

    private void LateUpdate()
    {
        UpdateTransform();
    }

    private void UpdateTransform()
    {
        if (root == null || anchor == null) return;
        if (cam == null) cam = Camera.main;

        root.transform.position = anchor.position + Vector3.up * bubbleHeight;
        if (cam != null)
        {
            Vector3 away = root.transform.position - cam.transform.position;
            if (away.sqrMagnitude > 0.0001f)
                root.transform.rotation = Quaternion.LookRotation(away);
        }
    }

    private void OnDestroy()
    {
        Hide();
    }

    // Helper: anchor kiri-atas, posisi (x, y) dihitung ke bawah.
    private static RectTransform MakeRect(Transform parent, string name, float x, float y, float w, float h)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var r = (RectTransform)go.transform;
        r.SetParent(parent, false);
        r.anchorMin = new Vector2(0f, 1f);
        r.anchorMax = new Vector2(0f, 1f);
        r.pivot = new Vector2(0f, 1f);
        r.anchoredPosition = new Vector2(x, -y);
        r.sizeDelta = new Vector2(w, h);
        return r;
    }

    private static Image AddImage(RectTransform r, Color color, Sprite sprite = null)
    {
        var img = r.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    private static void MakeDiamond(RectTransform parent, string name, float size, Color color, float height)
    {
        RectTransform r = MakeRect(parent, name, 0, 0, size, size);
        r.pivot = new Vector2(0.5f, 0.5f);
        r.anchoredPosition = new Vector2(Width * 0.5f, -(height - Border));
        r.localRotation = Quaternion.Euler(0f, 0f, 45f);
        AddImage(r, color);
    }
}