using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    [SerializeField] private Transform playerCamera;
    [SerializeField] private float moveSpeed = 4f;
    [SerializeField] private float mouseSensitivity = 0.1f;
    [SerializeField] private float jumpHeight = 1f;
    [SerializeField] private float gravity = -20f;

    private CharacterController controller;
    private float verticalSpeed;
    private float cameraPitch;

    private Transform currentPlatform;
    private Vector3 lastPlatformPosition;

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

        // Click inside the Game view to capture the mouse again.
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
        // Follow the platform we stood on during the previous frame.
        Vector3 platformMovement = Vector3.zero;

        if (currentPlatform != null)
        {
            platformMovement =
                currentPlatform.position - lastPlatformPosition;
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

        if (controller.isGrounded && verticalSpeed < 0f)
            verticalSpeed = -2f;

        if (controller.isGrounded &&
            keyboard.spaceKey.wasPressedThisFrame)
        {
            verticalSpeed =
                Mathf.Sqrt(jumpHeight * -2f * gravity);
        }

        verticalSpeed += gravity * Time.deltaTime;

        Vector3 velocity = direction * moveSpeed;
        velocity.y = verticalSpeed;

        // Contact during Move will identify the platform beneath us.
        currentPlatform = null;

        controller.Move(
            velocity * Time.deltaTime + platformMovement
        );

        if (currentPlatform != null)
            lastPlatformPosition = currentPlatform.position;
    }

    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        // Only follow platforms underneath us while descending
        // or standing still vertically.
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
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}