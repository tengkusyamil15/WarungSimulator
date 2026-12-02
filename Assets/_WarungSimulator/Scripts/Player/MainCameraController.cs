
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(Camera))]
public class MainCameraController : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 4f;
    public float crouchSpeed = 2f;
    public float sprintSpeed = 7f;
    public float gravity = 20f;

    [Header("Jump")]
    public float jumpHeight = 0.3f;

    [Header("Mouse Look")]
    public float mouseSensitivity = 0.5f;
    public float maxLookAngle = 80f;

    [Header("Camera Zoom")]
    public float minZoomFOV = 30f;
    public float zoomSpeed = 10f;
    public float zoomSmooth = 12f;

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

    [Header("Interaction / Raycast")]
    public float interactDistance = 3f;
    public LayerMask interactionLayer = ~0;
    public KeyCode interactKey = KeyCode.E;

    [Header("Crosshair")]
    public bool showCrosshair = true;
    public float crosshairSize = 8f;
    public float crosshairThickness = 2f;
    public Color crosshairColor = Color.white;
    public Color targetColor = Color.green;

    // Components
    private CharacterController controller;
    private Camera playerCamera;

    // Mouse
    private float xRotation;
    private float yRotation;

    // Camera Zoom
    private float defaultFieldOfView;
    private float targetFieldOfView;

    // Movement
    private float verticalVelocity;
    private float currentHeight;

    // Head Bob
    private float bobTimer;
    private float currentBobY;
    private float currentBobX;

    // States
    private bool isCrouching;
    private bool isGrounded;
    private bool isSprinting;

    // Raycast
    private RaycastHit interactionHit;
    private bool hasTarget;

    public bool IsGrounded => isGrounded;
    public bool IsCrouching => isCrouching;
    public bool IsSprinting => isSprinting;
    public bool HasTarget => hasTarget;
    public RaycastHit CurrentTarget => interactionHit;

    void Start()
    {
        controller = GetComponent<CharacterController>();
        playerCamera = GetComponent<Camera>();

        currentHeight = standingHeight;

        controller.height = standingHeight;
        controller.radius = 0.3f;

        controller.center = new Vector3(
            0f,
            -standingHeight / 2f,
            0f
        );

        controller.minMoveDistance = 0f;

        // Save default camera zoom
        defaultFieldOfView = playerCamera.fieldOfView;
        targetFieldOfView = defaultFieldOfView;

        Vector3 angles = transform.eulerAngles;

        yRotation = angles.y;
        xRotation = angles.x;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        MouseLook();

        CameraZoom();

        Crouch();

        GroundCheck();

        Movement();

        HeadBob();

        InteractionRaycast();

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

    // ==============================
    // MOUSE LOOK
    // ==============================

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

    // ==============================
    // CAMERA ZOOM
    // ==============================

    void CameraZoom()
    {
        float scrollInput = Input.GetAxis("Mouse ScrollWheel");

        // Scroll Up = Zoom In
        // Scroll Down = Zoom Out

        if (scrollInput != 0f)
        {
            targetFieldOfView -= scrollInput * zoomSpeed * 10f;
        }

        // Zoom In cannot exceed minimum FOV.
        // Zoom Out cannot exceed default FOV.

        targetFieldOfView = Mathf.Clamp(
            targetFieldOfView,
            minZoomFOV,
            defaultFieldOfView
        );

        // Smooth camera zoom
        playerCamera.fieldOfView = Mathf.Lerp(
            playerCamera.fieldOfView,
            targetFieldOfView,
            Time.deltaTime * zoomSmooth
        );
    }

    // ==============================
    // GROUND CHECK
    // ==============================

    void GroundCheck()
    {
        isGrounded = controller.isGrounded;

        if (isGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = -2f;
        }
    }

    // ==============================
    // MOVEMENT + SPRINT + JUMP
    // ==============================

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

        // Sprint
        isSprinting =
            Input.GetKey(KeyCode.LeftShift) &&
            !isCrouching &&
            move.sqrMagnitude > 0.01f;

        float speed;

        if (isCrouching)
        {
            speed = crouchSpeed;
        }
        else if (isSprinting)
        {
            speed = sprintSpeed;
        }
        else
        {
            speed = moveSpeed;
        }

        // Jump
        if (isGrounded && Input.GetKeyDown(KeyCode.Space))
        {
            verticalVelocity = Mathf.Sqrt(
                2f * gravity * jumpHeight
            );

            isGrounded = false;
        }

        // Gravity
        if (!isGrounded)
        {
            verticalVelocity -= gravity * Time.deltaTime;
        }

        Vector3 movement =
            move * speed +
            Vector3.up * verticalVelocity;

        CollisionFlags collisionFlags = controller.Move(
            movement * Time.deltaTime
        );

        // Update grounded state
        if ((collisionFlags & CollisionFlags.Below) != 0)
        {
            isGrounded = true;

            if (verticalVelocity < 0f)
            {
                verticalVelocity = -2f;
            }
        }
        else
        {
            isGrounded = controller.isGrounded;
        }
    }

    // ==============================
    // CROUCH
    // ==============================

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

        controller.height = currentHeight;

        controller.center = new Vector3(
            0f,
            -currentHeight / 2f,
            0f
        );
    }

    // ==============================
    // HEAD BOB
    // ==============================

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
                : isSprinting
                    ? bobSpeed * 1.3f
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
    }

    // ==============================
    // INTERACTION RAYCAST
    // ==============================

    
    
    void InteractionRaycast()
    {
        Ray ray = playerCamera.ViewportPointToRay(
            new Vector3(0.5f, 0.5f, 0f)
        );

        hasTarget = Physics.Raycast(
            ray,
            out interactionHit,
            interactDistance,
            interactionLayer,
            QueryTriggerInteraction.Collide
        );

        Debug.DrawRay(
            ray.origin,
            ray.direction * interactDistance,
            hasTarget ? Color.green : Color.red
        );

        if (hasTarget && Input.GetKeyDown(interactKey))
        {
            Debug.Log(
                "[RAYCAST] Mengenai objek: " +
                interactionHit.collider.name
            );

            // Cek KulkasDoor
            KulkasDoor kulkas =
                interactionHit.collider.GetComponentInParent<KulkasDoor>();

            // Cek ShowcaseDoor
            ShowcaseDoor showcase =
                interactionHit.collider.GetComponentInParent<ShowcaseDoor>();

            if (kulkas != null)
            {
                Debug.Log("[RAYCAST] KulkasDoor ditemukan!");

                kulkas.Interact();
            }
            else if (showcase != null)
            {
                Debug.Log("[RAYCAST] ShowcaseDoor ditemukan!");

                showcase.Interact();
            }
            else
            {
                Debug.LogWarning(
                    "[RAYCAST] Tidak ditemukan script interaksi pada " +
                    interactionHit.collider.name +
                    " maupun parent-nya!"
                );
            }
        }
    }



    // ==============================
    // CROSSHAIR
    // ==============================

    void OnGUI()
    {
        if (!showCrosshair)
            return;

        float centerX = Screen.width / 2f;
        float centerY = Screen.height / 2f;

        Color originalColor = GUI.color;

        GUI.color = hasTarget
            ? targetColor
            : crosshairColor;

        // Horizontal line
        GUI.DrawTexture(
            new Rect(
                centerX - crosshairSize / 2f,
                centerY - crosshairThickness / 2f,
                crosshairSize,
                crosshairThickness
            ),
            Texture2D.whiteTexture
        );

        // Vertical line
        GUI.DrawTexture(
            new Rect(
                centerX - crosshairThickness / 2f,
                centerY - crosshairSize / 2f,
                crosshairThickness,
                crosshairSize
            ),
            Texture2D.whiteTexture
        );

        GUI.color = originalColor;
    }
}
