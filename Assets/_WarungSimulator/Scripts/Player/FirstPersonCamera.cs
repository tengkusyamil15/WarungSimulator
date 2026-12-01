
using UnityEngine;

public class FirstPersonCamera : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 4f;
    public float crouchSpeed = 2f;

    [Header("Mouse Look")]
    public float mouseSensitivity = 2f;
    public float maxLookAngle = 80f;

    [Header("Head Bob")]
    public float walkBobSpeed = 10f;
    public float walkBobAmount = 0.045f;
    public float sideBobAmount = 0.025f;

    [Header("Crouch")]
    public float standingHeight = 1.7f;
    public float crouchHeight = 1.1f;
    public float crouchTransitionSpeed = 8f;

    private float xRotation = 0f;
    private float bobTimer = 0f;

    private bool isCrouching = false;
    private Vector3 initialPosition;

    private CharacterController controller;

    void Start()
    {
        controller = GetComponent<CharacterController>();

        if (controller == null)
        {
            controller = gameObject.AddComponent<CharacterController>();
        }

        initialPosition = transform.localPosition;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        MouseLook();
        Movement();
        Crouch();
        HeadBob();
    }

    void MouseLook()
    {
        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity;

        xRotation -= mouseY;
        xRotation = Mathf.Clamp(xRotation, -maxLookAngle, maxLookAngle);

        transform.localRotation = Quaternion.Euler(xRotation, 0f, 0f);

        transform.parent.Rotate(Vector3.up * mouseX);
    }

    void Movement()
    {
        float horizontal = Input.GetAxisRaw("Horizontal");
        float vertical = Input.GetAxisRaw("Vertical");

        Vector3 move = transform.parent.forward * vertical +
                       transform.parent.right * horizontal;

        move.Normalize();

        float speed = isCrouching ? crouchSpeed : moveSpeed;

        controller.Move(move * speed * Time.deltaTime);
    }

    void Crouch()
    {
        if (Input.GetKeyDown(KeyCode.C))
        {
            isCrouching = !isCrouching;
        }

        float targetHeight = isCrouching ? crouchHeight : standingHeight;

        controller.height = Mathf.Lerp(
            controller.height,
            targetHeight,
            Time.deltaTime * crouchTransitionSpeed
        );

        Vector3 center = controller.center;
        center.y = controller.height / 2f;
        controller.center = center;
    }

    void HeadBob()
    {
        float horizontal = Input.GetAxisRaw("Horizontal");
        float vertical = Input.GetAxisRaw("Vertical");

        bool isMoving = Mathf.Abs(horizontal) > 0.1f ||
                        Mathf.Abs(vertical) > 0.1f;

        float speed = isCrouching ? walkBobSpeed * 0.65f : walkBobSpeed;

        if (isMoving)
        {
            bobTimer += Time.deltaTime * speed;

            float bobY = Mathf.Sin(bobTimer) * walkBobAmount;
            float bobX = Mathf.Cos(bobTimer * 0.5f) * sideBobAmount;

            Vector3 targetPosition = initialPosition +
                new Vector3(bobX, bobY, 0f);

            transform.localPosition = Vector3.Lerp(
                transform.localPosition,
                targetPosition,
                Time.deltaTime * 10f
            );
        }
        else
        {
            bobTimer = 0f;

            transform.localPosition = Vector3.Lerp(
                transform.localPosition,
                initialPosition,
                Time.deltaTime * 5f
            );
        }
    }
}
