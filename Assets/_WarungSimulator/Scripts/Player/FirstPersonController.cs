
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class FirstPersonController : MonoBehaviour
{
    [Header("Camera Reference")]
    [SerializeField] private Transform cameraPivot;

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 4f;
    [SerializeField] private float crouchSpeed = 2f;
    [SerializeField] private float sprintSpeed = 7f;
    [SerializeField] private float gravity = 20f;

    [Header("Jump")]
    [SerializeField] private float jumpHeight = 0.6f;

    [Header("Mouse Look")]
    [SerializeField] private float mouseSensitivity = 2.5f;
    [SerializeField] private float maxLookAngle = 80f;

    [Header("Camera Zoom")]
    [SerializeField] private float minZoomFOV = 18f;
    [SerializeField] private float zoomSpeed = 10f;
    [SerializeField] private float zoomSmooth = 12f;

    [Header("Head Bob")]
    [SerializeField] private float bobSpeed = 10f;
    [SerializeField] private float bobAmount = 0.045f;
    [SerializeField] private float sideBobAmount = 0.025f;
    [SerializeField] private float bobSmooth = 10f;

    [Header("Crouch")]
    [SerializeField] private float standingHeight = 1.6f;
    [SerializeField] private float crouchHeight = 1f;
    [SerializeField] private float crouchSmooth = 8f;

    [Header("Ground Check")]
    [SerializeField] private bool isGrounded;

    [Header("Interaction / Raycast")]
    [SerializeField] private bool useBuiltInInteraction = true;
    [SerializeField] private float interactDistance = 3f;
    [SerializeField] private LayerMask interactionLayer = ~0;
    [SerializeField] private Key interactKey = Key.E;

    [Header("Grab Object")]
    [SerializeField] private Transform holdPoint;
    [SerializeField] private float grabDistance = 3f;

    [Header("Crosshair")]
    [SerializeField] private bool showCrosshair = true;
    [SerializeField] private float crosshairSize = 8f;
    [SerializeField] private float crosshairThickness = 2f;
    [SerializeField] private Color crosshairColor = Color.white;
    [SerializeField] private Color targetColor = Color.green;

    // =====================================
    // WALK AUDIO
    // =====================================

    [Header("Walk Audio")]
    [SerializeField] private AudioClip walkAudioClip;
    [SerializeField] private float walkAudioThreshold = 0.1f;

    [Range(0f, 1f)]
    [SerializeField] private float walkAudioVolume = 1f;

    private AudioSource walkAudioSource;

    // =====================================
    // COMPONENTS
    // =====================================

    private CharacterController controller;
    private Camera playerCamera;

    // =====================================
    // MOUSE LOOK
    // =====================================

    private float xRotation;
    private float yRotation;

    // =====================================
    // CAMERA ZOOM
    // =====================================

    private float defaultFieldOfView;
    private float targetFieldOfView;

    // =====================================
    // MOVEMENT
    // =====================================

    private float verticalVelocity;
    private float currentHeight;
    private float controllerBottomOffset;
    private Vector3 originalControllerCenter;

    // =====================================
    // HEAD BOB
    // =====================================

    private float bobTimer;
    private float currentBobX;
    private float currentBobY;

    private Vector3 cameraOriginalPosition;

    // =====================================
    // STATES
    // =====================================

    private bool canControl = true;
    private bool isCrouching;
    private bool isSprinting;

    // =====================================
    // INTERACTION
    // =====================================

    private RaycastHit interactionHit;
    private bool hasTarget;

    // =====================================
    // GRAB
    // =====================================

    private Rigidbody heldObject;
    private bool originalIsKinematic;
    private bool originalUseGravity;

    public bool CanControl => canControl;
    public bool UsesBuiltInInteraction => useBuiltInInteraction;
    public bool IsGrounded => isGrounded;
    public bool IsCrouching => isCrouching;
    public bool IsSprinting => isSprinting;
    public bool HasTarget => hasTarget;
    public RaycastHit CurrentTarget => interactionHit;
    public bool IsHoldingObject => heldObject != null;

    // =====================================
    // AWAKE
    // =====================================

    private void Awake()
    {
        controller = GetComponent<CharacterController>();

        // Initialize Walk Audio
        if (walkAudioClip != null)
        {
            walkAudioSource = GetComponent<AudioSource>();

            if (walkAudioSource == null)
                walkAudioSource = gameObject.AddComponent<AudioSource>();

            walkAudioSource.clip = walkAudioClip;
            walkAudioSource.loop = true;
            walkAudioSource.playOnAwake = false;
            walkAudioSource.volume = walkAudioVolume;
            walkAudioSource.Stop();
        }

        if (cameraPivot == null)
        {
            Debug.LogError("CameraPivot belum dihubungkan!");
            enabled = false;
            return;
        }

        playerCamera = cameraPivot.GetComponent<Camera>();

        if (playerCamera == null)
        {
            playerCamera =
                cameraPivot.GetComponentInChildren<Camera>();
        }

        if (playerCamera == null)
        {
            Debug.LogError("Camera tidak ditemukan!");
            enabled = false;
            return;
        }

        // Save original controller dimensions
        originalControllerCenter = controller.center;

        controllerBottomOffset =
            originalControllerCenter.y -
            controller.height / 2f;

        // Initialize standing height
        currentHeight = standingHeight;

        controller.height = standingHeight;

        controller.center = new Vector3(
            originalControllerCenter.x,
            controllerBottomOffset + standingHeight / 2f,
            originalControllerCenter.z
        );

        controller.minMoveDistance = 0f;

        // Save camera position
        cameraOriginalPosition = cameraPivot.localPosition;

        // Initialize mouse rotation
        yRotation = transform.eulerAngles.y;
        xRotation = 0f;
    }

    // =====================================
    // START
    // =====================================

    private void Start()
    {
        defaultFieldOfView = playerCamera.fieldOfView;
        targetFieldOfView = defaultFieldOfView;

        SetControlEnabled(true);

        if (GetComponent<GameplayPauseMenu>() == null)
            gameObject.AddComponent<GameplayPauseMenu>();
    }

    // =====================================
    // UPDATE
    // =====================================

    private void Update()
    {
        HandleCursor();

        if (!canControl)
        {
            StopWalkAudio();
            return;
        }

        if (Cursor.lockState != CursorLockMode.Locked)
        {
            StopWalkAudio();
            return;
        }

        HandleMouseLook();
        HandleCameraZoom();
        HandleCrouch();
        HandleGroundCheck();
        HandleMovement();

        // WALK AUDIO
        HandleWalkAudio();

        HandleHeadBob();

        // MainScene can delegate interaction to PlayerInteraction.
        if (useBuiltInInteraction)
        {
            HandleInteractionRaycast();
        }
        else
        {
            hasTarget = false;

            if (heldObject != null)
                DropObject();
        }
    }

    // =====================================
    // LATE UPDATE
    // =====================================

    private void LateUpdate()
    {
        if (heldObject != null && holdPoint != null)
        {
            heldObject.position = holdPoint.position;
            heldObject.rotation = holdPoint.rotation;
        }
    }

    // =====================================
    // MOUSE LOOK
    // =====================================

    private void HandleMouseLook()
    {
        Mouse mouse = Mouse.current;

        if (mouse == null)
            return;

        Vector2 mouseDelta = mouse.delta.ReadValue();

        float mouseX =
            mouseDelta.x * mouseSensitivity * 0.01f;

        float mouseY =
            mouseDelta.y * mouseSensitivity * 0.01f;

        yRotation += mouseX;
        xRotation -= mouseY;

        xRotation = Mathf.Clamp(
            xRotation,
            -maxLookAngle,
            maxLookAngle
        );

        transform.rotation = Quaternion.Euler(
            0f,
            yRotation,
            0f
        );

        cameraPivot.localRotation = Quaternion.Euler(
            xRotation,
            0f,
            0f
        );
    }

    // =====================================
    // CAMERA ZOOM
    // =====================================

    private void HandleCameraZoom()
    {
        Mouse mouse = Mouse.current;

        if (mouse == null || playerCamera == null)
            return;

        if (playerCamera.orthographic)
            return;

        float scrollInput = mouse.scroll.ReadValue().y;

        // Normalize mouse scroll
        if (Mathf.Abs(scrollInput) >= 10f)
        {
            scrollInput /= 120f;
        }

        if (Mathf.Abs(scrollInput) > 0.01f)
        {
            targetFieldOfView -=
                scrollInput * zoomSpeed;
        }

        targetFieldOfView = Mathf.Clamp(
            targetFieldOfView,
            minZoomFOV,
            defaultFieldOfView
        );

        playerCamera.fieldOfView = Mathf.Lerp(
            playerCamera.fieldOfView,
            targetFieldOfView,
            Time.deltaTime * zoomSmooth
        );
    }

    // =====================================
    // GROUND CHECK
    // =====================================

    private void HandleGroundCheck()
    {
        // Use CharacterController native ground detection.
        // Do not use a long SphereCast here because it can
        // detect the floor while the player is jumping.

        isGrounded = controller.isGrounded;
    }

    // =====================================
    // MOVEMENT + SPRINT + JUMP
    // =====================================

    private void HandleMovement()
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard == null)
            return;

        // Movement input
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

        // Movement direction
        Vector3 forward =
            Quaternion.Euler(0f, yRotation, 0f) *
            Vector3.forward;

        Vector3 right =
            Quaternion.Euler(0f, yRotation, 0f) *
            Vector3.right;

        Vector3 move =
            forward * vertical +
            right * horizontal;

        move = Vector3.ClampMagnitude(move, 1f);

        // =================================
        // SPRINT
        // =================================

        isSprinting =
            keyboard.leftShiftKey.isPressed &&
            !isCrouching &&
            move.sqrMagnitude > 0.01f;

        float speed;

        if (isCrouching)
            speed = crouchSpeed;
        else if (isSprinting)
            speed = sprintSpeed;
        else
            speed = moveSpeed;

        // =================================
        // GROUND STATE BEFORE MOVEMENT
        // =================================

        bool groundedBeforeMove = controller.isGrounded;

        isGrounded = groundedBeforeMove;

        if (groundedBeforeMove && verticalVelocity < 0f)
        {
            verticalVelocity = -2f;
        }

        // =================================
        // JUMP
        // =================================

        if (groundedBeforeMove &&
            !isCrouching &&
            keyboard.spaceKey.wasPressedThisFrame)
        {
            verticalVelocity = Mathf.Sqrt(
                2f * gravity * jumpHeight
            );

            isGrounded = false;
            groundedBeforeMove = false;
        }

        // =================================
        // GRAVITY
        // =================================

        if (!groundedBeforeMove)
        {
            verticalVelocity -= gravity * Time.deltaTime;
        }

        // =================================
        // FINAL MOVEMENT
        // =================================

        Vector3 movement =
            move * speed +
            Vector3.up * verticalVelocity;

        CollisionFlags collisionFlags = controller.Move(
            movement * Time.deltaTime
        );

        // =================================
        // UPDATE GROUND STATE AFTER MOVE
        // =================================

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

        // Stop upward velocity if hitting a ceiling
        if ((collisionFlags & CollisionFlags.Above) != 0)
        {
            if (verticalVelocity > 0f)
            {
                verticalVelocity = 0f;
            }
        }
    }

    // =====================================
    // WALK AUDIO
    // =====================================

    private void HandleWalkAudio()
    {
        if (walkAudioSource == null)
            return;

        Vector3 horizontalVelocity = controller.velocity;
        horizontalVelocity.y = 0f;

        bool isMoving =
            horizontalVelocity.magnitude > walkAudioThreshold;

        bool shouldPlayAudio =
            isMoving &&
            isGrounded &&
            Time.timeScale > 0f;

        if (shouldPlayAudio)
        {
            if (!walkAudioSource.isPlaying)
                walkAudioSource.Play();
        }
        else
        {
            StopWalkAudio();
        }
    }

    private void StopWalkAudio()
    {
        if (walkAudioSource != null &&
            walkAudioSource.isPlaying)
        {
            walkAudioSource.Stop();
        }
    }

    // =====================================
    // CROUCH
    // =====================================

    private void HandleCrouch()
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard == null)
            return;

        if (keyboard.leftCtrlKey.wasPressedThisFrame ||
            keyboard.rightCtrlKey.wasPressedThisFrame)
        {
            isCrouching = !isCrouching;
        }

        float targetHeight = isCrouching
            ? crouchHeight
            : standingHeight;

        // Smooth controller height
        currentHeight = Mathf.Lerp(
            currentHeight,
            targetHeight,
            Time.deltaTime * crouchSmooth
        );

        controller.height = currentHeight;

        // Keep player feet in the same position
        controller.center = new Vector3(
            originalControllerCenter.x,
            controllerBottomOffset + currentHeight / 2f,
            originalControllerCenter.z
        );
    }

    // =====================================
    // HEAD BOB
    // =====================================

    private void HandleHeadBob()
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard == null)
            return;

        bool moving =
            keyboard.wKey.isPressed ||
            keyboard.sKey.isPressed ||
            keyboard.aKey.isPressed ||
            keyboard.dKey.isPressed;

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

        // Camera crouch offset
        float crouchOffset =
            (standingHeight - currentHeight) * 0.5f;

        // Combine crouch and head bob
        cameraPivot.localPosition =
            cameraOriginalPosition +
            new Vector3(
                currentBobX,
                -crouchOffset + currentBobY,
                0f
            );
    }

    // =====================================
    // INTERACTION RAYCAST
    // =====================================

    private void HandleInteractionRaycast()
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

        Mouse mouse = Mouse.current;
        Keyboard keyboard = Keyboard.current;

        if (mouse == null || keyboard == null)
            return;

        // =================================
        // E: DROP OBJECT
        // =================================

        if (heldObject != null &&
            keyboard[interactKey].wasPressedThisFrame)
        {
            DropObject();
            return;
        }

        if (!hasTarget)
            return;

        // =================================
        // LEFT CLICK: KULKAS / SHOWCASE
        // =================================

        if (mouse.leftButton.wasPressedThisFrame)
        {
            KulkasDoor kulkas =
                interactionHit.collider
                .GetComponentInParent<KulkasDoor>();

            ShowcaseDoor showcase =
                interactionHit.collider
                .GetComponentInParent<ShowcaseDoor>();

            if (kulkas != null)
            {
                Debug.Log("[RAYCAST] KulkasDoor ditemukan!");

                kulkas.Interact();
                return;
            }

            if (showcase != null)
            {
                Debug.Log("[RAYCAST] ShowcaseDoor ditemukan!");

                showcase.Interact();
                return;
            }
        }

        // =================================
        // E: GRAB OBJECT
        // =================================

        if (keyboard[interactKey].wasPressedThisFrame)
        {
            KulkasDoor kulkas =
                interactionHit.collider
                .GetComponentInParent<KulkasDoor>();

            ShowcaseDoor showcase =
                interactionHit.collider
                .GetComponentInParent<ShowcaseDoor>();

            // Do not grab refrigerator/showcase doors
            if (kulkas != null || showcase != null)
                return;

            TryGrabObject();
        }
    }

    // =====================================
    // GRAB OBJECT
    // =====================================

    private void TryGrabObject()
    {
        if (holdPoint == null)
        {
            Debug.LogWarning(
                "[GRAB] HoldPoint belum dihubungkan!"
            );
            return;
        }

        if (interactionHit.distance > grabDistance)
            return;

        Rigidbody targetRigidbody =
            interactionHit.collider
            .GetComponentInParent<Rigidbody>();

        if (targetRigidbody == null)
        {
            Debug.LogWarning(
                "[GRAB] Objek tidak memiliki Rigidbody!"
            );
            return;
        }

        heldObject = targetRigidbody;

        originalIsKinematic = heldObject.isKinematic;
        originalUseGravity = heldObject.useGravity;

        heldObject.isKinematic = true;
        heldObject.useGravity = false;

        heldObject.linearVelocity = Vector3.zero;
        heldObject.angularVelocity = Vector3.zero;

        heldObject.transform.SetParent(null);

        heldObject.position = holdPoint.position;
        heldObject.rotation = holdPoint.rotation;

        Debug.Log(
            "[GRAB] Berhasil mengambil: " +
            heldObject.name
        );
    }

    // =====================================
    // DROP OBJECT
    // =====================================

    private void DropObject()
    {
        if (heldObject == null)
            return;

        Rigidbody objectToDrop = heldObject;

        objectToDrop.isKinematic = originalIsKinematic;
        objectToDrop.useGravity = originalUseGravity;

        heldObject = null;

        Debug.Log("[GRAB] Objek dijatuhkan!");
    }

    // =====================================
    // CROSSHAIR
    // =====================================

    private void OnGUI()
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

    // =====================================
    // CURSOR CONTROL
    // =====================================

    private void HandleCursor()
    {
        GameplayPauseMenu pauseMenu = GetComponent<GameplayPauseMenu>();
        if (pauseMenu != null && pauseMenu.isActiveAndEnabled)
            return;

        Keyboard keyboard = Keyboard.current;

        if (keyboard == null)
            return;

        if (keyboard.escapeKey.wasPressedThisFrame)
        {
            bool isLocked =
                Cursor.lockState == CursorLockMode.Locked;

            SetControlEnabled(!isLocked);
        }

        if (Mouse.current != null &&
            Mouse.current.leftButton.wasPressedThisFrame &&
            Cursor.lockState != CursorLockMode.Locked)
        {
            SetControlEnabled(true);
        }
    }

    // =====================================
    // CONTROL ENABLE / DISABLE
    // =====================================

    public void SetControlEnabled(bool value)
    {
        canControl = value;

        if (!value)
            StopWalkAudio();

        Cursor.lockState = value
            ? CursorLockMode.Locked
            : CursorLockMode.None;

        Cursor.visible = !value;
    }

    // =====================================
    // MOUSE SENSITIVITY
    // =====================================

    public void SetMouseSensitivity(float value)
    {
        mouseSensitivity = Mathf.Max(0f, value);
    }

    // =====================================
    // ON DISABLE
    // =====================================

    private void OnDisable()
    {
        StopWalkAudio();

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (heldObject != null)
        {
            DropObject();
        }
    }
}
