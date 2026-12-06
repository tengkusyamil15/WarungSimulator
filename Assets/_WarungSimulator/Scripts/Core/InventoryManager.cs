using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
public class InventoryManager : MonoBehaviour
{
    public static InventoryManager Instance { get; private set; }

    [Header("Inventory Settings")]
    [SerializeField, Min(1)] private int capacity = 5;
    [SerializeField] private FirstPersonController playerController;

    [Header("Restock")]
    [Tooltip("Barang yang terjual muncul lagi di rak.")]
    [SerializeField] private bool autoRestock = true;
    [Tooltip("Detik sebelum barang muncul lagi. 0 = langsung.")]
    [SerializeField, Min(0f)] private float restockDelay = 8f;

    private readonly List<ItemData> items = new List<ItemData>();
    private readonly List<ShelfInteractable> sources = new List<ShelfInteractable>();

    public int Capacity => capacity;
    public int Count => items.Count;
    public bool IsFull => Count >= Capacity;
    public event Action OnInventoryChanged;
    public event Action<string> OnFeedback;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogError("[INVENTORY] InventoryManager ganda.", this);
            enabled = false;
            return;
        }
        Instance = this;
    }

    private void Update()
    {
        if (playerController == null || !playerController.isActiveAndEnabled ||
            !playerController.CanControl || Cursor.lockState != CursorLockMode.Locked ||
            Time.timeScale == 0f)
            return;

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.rKey.wasPressedThisFrame)
            ClearInventory();
    }

    public bool TryAddItem(ItemData item) => TryAddItem(item, null);

    public bool TryAddItem(ItemData item, ShelfInteractable source)
    {
        if (item == null || !isActiveAndEnabled ||
            (source != null && (!source.CanInteract || source.Item != item)))
            return false;

        if (IsFull)
        {
            Notify("Inventory penuh! Tekan R untuk mengosongkan.");
            return false;
        }

        items.Add(item);
        sources.Add(source);
        if (source != null) source.gameObject.SetActive(false);
        OnInventoryChanged?.Invoke();
        Notify($"{item.itemName} diambil ({Count}/{Capacity})");
        return true;
    }

    public ItemData GetItemAt(int index)
    {
        return index >= 0 && index < Count ? items[index] : null;
    }

    public int CountOf(ItemData item)
    {
        if (item == null) return 0;
        int count = 0;
        foreach (ItemData entry in items)
            if (entry == item) count++;
        return count;
    }

    public void ClearInventory()
    {
        if (Count == 0)
        {
            Notify("Inventory sudah kosong.");
            return;
        }
        foreach (ShelfInteractable source in sources)
            if (source != null) source.gameObject.SetActive(true);
        sources.Clear();
        items.Clear();
        OnInventoryChanged?.Invoke();
        Notify("Barang dikembalikan ke rak.");
    }

    // NPC: barang pesanan dipakai habis, lalu rak di-restock otomatis.
    public bool TryConsumeOrder(IReadOnlyList<ItemData> order)
    {
        if (order == null || order.Count == 0) return false;
        var indices = new List<int>();
        foreach (ItemData wanted in order)
        {
            int found = -1;
            for (int i = 0; i < items.Count; i++)
                if (wanted != null && items[i] == wanted && !indices.Contains(i))
                { found = i; break; }
            if (found < 0) return false;
            indices.Add(found);
        }

        indices.Sort();
        var sold = new List<ShelfInteractable>();
        for (int i = indices.Count - 1; i >= 0; i--)
        {
            ShelfInteractable source = sources[indices[i]];
            if (source != null) sold.Add(source);
            items.RemoveAt(indices[i]);
            sources.RemoveAt(indices[i]);
        }

        OnInventoryChanged?.Invoke();
        Notify("Pesanan diserahkan.");

        if (autoRestock)
            foreach (ShelfInteractable source in sold)
                StartCoroutine(RestockRoutine(source));

        return true;
    }

    private IEnumerator RestockRoutine(ShelfInteractable source)
    {
        if (restockDelay > 0f) yield return new WaitForSeconds(restockDelay);
        if (source == null) yield break;

        ProductUnlockManager unlock = ProductUnlockManager.Instance;
        if (unlock != null && !unlock.IsUnlocked(source.Item)) yield break;

        source.gameObject.SetActive(true);
    }

    private void Notify(string message)
    {
        Debug.Log("[INVENTORY] " + message, this);
        OnFeedback?.Invoke(message);
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}