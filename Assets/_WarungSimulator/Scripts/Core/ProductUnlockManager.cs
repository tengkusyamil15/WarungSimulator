using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
public class ProductUnlockManager : MonoBehaviour
{
    public static ProductUnlockManager Instance { get; private set; }

    [Serializable]
    public class LockedProduct
    {
        [Tooltip("Produk (ItemData) yang dikunci.")]
        public ItemData product;
        [Min(0)] public int unlockPrice = 50000;
    }

    [Header("Produk Terkunci")]
    [SerializeField] private List<LockedProduct> lockedProducts = new List<LockedProduct>();

    [Header("Interaksi")]
    [Tooltip("Kosong = dicari otomatis.")]
    [SerializeField] private FirstPersonController playerController;
    [SerializeField, Min(0.5f)] private float interactDistance = 3f;
    [SerializeField] private Key unlockKey = Key.B;

    [Header("Label 3D")]
    [SerializeField] private float labelSize = 0.36f;
    [SerializeField] private Vector3 labelOffset = Vector3.zero;
    [SerializeField] private float messageDuration = 2f;

    private sealed class State
    {
        public LockedProduct def;
        public readonly List<ShelfInteractable> units = new List<ShelfInteractable>();
        public Bounds bounds;
        public bool unlocked;
        public Transform label;
    }

    private static readonly CultureInfo Indo = new CultureInfo("id-ID");

    private readonly List<State> states = new List<State>();
    private State focused;
    private string overlayText;
    private float overlayUntil;

    public event Action<ItemData> OnProductUnlocked;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogError("[UNLOCK] ProductUnlockManager ganda.", this);
            enabled = false;
            return;
        }
        Instance = this;

        if (playerController == null)
            playerController = FindFirstObjectByType<FirstPersonController>();

        BuildStates();
    }

    private void BuildStates()
    {
        ShelfInteractable[] all = FindObjectsByType<ShelfInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        var seen = new HashSet<ItemData>();

        foreach (LockedProduct def in lockedProducts)
        {
            if (def == null || def.product == null)
            {
                Debug.LogWarning("[UNLOCK] Ada elemen Locked Products yang produknya kosong.", this);
                continue;
            }
            if (!seen.Add(def.product))
            {
                Debug.LogWarning("[UNLOCK] Produk dobel dilewati: " + def.product.itemName, this);
                continue;
            }

            var state = new State { def = def };
            foreach (ShelfInteractable shelf in all)
                if (shelf.Item == def.product) state.units.Add(shelf);

            if (state.units.Count == 0)
            {
                Debug.LogWarning("[UNLOCK] Tidak ada objek rak dengan produk: " + def.product.itemName, this);
                continue;
            }

            // Hitung area SEBELUM disembunyikan.
            state.bounds = CalculateBounds(state.units);
            foreach (ShelfInteractable shelf in state.units)
                shelf.gameObject.SetActive(false);

            CreateLabel(state);
            states.Add(state);
        }
    }

    private static Bounds CalculateBounds(List<ShelfInteractable> units)
    {
        bool has = false;
        var bounds = new Bounds(units[0].transform.position, Vector3.zero);

        foreach (ShelfInteractable unit in units)
        {
            foreach (Renderer r in unit.GetComponentsInChildren<Renderer>(true))
            {
                if (r.bounds.size.sqrMagnitude < 0.000001f) continue;
                if (!has) { bounds = r.bounds; has = true; }
                else bounds.Encapsulate(r.bounds);
            }
            if (!has) bounds.Encapsulate(unit.transform.position);
        }

        // Minimal 30 cm supaya tetap bisa diarahkan.
        Vector3 size = bounds.size;
        size = new Vector3(Mathf.Max(size.x, 0.3f), Mathf.Max(size.y, 0.3f), Mathf.Max(size.z, 0.3f));
        bounds.size = size;
        return bounds;
    }

    private void CreateLabel(State state)
    {
        var go = new GameObject("LockLabel_" + state.def.product.itemName);
        go.transform.SetParent(transform, false);
        go.transform.position = state.bounds.center + labelOffset;

        var tmp = go.AddComponent<TextMeshPro>();
        tmp.rectTransform.sizeDelta = new Vector2(2f, 0.8f);
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.fontSize = labelSize;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = Color.white;
        tmp.outlineWidth = 0.2f;
        tmp.outlineColor = new Color32(0, 0, 0, 255);
        tmp.text = "<color=#FF6B5A>TERKUNCI</color>\n" + state.def.product.itemName + "\n" + Rp(state.def.unlockPrice);

        state.label = go.transform;
    }

    public bool IsUnlocked(ItemData item)
    {
        foreach (State state in states)
            if (state.def.product == item) return state.unlocked;
        return true; // produk yang tidak terdaftar = tidak terkunci
    }

    private void Update()
    {
        focused = null;

        if (playerController == null || !playerController.CanControl ||
            Cursor.lockState != CursorLockMode.Locked || Time.timeScale == 0f)
            return;

        Camera cam = Camera.main;
        if (cam == null) return;

        Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        float best = float.MaxValue;
        foreach (State state in states)
        {
            if (state.unlocked) continue;
            if (state.bounds.IntersectRay(ray, out float distance) && distance <= interactDistance && distance < best)
            {
                best = distance;
                focused = state;
            }
        }

        if (focused == null) return;

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard[unlockKey].wasPressedThisFrame)
            TryUnlock(focused);
    }

    private void TryUnlock(State state)
    {
        MoneyManager money = MoneyManager.Instance;
        if (money == null)
        {
            Debug.LogError("[UNLOCK] MoneyManager belum ada di scene.", this);
            return;
        }

        int price = state.def.unlockPrice;
        if (price > 0 && !money.TrySpend(price))
        {
            ShowMessage("Uang tidak cukup! Butuh " + Rp(price));
            return;
        }

        foreach (ShelfInteractable shelf in state.units)
            if (shelf != null) shelf.gameObject.SetActive(true);

        state.unlocked = true;
        if (state.label != null) Destroy(state.label.gameObject);
        state.label = null;

        ShowMessage(state.def.product.itemName + " berhasil dibuka!");
        OnProductUnlocked?.Invoke(state.def.product);
    }

    private void LateUpdate()
    {
        Camera cam = Camera.main;
        if (cam == null) return;

        foreach (State state in states)
        {
            if (state.unlocked || state.label == null) continue;
            Vector3 away = state.label.position - cam.transform.position;
            if (away.sqrMagnitude > 0.0001f)
                state.label.rotation = Quaternion.LookRotation(away);
        }
    }

    private void ShowMessage(string message)
    {
        Debug.Log("[UNLOCK] " + message, this);
        overlayText = message;
        overlayUntil = Time.unscaledTime + messageDuration;
    }

    private static string Rp(int value)
    {
        return "Rp " + value.ToString("N0", Indo);
    }

    private void OnGUI()
    {
        var style = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontStyle = FontStyle.Bold
        };

        if (focused != null)
        {
            int price = focused.def.unlockPrice;
            bool canAfford = MoneyManager.Instance != null && MoneyManager.Instance.CanAfford(price);
            style.fontSize = 20;
            style.normal.textColor = canAfford ? Color.white : new Color(1f, 0.45f, 0.4f);
            GUI.Label(new Rect(0f, Screen.height * 0.5f + 24f, Screen.width, 40f),
                "[" + unlockKey + "] Buka " + focused.def.product.itemName + " - " + Rp(price) +
                (canAfford ? "" : " (uang belum cukup)"), style);
        }

        if (!string.IsNullOrEmpty(overlayText) && Time.unscaledTime <= overlayUntil)
        {
            style.fontSize = 28;
            style.normal.textColor = Color.white;
            GUI.Label(new Rect(0f, Screen.height * 0.22f, Screen.width, 60f), overlayText, style);
        }
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }
}