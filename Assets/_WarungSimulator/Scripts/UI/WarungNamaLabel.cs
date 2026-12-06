using TMPro;
using UnityEngine;

[RequireComponent(typeof(TMP_Text))]
public class WarungNameLabel : MonoBehaviour
{
    private void Start()
    {
        string nama = WarungSaveData.GetWarungName();
        GetComponent<TMP_Text>().text = string.IsNullOrEmpty(nama) ? "Warung" : nama;
    }
}