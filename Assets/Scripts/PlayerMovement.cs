using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private Transform playerCamera;
    [SerializeField] private float moveSpeed = 4f;
    [SerializeField] private float mouseSensitivity = 0.1f;
    [SerializeField] private float jumpHeight = 1f;
    [SerializeField] private float gravity = -20f;

    [Header("Wall Running")]
    [SerializeField] private LayerMask wallRunLayers;
    [SerializeField] private float wallCheckDistance = 0.8f;
    [SerializeField] private float wallRunSpeed = 6f;
    [SerializeField] private float maxWallRunTime = 1.5f;
    [SerializeField] private float wallSlideSpeed = 0.5f;
    [SerializeField] private float wallJumpHeight = 1.5f;
    [SerializeField] private float wallJumpPush = 7f;
    [SerializeField] private float wallJumpCooldown = 0.2f;
    [SerializeField] private float wallJumpAirControl = 2f;

    private CharacterController controller;
    private float verticalSpeed;
    private float cameraPitch;

    private Transform currentPlatform;
    private Vector3 lastPlatformPosition;

    private Collider lastJumpedWall;
    private Collider lastRunWall;
    private float wallRunTime;
    private float wallCooldown;

    private bool wallJumpInProgress;
    private Vector3 wallJumpVelocity;

    private void Start()
    {
        controller = GetComponent<CharacterController>();
        LockCursor();
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        Mouse mouse = Mouse.current;

        if (keyboard == null || mouse == null)
        {
            currentPlatform = null;
            return;
        }

        if (keyboard.escapeKey.wasPressedThisFrame)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        if (Cursor.lockState != CursorLockMode.Locked)
        {
            currentPlatform = null;

            if (mouse.leftButton.wasPressedThisFrame)
                LockCursor();

            return;
        }

        Look(mouse);
        Move(keyboard);
    }

    private void Look(Mouse mouse)
    {
        Vector2 mouseDelta = mouse.delta.ReadValue();

        transform.Rotate(
            Vector3.up * mouseDelta.x * mouseSensitivity
        );

        cameraPitch -= mouseDelta.y * mouseSensitivity;
        cameraPitch = Mathf.Clamp(cameraPitch, -85f, 85f);

        playerCamera.localRotation =
            Quaternion.Euler(cameraPitch, 0f, 0f);
    }

    private void Move(Keyboard keyboard)
    {
        float deltaTime = Time.deltaTime;

        Vector3 platformMovement = Vector3.zero;

        if (currentPlatform != null)
        {
            platformMovement =
                currentPlatform.position - lastPlatformPosition;
        }

        wallCooldown = Mathf.Max(0f, wallCooldown - deltaTime);

        bool grounded = controller.isGrounded;

        if (grounded)
        {
            lastJumpedWall = null;
            lastRunWall = null;
            wallRunTime = 0f;
            wallCooldown = 0f;
            wallJumpInProgress = false;
            wallJumpVelocity = Vector3.zero;

            if (verticalSpeed < 0f)
                verticalSpeed = -2f;
        }

        float horizontal = 0f;
        float forward = 0f;

        if (keyboard.aKey.isPressed) horizontal -= 1f;
        if (keyboard.dKey.isPressed) horizontal += 1f;
        if (keyboard.sKey.isPressed) forward -= 1f;
        if (keyboard.wKey.isPressed) forward += 1f;

        Vector3 direction =
            transform.right * horizontal +
            transform.forward * forward;

        direction = Vector3.ClampMagnitude(direction, 1f);

        Vector3 horizontalVelocity = direction * moveSpeed;

        if (grounded && keyboard.spaceKey.wasPressedThisFrame)
        {
            verticalSpeed =
                Mathf.Sqrt(jumpHeight * -2f * gravity);
        }

        bool wallNearby =
            TryFindWall(keyboard, out RaycastHit wallHit);

        Vector3 wallDirection = Vector3.zero;

        if (wallNearby)
        {
            wallDirection = Vector3.ProjectOnPlane(
                transform.forward,
                wallHit.normal
            );

            wallDirection.y = 0f;
        }

        bool canWallRun =
            !grounded &&
            keyboard.wKey.isPressed &&
            wallNearby &&
            wallDirection.sqrMagnitude > 0.1f &&
            wallCooldown <= 0f;

        if (canWallRun)
        {
            // A different wall gives a fresh wall-running allowance.
            if (lastRunWall != wallHit.collider)
            {
                lastRunWall = wallHit.collider;
                wallRunTime = 0f;
            }

            canWallRun = wallRunTime < maxWallRunTime;
        }

        if (canWallRun)
        {
            wallRunTime += deltaTime;

            // Landing on a new wall ends the previous jump momentum.
            wallJumpInProgress = false;
            wallJumpVelocity = Vector3.zero;

            Vector3 alongWall =
                wallDirection.normalized * wallRunSpeed;

            horizontalVelocity =
                alongWall - wallHit.normal * 2f;

            verticalSpeed = -wallSlideSpeed;

            if (keyboard.spaceKey.wasPressedThisFrame)
            {
                lastJumpedWall = wallHit.collider;

                verticalSpeed =
                    Mathf.Sqrt(wallJumpHeight * -2f * gravity);

                // Preserve forward speed while pushing away.
                wallJumpVelocity =
                    alongWall + wallHit.normal * wallJumpPush;

                wallJumpInProgress = true;
                wallCooldown = wallJumpCooldown;

                horizontalVelocity = wallJumpVelocity;
            }
        }
        else
        {
            verticalSpeed += gravity * deltaTime;

            if (wallJumpInProgress)
            {
                // Allow gentle steering without immediately
                // cancelling the sideways wall-jump momentum.
                wallJumpVelocity = Vector3.MoveTowards(
                    wallJumpVelocity,
                    direction * moveSpeed,
                    wallJumpAirControl * deltaTime
                );

                horizontalVelocity = wallJumpVelocity;
            }
        }

        Vector3 velocity = horizontalVelocity;
        velocity.y = verticalSpeed;

        currentPlatform = null;

        CollisionFlags collisions = controller.Move(
            velocity * deltaTime + platformMovement
        );

        if ((collisions & CollisionFlags.Above) != 0 &&
            verticalSpeed > 0f)
        {
            verticalSpeed = 0f;
        }

        if (currentPlatform != null)
            lastPlatformPosition = currentPlatform.position;
    }

    private bool TryFindWall(
        Keyboard keyboard,
        out RaycastHit wallHit)
    {
        Vector3 origin =
            transform.TransformPoint(controller.center);

        bool foundRight = Physics.Raycast(
            origin,
            transform.right,
            out RaycastHit rightHit,
            wallCheckDistance,
            wallRunLayers,
            QueryTriggerInteraction.Ignore
        );

        bool foundLeft = Physics.Raycast(
            origin,
            -transform.right,
            out RaycastHit leftHit,
            wallCheckDistance,
            wallRunLayers,
            QueryTriggerInteraction.Ignore
        );

        // Hold D for a wall on the right.
        foundRight =
            foundRight &&
            keyboard.dKey.isPressed &&
            Mathf.Abs(rightHit.normal.y) < 0.2f &&
            rightHit.collider != lastJumpedWall;

        // Hold A for a wall on the left.
        foundLeft =
            foundLeft &&
            keyboard.aKey.isPressed &&
            Mathf.Abs(leftHit.normal.y) < 0.2f &&
            leftHit.collider != lastJumpedWall;

        if (foundRight &&
            (!foundLeft || rightHit.distance <= leftHit.distance))
        {
            wallHit = rightHit;
            return true;
        }

        if (foundLeft)
        {
            wallHit = leftHit;
            return true;
        }

        wallHit = default;
        return false;
    }

    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (hit.normal.y < 0.5f || verticalSpeed > 0f)
            return;

        MovingPlatform platform =
            hit.collider.GetComponentInParent<MovingPlatform>();

        if (platform != null)
            currentPlatform = platform.transform;
    }

    private void LockCursor()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void OnDisable()
    {
        currentPlatform = null;
        wallJumpInProgress = false;
        wallJumpVelocity = Vector3.zero;
        lastJumpedWall = null;
        lastRunWall = null;
        wallRunTime = 0f;
        wallCooldown = 0f;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}