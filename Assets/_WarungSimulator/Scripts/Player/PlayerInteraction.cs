
using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
public class PlayerInteraction : MonoBehaviour
{
    [Header("Player References")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private FirstPersonController playerController;

    [Header("Interaction Settings")]
    [SerializeField] private float interactionDistance = 3f;
    [SerializeField] private LayerMask interactionMask = ~0;

    [Header("Pickup Assistance")]
    [SerializeField] private float pickupRadius = 0.04f;
    [SerializeField] private float proxyTolerance = 0.15f;

    [Header("Storage References")]
    [SerializeField] private KulkasDoor kulkas;
    [SerializeField] private ShowcaseDoor showcase;

    [Header("UI References")]
    [SerializeField] private TMP_Text interactionPrompt;
    [Header("Crosshair Settings")]
    [SerializeField] private TMP_Text crosshairText;

    [SerializeField] private Color normalCrosshairColor = Color.white;
    [SerializeField] private Color targetCrosshairColor = Color.green;

    [Header("Debug Settings")]
    [SerializeField] private bool showDebugRay = true;

    private ShelfInteractable currentTarget;
    private KulkasDoor currentKulkas;
    private ShowcaseDoor currentShowcase;
    private Collider blockingCollider;

    private bool wasControlActive;
    private string failureReason;

    private void Start()
    {
        HidePrompt();

        if (playerCamera == null)
            playerCamera = GetComponentInChildren<Camera>();

        if (playerController == null)
            playerController = GetComponent<FirstPersonController>();

        if (kulkas == null)
            kulkas = FindFirstObjectByType<KulkasDoor>();

        if (showcase == null)
            showcase = FindFirstObjectByType<ShowcaseDoor>();

        if (playerCamera == null ||
            playerController == null ||
            interactionPrompt == null)
        {
            Debug.LogError(
                "[INTERACTION] Referensi belum lengkap.", this
            );

            enabled = false;
            return;
        }

        if (playerController.UsesBuiltInInteraction)
        {
            Debug.LogError(
                "[INTERACTION] Nonaktifkan Use Built In Interaction.",
                this
            );

            enabled = false;
        }
    }

    private void LateUpdate()
    {
        if (!playerController.isActiveAndEnabled ||
            !playerController.CanControl ||
            playerController.UsesBuiltInInteraction ||
            Cursor.lockState != CursorLockMode.Locked ||
            Time.timeScale == 0f)
        {
            ClearTarget();
            wasControlActive = false;
            return;
        }

        DetectInteractable();

        if (wasControlActive)
            HandleInteraction();

        wasControlActive = true;
    }

    // =====================================
    // DETECTION
    // =====================================

    private void DetectInteractable()
    {
        currentTarget = null;
        currentKulkas = null;
        currentShowcase = null;
        blockingCollider = null;
        failureReason = "";

        Ray ray = playerCamera.ViewportPointToRay(
            new Vector3(0.5f, 0.5f, 0f)
        );

        int mask = interactionMask.value;

        // ShelfBody tetap diperiksa, tetapi hanya boleh
        // dilewati apabila memang terkait dengan produk.
        int shelfLayer = LayerMask.NameToLayer("ShelfBody");

        if (shelfLayer >= 0)
            mask |= 1 << shelfLayer;

        RaycastHit[] hits = Physics.RaycastAll(
            ray,
            interactionDistance,
            mask,
            QueryTriggerInteraction.Collide
        );

        SortHits(hits);

        DetectDoor(hits);

        currentTarget = ResolveProduct(
            hits,
            out bool sawProduct
        );

        // Bantuan untuk kemasan kecil seperti sachet,
        // minuman botol, dan es krim.
        if (currentTarget == null &&
            !sawProduct &&
            pickupRadius > 0f &&
            CanTryPickupAssistance(hits))
        {
            RaycastHit[] assistedHits = Physics.SphereCastAll(
                ray,
                pickupRadius,
                interactionDistance,
                mask,
                QueryTriggerInteraction.Collide
            );

            SortHits(assistedHits);

            currentTarget = ResolveProduct(
                assistedHits,
                out _
            );
        }

        UpdatePrompt();

        if (showDebugRay)
        {
            bool found =
                currentTarget != null ||
                currentKulkas != null ||
                currentShowcase != null;

            Debug.DrawRay(
                ray.origin,
                ray.direction * interactionDistance,
                found ? Color.green : Color.red
            );
        }
    }

    private void SortHits(RaycastHit[] hits)
    {
        Array.Sort(
            hits,
            (a, b) => a.distance.CompareTo(b.distance)
        );
    }

    // =====================================
    // PRODUCT SELECTION
    // =====================================

    private ShelfInteractable ResolveProduct(
        RaycastHit[] hits,
        out bool sawProduct)
    {
        sawProduct = false;

        for (int i = 0; i < hits.Length; i++)
        {
            Collider productCollider = hits[i].collider;

            if (IsOwnCollider(productCollider))
                continue;

            ShelfInteractable product =
                productCollider.GetComponentInParent<ShelfInteractable>();

            if (product == null || !product.CanInteract)
                continue;

            sawProduct = true;

            string category = GetProductCategory(
                product.transform
            );

            // Periksa semua collider sebelum produk.
            for (int j = 0; j < i; j++)
            {
                Collider obstacle = hits[j].collider;

                if (IsOwnCollider(obstacle))
                    continue;

                if (CanPassCollider(
                    obstacle,
                    product,
                    productCollider,
                    category))
                {
                    continue;
                }

                blockingCollider = obstacle;
                failureReason =
                    "Raycast terhalang oleh: " + obstacle.name;

                return null;
            }

            // Minuman hanya bisa diambil saat kulkas terbuka.
            if (category == "Prefab_Minuman")
            {
                currentKulkas = kulkas;
                currentShowcase = null;

                if (kulkas == null ||
                    !kulkas.isActiveAndEnabled ||
                    kulkas.tutupKulkas == null ||
                    !kulkas.IsOpenForPickup)
                {
                    failureReason =
                        "Buka kulkas terlebih dahulu.";

                    return null;
                }
            }

            // Es krim hanya bisa diambil saat showcase terbuka.
            if (category == "Prefab_EsKrim")
            {
                currentShowcase = showcase;
                currentKulkas = null;

                if (showcase == null ||
                    !showcase.isActiveAndEnabled ||
                    showcase.penutup2 == null ||
                    !showcase.IsOpenForPickup)
                {
                    failureReason =
                        "Buka showcase terlebih dahulu.";

                    return null;
                }
            }

            blockingCollider = null;
            failureReason = "";

            return product;
        }

        return null;
    }

    // =====================================
    // COLLIDER FILTER
    // =====================================

    private bool CanPassCollider(
        Collider obstacle,
        ShelfInteractable product,
        Collider productCollider,
        string category)
    {
        if (obstacle == null)
            return true;

        // Collider milik produk yang sama.
        ShelfInteractable owner =
            obstacle.GetComponentInParent<ShelfInteractable>();

        if (owner == product)
            return true;

        // Jangan mengambil produk menembus produk lain.
        if (owner != null && owner.CanInteract)
            return false;

        // Proxy kulkas hanya dilewati untuk produk kulkas
        // ketika pintunya benar-benar sudah terbuka.
        KulkasDoor fridge =
            obstacle.GetComponentInParent<KulkasDoor>();

        if (fridge != null)
        {
            bool sameDoor =
                kulkas != null &&
                kulkas.tutupKulkas != null &&
                fridge.tutupKulkas == kulkas.tutupKulkas;

            return category == "Prefab_Minuman" &&
                sameDoor &&
                kulkas.IsOpenForPickup;
        }

        ShowcaseDoor freezer =
            obstacle.GetComponentInParent<ShowcaseDoor>();

        if (freezer != null)
        {
            return category == "Prefab_EsKrim" &&
                   freezer == showcase &&
                   freezer.IsOpenForPickup;
        }

        // Trigger lain tidak menjadi penghalang fisik.
        if (obstacle.isTrigger)
            return true;

        // Collider parent kelompok produk,
        // termasuk parent galon dan gas.
        if (obstacle is BoxCollider &&
            IsProductGroupCollider(obstacle, product))
        {
            return true;
        }

        // ColliderObject (2), (3), (4), (5), dst.
        // Tidak perlu mengatur berdasarkan nomor lagi.
        if (IsRackProxy(obstacle))
        {
            Vector3 center = productCollider.bounds.center;

            Vector3 closest = obstacle.ClosestPoint(center);

            float distance = Vector3.Distance(
                closest,
                center
            );

            // Lewati hanya jika produk berada di dalam
            // atau sangat dekat dengan collider kelompok rak.
            if (distance <= proxyTolerance)
                return true;
        }

        // Dinding, lantai, serta collider lain tetap solid.
        return false;
    }

    private bool IsRackProxy(Collider col)
    {
        if (!(col is BoxCollider))
            return false;

        Transform parent = col.transform.parent;

        if (parent == null ||
            parent.name != "Environment_Colliders")
        {
            return false;
        }

        return col.name.StartsWith("ColliderObject (") ||
               col.name.StartsWith("ColliderRak");
    }

    private bool IsProductGroupCollider(
        Collider col,
        ShelfInteractable product)
    {
        Transform node = product.transform.parent;

        while (node != null)
        {
            if (node.name == "Environment_3D")
                break;

            if (node == col.transform &&
                !string.IsNullOrEmpty(
                    GetProductCategory(node)))
            {
                return true;
            }

            node = node.parent;
        }

        return false;
    }

    private string GetProductCategory(Transform target)
    {
        Transform node = target;

        while (node != null && node.parent != null)
        {
            if (node.parent.name == "Environment_3D" &&
                node.name.StartsWith("Prefab_"))
            {
                return node.name;
            }

            node = node.parent;
        }

        return "";
    }

    private bool IsOwnCollider(Collider col)
    {
        return col == null ||
               col.transform.IsChildOf(transform);
    }

    // =====================================
    // DOOR DETECTION
    // =====================================

    private void DetectDoor(RaycastHit[] hits)
    {
        foreach (RaycastHit hit in hits)
        {
            Collider col = hit.collider;

            if (IsOwnCollider(col))
                continue;

            KulkasDoor fridge =
                col.GetComponentInParent<KulkasDoor>();

            if (fridge != null)
            {
                if (kulkas != null &&
                    kulkas.tutupKulkas != null &&
                    fridge.tutupKulkas == kulkas.tutupKulkas)
                {
                    currentKulkas = kulkas;
                }
                else
                {
                    currentKulkas = fridge;
                }

                return;
            }

            ShowcaseDoor freezer =
                col.GetComponentInParent<ShowcaseDoor>();

            if (freezer != null)
            {
                currentShowcase = freezer;
                return;
            }

            if (col.isTrigger)
                continue;

            blockingCollider = col;
            return;
        }
    }

    private bool CanTryPickupAssistance(RaycastHit[] hits)
    {
        foreach (RaycastHit hit in hits)
        {
            Collider col = hit.collider;

            if (IsOwnCollider(col))
                continue;

            if (col.GetComponentInParent<KulkasDoor>() != null ||
                col.GetComponentInParent<ShowcaseDoor>() != null)
            {
                return true;
            }

            if (col.isTrigger)
                continue;

            return IsRackProxy(col) ||
                   !string.IsNullOrEmpty(
                       GetProductCategory(col.transform)
                   );
        }

        return true;
    }

    // =====================================
    // INPUT
    // =====================================

    private void HandleInteraction()
    {
        Keyboard keyboard = Keyboard.current;
        Mouse mouse = Mouse.current;

        if (keyboard != null &&
            keyboard.eKey.wasPressedThisFrame)
        {
            if (currentTarget != null &&
                currentTarget.CanInteract)
            {
                currentTarget.Interact();
            }
            else if (!string.IsNullOrEmpty(failureReason))
            {
                Debug.Log(
                    "[INTERACTION] " + failureReason,
                    blockingCollider != null
                        ? (UnityEngine.Object)blockingCollider
                        : this
                );
            }
            else if (currentKulkas != null ||
                     currentShowcase != null)
            {
                Debug.Log(
                    "[INTERACTION] Bidik trigger produk di dalam penyimpanan.",
                    this
                );
            }
            else if (blockingCollider != null)
            {
                Debug.Log(
                    "[INTERACTION] Raycast terhalang oleh: " +
                    blockingCollider.name,
                    blockingCollider
                );
            }
            else
            {
                Debug.Log(
                    "[INTERACTION] Tidak ada produk dalam jangkauan.",
                    this
                );
            }
        }

        if (mouse != null &&
            mouse.leftButton.wasPressedThisFrame)
        {
            if (currentKulkas != null)
                currentKulkas.Interact();
            else if (currentShowcase != null)
                currentShowcase.Interact();
        }
    }

    // =====================================
    // UI
    // =====================================

    private void UpdatePrompt()
    {
        if (crosshairText != null)
        {
            crosshairText.color =
                currentTarget != null && currentTarget.CanInteract
                ? targetCrosshairColor
                : normalCrosshairColor;
        }

        if (currentTarget != null)
        {
            string message =
                currentTarget.GetInteractionPrompt();

            if (currentKulkas != null ||
                currentShowcase != null)
            {
                message += " | [Klik Kiri] Tutup";
            }

            ShowPrompt(message);
            return;
        }

        if (currentKulkas != null)
        {
            ShowPrompt(
                currentKulkas.IsOpenForPickup
                    ? "[Klik Kiri] Tutup Kulkas"
                    : "[Klik Kiri] Buka Kulkas"
            );

            return;
        }

        if (currentShowcase != null)
        {
            ShowPrompt(
                currentShowcase.IsOpenForPickup
                    ? "[Klik Kiri] Tutup Showcase"
                    : "[Klik Kiri] Buka Showcase"
            );

            return;
        }

        HidePrompt();
    }

    private void ShowPrompt(string message)
    {
        if (interactionPrompt == null)
            return;

        interactionPrompt.text = message;
        interactionPrompt.gameObject.SetActive(true);
    }

    private void HidePrompt()
    {
        if (interactionPrompt != null)
        {
            interactionPrompt.gameObject.SetActive(false);
        }

        if (crosshairText != null)
        {
            crosshairText.color = normalCrosshairColor;
        }
    }

    private void ClearTarget()
    {
        currentTarget = null;
        currentKulkas = null;
        currentShowcase = null;
        blockingCollider = null;
        failureReason = "";

        HidePrompt();
    }

    private void OnDisable()
    {
        wasControlActive = false;
        ClearTarget();
    }
}
