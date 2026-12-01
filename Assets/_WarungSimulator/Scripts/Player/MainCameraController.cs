
using UnityEngine;

public class MainCameraController : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 4f;
    public float crouchSpeed = 2f;
    public float gravity = 20f;

    [Header("Mouse Look")]
    public float mouseSensitivity = 2f;
    public float maxLookAngle = 80f;

    [Header("Head Bob")]
    public float bobSpeed = 10f;
    public float bobAmount = 0.045f;
    public float sideBobAmount = 0.025f;
    public float bobSmooth = 10f;

    [Header("Crouch")]
    public float standingHeight = 1.6f;
    public float crouchHeight = 1.0f;
    public float crouchSmooth = 8f;

    [Header("Ground Check")]
    public LayerMask groundLayer = ~0;
    public float groundCheckDistance = 0.2f;

    private float xRotation;
    private float yRotation;
    private float verticalVelocity;
    private float bobTimer;

    private float currentHeight;
    private float currentBobY;
    private float currentBobX;

    private bool isCrouching;
    private bool isGrounded;

    private Vector3 startPosition;

    void Start()
    {
        startPosition = transform.position;

        currentHeight = standingHeight;

        Vector3 angles = transform.eulerAngles;

        yRotation = angles.y;
        xRotation = angles.x;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        MouseLook();
        GroundCheck();
        Movement();
        Crouch();
        HeadBob();

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        if (Input.GetMouseButtonDown(0))
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    void MouseLook()
    {
        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity;

        yRotation += mouseX;
        xRotation -= mouseY;

        xRotation = Mathf.Clamp(
            xRotation,
            -maxLookAngle,
            maxLookAngle
        );

        transform.rotation = Quaternion.Euler(
            xRotation,
            yRotation,
            0f
        );
    }

    void GroundCheck()
    {
        isGrounded = Physics.Raycast(
            transform.position,
            Vector3.down,
            out RaycastHit hit,
            currentHeight + groundCheckDistance,
            groundLayer,
            QueryTriggerInteraction.Ignore
        );

        if (isGrounded && verticalVelocity < 0)
        {
            verticalVelocity = 0f;
        }
    }

    void Movement()
    {
        float horizontal = Input.GetAxisRaw("Horizontal");
        float vertical = Input.GetAxisRaw("Vertical");

        Vector3 forward = Quaternion.Euler(
            0f, yRotation, 0f
        ) * Vector3.forward;

        Vector3 right = Quaternion.Euler(
            0f, yRotation, 0f
        ) * Vector3.right;

        Vector3 move =
            forward * vertical +
            right * horizontal;

        move = Vector3.ClampMagnitude(move, 1f);

        float speed = isCrouching
            ? crouchSpeed
            : moveSpeed;

        if (!isGrounded)
        {
            verticalVelocity -= gravity * Time.deltaTime;
        }

        Vector3 movement =
            move * speed +
            Vector3.up * verticalVelocity;

        transform.position += movement * Time.deltaTime;
    }

    void Crouch()
    {
        if (Input.GetKeyDown(KeyCode.C))
        {
            isCrouching = !isCrouching;
        }

        float targetHeight = isCrouching
            ? crouchHeight
            : standingHeight;

        currentHeight = Mathf.Lerp(
            currentHeight,
            targetHeight,
            Time.deltaTime * crouchSmooth
        );
    }

    void HeadBob()
    {
        float horizontal = Input.GetAxisRaw("Horizontal");
        float vertical = Input.GetAxisRaw("Vertical");

        bool moving =
            Mathf.Abs(horizontal) > 0.1f ||
            Mathf.Abs(vertical) > 0.1f;

        float targetBobX = 0f;
        float targetBobY = 0f;

        if (moving && isGrounded)
        {
            float speed = isCrouching
                ? bobSpeed * 0.65f
                : bobSpeed;

            bobTimer += Time.deltaTime * speed;

            targetBobY =
                Mathf.Sin(bobTimer) * bobAmount;

            targetBobX =
                Mathf.Cos(bobTimer * 0.5f) * sideBobAmount;
        }
        else
        {
            bobTimer = 0f;
        }

        currentBobX = Mathf.Lerp(
            currentBobX,
            targetBobX,
            Time.deltaTime * bobSmooth
        );

        currentBobY = Mathf.Lerp(
            currentBobY,
            targetBobY,
            Time.deltaTime * bobSmooth
        );

        Vector3 position = transform.position;

        position.y = startPosition.y
            - (standingHeight - currentHeight)
            + currentBobY;

        position.x += currentBobX;

        transform.position = position;
    }
}
