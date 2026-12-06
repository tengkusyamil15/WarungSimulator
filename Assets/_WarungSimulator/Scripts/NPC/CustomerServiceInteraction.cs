using UnityEngine;
using UnityEngine.InputSystem;

public class CustomerServeInteraction : MonoBehaviour
{
    [SerializeField] private Camera playerCamera;
    [SerializeField] private FirstPersonController playerController;
    [SerializeField, Min(0.5f)] private float interactDistance = 3f;
    [SerializeField] private Key serveKey = Key.F;
    [SerializeField] private LayerMask hitMask = ~0;

    private CustomerNPC lookedNpc;

    private void Awake()
    {
        if (playerController == null) playerController = GetComponent<FirstPersonController>();
        if (playerCamera == null) playerCamera = GetComponentInChildren<Camera>();
        if (playerCamera == null) playerCamera = Camera.main;
    }

    private void Update()
    {
        lookedNpc = null;

        if (playerCamera == null || playerController == null || !playerController.CanControl ||
            Cursor.lockState != CursorLockMode.Locked || Time.timeScale == 0f)
            return;

        Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        RaycastHit[] hits = Physics.RaycastAll(ray, interactDistance, hitMask, QueryTriggerInteraction.Collide);

        float best = float.MaxValue;
        foreach (RaycastHit hit in hits)
        {
            CustomerNPC npc = hit.collider.GetComponentInParent<CustomerNPC>();
            if (npc != null && hit.distance < best)
            {
                best = hit.distance;
                lookedNpc = npc;
            }
        }

        if (lookedNpc != null && !lookedNpc.CanBeServed) lookedNpc = null;
        if (lookedNpc == null) return;

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard[serveKey].wasPressedThisFrame)
        {
            if (CustomerManager.Instance == null)
                Debug.LogError("[CUSTOMER] CustomerManager belum ada di scene.", this);
            else
                CustomerManager.Instance.TryServe(lookedNpc);
        }
    }

    private void OnGUI()
    {
        if (lookedNpc == null) return;
        var style = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 20,
            fontStyle = FontStyle.Bold
        };
        style.normal.textColor = Color.white;
        GUI.Label(new Rect(0f, Screen.height * 0.5f + 24f, Screen.width, 40f),
            "[" + serveKey + "] Serahkan pesanan", style);
    }
}