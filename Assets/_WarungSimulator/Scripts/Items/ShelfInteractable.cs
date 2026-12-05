
using UnityEngine;

public class ShelfInteractable : MonoBehaviour
{
    [Header("Item Reference")]
    [SerializeField] private ItemData itemData;

    [Header("Interaction Settings")]
    [SerializeField] private bool isAvailable = true;

    public ItemData Item => itemData;

    public bool CanInteract =>
        isAvailable &&
        itemData != null &&
        isActiveAndEnabled;

    public string GetInteractionPrompt()
    {
        if (!CanInteract)
            return string.Empty;

        return "[E] Ambil " + itemData.itemName;
    }

    public void Interact()
    {
        if (!CanInteract)
            return;

        // Pengujian sementara sebelum Inventory System.
        Debug.Log(
            "[INTERACTION] Barang berhasil diambil: "
            + itemData.itemName,
            this
        );
    }

    public void SetAvailable(bool value)
    {
        isAvailable = value;
    }
}
