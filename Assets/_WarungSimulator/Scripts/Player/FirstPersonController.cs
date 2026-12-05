
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class FirstPersonController : MonoBehaviour
{
    [Header("Camera Reference")]
    [SerializeField] private Transform cameraPivot;

    [Header("Movement Settings")]
    [SerializeField] private float moveSpeed = 4.5f;
    [SerializeField] private float gravity = -9.81f;

    [Header("Mouse Look Settings")]
    [SerializeField] private float mouseSensitivity = 0.1f;
    [SerializeField] private float verticalLookLimit = 80f;

    private CharacterController controller;
    private float verticalVelocity;
    private float cameraPitch;
    private bool canControl = true;

    public bool CanControl => canControl;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();

        if (cameraPivot == null)
        {
            Debug.LogError("CameraPivot belum dihubungkan!");
            enabled = false;
        }
    }

    private void Start()
    {
        SetControlEnabled(true);
    }

    private void Update()
    {
        HandleCursor();

        if (!canControl)
            return;

        if (Cursor.lockState != CursorLockMode.Locked)
            return;

        HandleMovement();
        HandleMouseLook();
    }

    private void HandleMovement()
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard == null)
            return;

        float horizontal = 0f;
        float vertical = 0f;

        if (keyboard.wKey.isPressed)
            vertical += 1f;

        if (keyboard.sKey.isPressed)
            vertical -= 1f;

        if (keyboard.aKey.isPressed)
            horizontal -= 1f;

        if (keyboard.dKey.isPressed)
            horizontal += 1f;

        Vector3 moveDirection =
            transform.right * horizontal +
            transform.forward * vertical;

        moveDirection = Vector3.ClampMagnitude(
            moveDirection, 1f
        );

        // Menjaga player tetap menempel pada lantai
        if (controller.isGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = -2f;
        }

        // Gravitasi
        verticalVelocity += gravity * Time.deltaTime;

        Vector3 velocity = moveDirection * moveSpeed;
        velocity.y = verticalVelocity;

        controller.Move(velocity * Time.deltaTime);
    }

    private void HandleMouseLook()
    {
        Mouse mouse = Mouse.current;

        if (mouse == null)
            return;

        Vector2 mouseDelta = mouse.delta.ReadValue();

        float mouseX = mouseDelta.x * mouseSensitivity;
        float mouseY = mouseDelta.y * mouseSensitivity;

        // Rotasi horizontal player
        transform.Rotate(Vector3.up * mouseX);

        // Rotasi vertikal kamera
        cameraPitch -= mouseY;

        cameraPitch = Mathf.Clamp(
            cameraPitch,
            -verticalLookLimit,
            verticalLookLimit
        );

        cameraPivot.localRotation = Quaternion.Euler(
            cameraPitch, 0f, 0f
        );
    }

    private void HandleCursor()
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard == null)
            return;

        if (keyboard.escapeKey.wasPressedThisFrame)
        {
            bool isLocked =
                Cursor.lockState == CursorLockMode.Locked;

            SetControlEnabled(!isLocked);
        }
    }

    public void SetControlEnabled(bool value)
    {
        canControl = value;

        Cursor.lockState = value
            ? CursorLockMode.Locked
            : CursorLockMode.None;

        Cursor.visible = !value;
    }

    public void SetMouseSensitivity(float value)
    {
        mouseSensitivity = Mathf.Max(0f, value);
    }

    private void OnDisable()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}
