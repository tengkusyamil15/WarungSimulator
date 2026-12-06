
using UnityEngine;
using UnityEngine.InputSystem;

public class CustomerServeInteraction : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private FirstPersonController playerController;

    [Header("Interaction Settings")]
    [SerializeField, Min(0.5f)] private float interactDistance = 3.5f;
    [SerializeField, Min(0.05f)] private float detectionRadius = 0.3f;
    [SerializeField] private Key serveKey = Key.F;
    [SerializeField] private LayerMask hitMask = ~0;

    [Header("Prompt Settings")]
    [SerializeField] private string promptText = "Serahkan pesanan";
    [SerializeField] private int promptFontSize = 20;
    [SerializeField] private float promptOffset = 24f;

    private CustomerNPC lookedNpc;

    private void Awake()
    {
        if (playerController == null)
            playerController = GetComponent<FirstPersonController>();

        if (playerCamera == null)
            playerCamera = GetComponentInChildren<Camera>();

        if (playerCamera == null)
            playerCamera = Camera.main;
    }

    private void Update()
    {
        lookedNpc = null;

        if (playerCamera == null ||
            playerController == null ||
            !playerController.CanControl ||
            Cursor.lockState != CursorLockMode.Locked ||
            Time.timeScale == 0f)
        {
            return;
        }

        DetectNPC();

        if (lookedNpc == null) return;

        Keyboard keyboard = Keyboard.current;

        if (keyboard != null && keyboard[serveKey].wasPressedThisFrame)
        {
            if (CustomerManager.Instance == null)
            {
                Debug.LogError("[CUSTOMER] CustomerManager belum ada di scene.", this);
            }
            else
            {
                CustomerManager.Instance.TryServe(lookedNpc);
            }
        }
    }

    private void DetectNPC()
    {
        Ray ray = playerCamera.ViewportPointToRay(
            new Vector3(0.5f, 0.5f, 0f)
        );

        RaycastHit[] hits = Physics.SphereCastAll(
            ray,
            detectionRadius,
            interactDistance,
            hitMask,
            QueryTriggerInteraction.Collide
        );

        float bestDistance = float.MaxValue;

        foreach (RaycastHit hit in hits)
        {
            CustomerNPC npc = hit.collider.GetComponentInParent<CustomerNPC>();

            if (npc == null || !npc.CanBeServed)
                continue;

            if (hit.distance < bestDistance)
            {
                bestDistance = hit.distance;
                lookedNpc = npc;
            }
        }
    }

    private void OnGUI()
    {
        if (lookedNpc == null) return;

        GUIStyle style = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = promptFontSize,
            fontStyle = FontStyle.Bold
        };

        style.normal.textColor = Color.white;

        GUI.Label(
            new Rect(
                0f,
                Screen.height * 0.5f + promptOffset,
                Screen.width,
                40f
            ),
            "[" + serveKey + "] " + promptText,
            style
        );
    }

    private void OnDrawGizmosSelected()
    {
        if (playerCamera == null) return;

        Ray ray = playerCamera.ViewportPointToRay(
            new Vector3(0.5f, 0.5f, 0f)
        );

        Gizmos.color = Color.yellow;

        Gizmos.DrawWireSphere(
            ray.origin + ray.direction * interactDistance,
            detectionRadius
        );
    }
}
