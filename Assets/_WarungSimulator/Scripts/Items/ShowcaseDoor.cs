
using UnityEngine;
using System.Collections;

[RequireComponent(typeof(BoxCollider))]
public class ShowcaseDoor : MonoBehaviour
{
    [Header("Door Settings")]
    public Transform penutup2;

    [Header("Movement Settings")]
    public float moveDistance = 3.23f;
    public float duration = 0.5f;

    private Vector3 closedPosition;
    private Vector3 openPosition;

    private bool isOpen = false;
    private bool isAnimating = false;

    // The static interaction proxy may only be crossed after opening completes.
    public bool IsOpenForPickup => isOpen && !isAnimating;

    private BoxCollider boxCollider;

    void Awake()
    {
        // Ambil Box Collider
        boxCollider = GetComponent<BoxCollider>();

        Debug.Log("[SHOWCASE] Script berhasil dijalankan!", this);

        if (boxCollider != null)
        {
            Debug.Log("[SHOWCASE] Box Collider ditemukan!", this);
        }

        if (penutup2 == null)
        {
            Debug.LogError(
                "[SHOWCASE] Penutup2 belum di-assign!",
                this
            );
            return;
        }

        // Simpan posisi awal
        closedPosition = penutup2.localPosition;

        // Target geser sumbu Z lokal
        openPosition = closedPosition +
            Vector3.forward * moveDistance;

        Debug.Log(
            "[SHOWCASE] Target berhasil ditemukan: " +
            penutup2.name,
            this
        );
    }

    // Dipanggil oleh MainCameraController
    public void Interact()
    {
        Debug.Log("[SHOWCASE] INTERACT TERPANGGIL!", this);

        if (penutup2 == null)
        {
            Debug.LogError("[SHOWCASE] Penutup2 kosong!", this);
            return;
        }

        if (isAnimating)
        {
            Debug.Log("[SHOWCASE] Animasi masih berlangsung.", this);
            return;
        }

        isOpen = !isOpen;

        Vector3 targetPosition = isOpen
            ? openPosition
            : closedPosition;

        Debug.Log(
            isOpen
            ? "[SHOWCASE] Membuka penutup..."
            : "[SHOWCASE] Menutup penutup...",
            this
        );

        StartCoroutine(MoveDoor(targetPosition));
    }

    IEnumerator MoveDoor(Vector3 targetPosition)
    {
        isAnimating = true;

        Vector3 startPosition = penutup2.localPosition;

        float elapsed = 0f;
        float animDuration = Mathf.Max(0.01f, duration);

        while (elapsed < animDuration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / animDuration);

            // Smooth animation
            t = Mathf.SmoothStep(0f, 1f, t);

            penutup2.localPosition = Vector3.Lerp(
                startPosition,
                targetPosition,
                t
            );

            yield return null;
        }

        // Pastikan posisi akhir tepat
        penutup2.localPosition = targetPosition;

        isAnimating = false;

        Debug.Log(
            isOpen
            ? "[SHOWCASE] Penutup berhasil dibuka!"
            : "[SHOWCASE] Penutup berhasil ditutup!",
            this
        );
    }
}
