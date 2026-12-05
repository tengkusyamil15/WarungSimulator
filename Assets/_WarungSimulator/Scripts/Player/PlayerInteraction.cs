
using System;
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

public class PlayerInteraction : MonoBehaviour
{
    [Header("Player References")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private FirstPersonController playerController;

    [Header("Interaction Settings")]
    [SerializeField] private float interactionDistance = 2.5f;
    [SerializeField] private LayerMask interactionMask = ~0;

    [Header("UI References")]
    [SerializeField] private TMP_Text interactionPrompt;

    [Header("Debug Settings")]
    [SerializeField] private bool showDebugRay = true;

    private ShelfInteractable currentTarget;

    private void Start()
    {
        HidePrompt();

        if (playerCamera == null ||
            playerController == null ||
            interactionPrompt == null)
        {
            Debug.LogError(
                "[INTERACTION] Referensi Inspector belum lengkap.",
                this
            );

            enabled = false;
        }
    }

    private void LateUpdate()
    {
        if (!playerController.CanControl ||
            Cursor.lockState != CursorLockMode.Locked ||
            Time.timeScale == 0f)
        {
            ClearTarget();
            return;
        }

        DetectInteractable();
        HandleInteraction();
    }

    private void DetectInteractable()
    {
        Ray ray = playerCamera.ViewportPointToRay(
            new Vector3(0.5f, 0.5f, 0f)
        );

        currentTarget = null;

        RaycastHit[] hits = Physics.RaycastAll(
            ray,
            interactionDistance,
            interactionMask,
            QueryTriggerInteraction.Collide
        );

        // Urutkan collider dari yang paling dekat.
        Array.Sort(
            hits,
            (a, b) => a.distance.CompareTo(b.distance)
        );

        foreach (RaycastHit hit in hits)
        {
            // Abaikan collider milik player sendiri.
            if (hit.collider.transform.IsChildOf(transform))
                continue;

            ShelfInteractable interactable =
                hit.collider.GetComponentInParent<ShelfInteractable>();

            if (interactable != null &&
                interactable.CanInteract)
            {
                currentTarget = interactable;
                break;
            }

            // Trigger lain tidak menghalangi raycast.
            if (hit.collider.isTrigger)
                continue;

            // Collider fisik menghalangi interaksi.
            break;
        }

        if (currentTarget != null)
        {
            ShowPrompt(
                currentTarget.GetInteractionPrompt()
            );
        }
        else
        {
            HidePrompt();
        }

        if (showDebugRay)
        {
            Debug.DrawRay(
                ray.origin,
                ray.direction * interactionDistance,
                currentTarget != null
                    ? Color.green
                    : Color.red
            );
        }
    }

    private void HandleInteraction()
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard == null || currentTarget == null)
            return;

        if (keyboard.eKey.wasPressedThisFrame)
        {
            currentTarget.Interact();
        }
    }

    private void ShowPrompt(string message)
    {
        interactionPrompt.text = message;

        if (!interactionPrompt.gameObject.activeSelf)
        {
            interactionPrompt.gameObject.SetActive(true);
        }
    }

    private void HidePrompt()
    {
        if (interactionPrompt != null)
        {
            interactionPrompt.gameObject.SetActive(false);
        }
    }

    private void ClearTarget()
    {
        currentTarget = null;
        HidePrompt();
    }

    private void OnDisable()
    {
        ClearTarget();
    }
}
