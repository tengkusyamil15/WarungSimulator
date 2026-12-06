
using UnityEngine;
using System.Collections;

[RequireComponent(typeof(BoxCollider))]
public class KulkasDoor : MonoBehaviour
{
    [Header("Door Settings")]
    public Transform tutupKulkas;

    [Header("Rotation Settings")]
    public float openAngle = 90f;
    public float duration = 0.5f;

    private Quaternion closedRotation;
    private Quaternion openRotation;

    private bool isOpen = false;
    private bool isAnimating = false;

    // Produk hanya bisa diambil setelah pintu terbuka.
    public bool IsOpenForPickup => isOpen && !isAnimating;

    private BoxCollider boxCollider;

    void Awake()
    {
        // Ambil Box Collider
        boxCollider = GetComponent<BoxCollider>();

        Debug.Log("[KULKAS] Script berhasil dijalankan.", this);

        // Periksa Collider
        if (boxCollider == null)
        {
            Debug.LogError("[KULKAS] Box Collider tidak ditemukan!", this);
        }
        else
        {
            Debug.Log("[KULKAS] Box Collider ditemukan.", this);
        }

        // Periksa target pintu
        if (tutupKulkas == null)
        {
            Debug.LogError(
                "[KULKAS] Tutup.Kulkas belum di-assign di Inspector!",
                this
            );
            return;
        }

        // Simpan rotasi awal
        closedRotation = tutupKulkas.localRotation;

        // Tentukan rotasi terbuka
        openRotation = closedRotation *
            Quaternion.Euler(0f, openAngle, 0f);

        Debug.Log(
            "[KULKAS] Target pintu berhasil ditemukan: " +
            tutupKulkas.name,
            this
        );
    }

    public void Interact()
    {
        Debug.Log("[KULKAS] INTERACT TERPANGGIL!", this);

        if (tutupKulkas == null)
        {
            Debug.LogError("[KULKAS] Target pintu kosong!", this);
            return;
        }

        if (isAnimating)
        {
            Debug.Log("[KULKAS] Animasi masih berlangsung.", this);
            return;
        }

       isOpen = !isOpen;

if (AudioManager.Instance != null)
{
    if (isOpen)
    {
        AudioManager.Instance.PlayKulkasOpen();
    }
    else
    {
        AudioManager.Instance.PlayKulkasClose();
    }
}
else
{
    Debug.LogWarning("[KULKAS] AudioManager belum tersedia.");
}

        Quaternion targetRotation = isOpen
            ? openRotation
            : closedRotation;

        Debug.Log(
            isOpen
            ? "[KULKAS] Membuka pintu..."
            : "[KULKAS] Menutup pintu...",
            this
        );

        StartCoroutine(RotateDoor(targetRotation));
    }

    IEnumerator RotateDoor(Quaternion targetRotation)
    {
        isAnimating = true;

        Quaternion startRotation = tutupKulkas.localRotation;

        float elapsed = 0f;
        float animDuration = Mathf.Max(0.01f, duration);

        while (elapsed < animDuration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / animDuration);

            // Smooth animation
            t = Mathf.SmoothStep(0f, 1f, t);

            tutupKulkas.localRotation =
                Quaternion.Slerp(
                    startRotation,
                    targetRotation,
                    t
                );

            yield return null;
        }

        // Pastikan posisi akhir tepat
        tutupKulkas.localRotation = targetRotation;

        isAnimating = false;

        Debug.Log(
            isOpen
            ? "[KULKAS] Pintu berhasil dibuka!"
            : "[KULKAS] Pintu berhasil ditutup!",
            this
        );
    }
}
