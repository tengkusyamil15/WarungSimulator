using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class InventoryUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private InventoryManager inventory;
    [SerializeField] private Image[] slotIcons = new Image[5];
    [SerializeField] private TMP_Text feedbackText;

    [Header("Feedback Settings")]
    [SerializeField, Min(0.1f)] private float feedbackDuration = 2f;

    private Coroutine feedbackRoutine;

    private void OnEnable()
    {
        if (inventory != null)
        {
            inventory.OnInventoryChanged += Refresh;
            inventory.OnFeedback += ShowFeedback;
        }
        HideFeedback();
        Refresh();
    }

    private void Start()
    {
        if (inventory == null)
            Debug.LogError("[INVENTORY UI] Inventory belum dihubungkan.", this);
        else if (slotIcons.Length != inventory.Capacity)
            Debug.LogWarning("[INVENTORY UI] Jumlah slot tidak sama dengan kapasitas.", this);

        for (int i = 0; i < slotIcons.Length; i++)
            if (slotIcons[i] == null)
                Debug.LogWarning($"[INVENTORY UI] Element {i} belum dihubungkan.", this);
    }

    public void Refresh()
    {
        for (int i = 0; i < slotIcons.Length; i++)
        {
            Image icon = slotIcons[i];
            if (icon == null) continue;

            ItemData item = inventory != null ? inventory.GetItemAt(i) : null;
            icon.gameObject.SetActive(true);
            icon.sprite = item != null ? item.itemIcon : null;
            icon.enabled = item != null && item.itemIcon != null;
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            icon.color = Color.white;

            if (item != null && item.itemIcon == null)
                Debug.LogWarning($"[INVENTORY UI] Item Icon kosong: {item.itemName}", item);
        }
    }

    private void ShowFeedback(string message)
    {
        if (feedbackText == null) return;
        if (feedbackRoutine != null) StopCoroutine(feedbackRoutine);
        feedbackText.text = message;
        feedbackText.gameObject.SetActive(true);
        feedbackRoutine = StartCoroutine(HideAfterDelay());
    }

    private IEnumerator HideAfterDelay()
    {
        yield return new WaitForSecondsRealtime(feedbackDuration);
        HideFeedback();
        feedbackRoutine = null;
    }

    private void HideFeedback()
    {
        if (feedbackText != null) feedbackText.gameObject.SetActive(false);
    }

    private void OnDisable()
    {
        if (inventory != null)
        {
            inventory.OnInventoryChanged -= Refresh;
            inventory.OnFeedback -= ShowFeedback;
        }
        if (feedbackRoutine != null) StopCoroutine(feedbackRoutine);
        feedbackRoutine = null;
        HideFeedback();
    }
}
