
using UnityEngine;

[CreateAssetMenu(
    fileName = "NewItem",
    menuName = "Warung Simulator/Item Data")]
public class ItemData : ScriptableObject
{
    [Header("Item Information")]
    public string itemID;
    public string itemName;

    [TextArea(2, 4)]
    public string description;

    [Header("Item Visual")]
    public Sprite itemIcon;

    [Header("Economy")]
    [Min(0)]
    public int price = 3000;

    [Header("Availability")]
    public bool unlockedByDefault = true;
}
