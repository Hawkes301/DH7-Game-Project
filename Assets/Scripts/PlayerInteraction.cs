using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInteraction : MonoBehaviour
{
    [SerializeField] private Transform playerCamera;
    [SerializeField] private Transform holdPoint;
    [SerializeField] private float pickupDistance = 3f;
    [SerializeField] private float followStrength = 10f;
    [SerializeField] private float maxCarrySpeed = 10f;

    private Rigidbody heldObject;
    public bool IsHoldingObject => heldObject != null;
    private bool originalGravity;
    private RigidbodyConstraints originalConstraints;

    private void Update()
    {
        if (Keyboard.current == null)
            return;

        if (Cursor.lockState != CursorLockMode.Locked)
            return;

        if (Keyboard.current.eKey.wasPressedThisFrame)
        {
            if (heldObject == null)
                TryPickup();
            else
                DropObject();
        }
    }

    private void TryPickup()
    {
        bool hitSomething = Physics.Raycast(
            playerCamera.position,
            playerCamera.forward,
            out RaycastHit hit,
            pickupDistance,
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore
        );

        if (!hitSomething)
            return;

        Rigidbody body = hit.rigidbody;

        if (body == null || body.isKinematic)
            return;

        if (!body.CompareTag("Pickable"))
            return;

        heldObject = body;
        originalGravity = body.useGravity;
        originalConstraints = body.constraints;

        body.useGravity = false;
        body.constraints = RigidbodyConstraints.FreezeRotation;
        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
    }

    private void FixedUpdate()
    {
        if (heldObject == null)
            return;

        float distance = Vector3.Distance(
            playerCamera.position,
            heldObject.position
        );

        if (distance > pickupDistance + 1f)
        {
            DropObject();
            return;
        }

        Vector3 offset = holdPoint.position - heldObject.position;

        heldObject.linearVelocity = Vector3.ClampMagnitude(
            offset * followStrength,
            maxCarrySpeed
        );
    }

    private void DropObject()
    {
        if (heldObject == null)
            return;

        heldObject.useGravity = originalGravity;
        heldObject.constraints = originalConstraints;
        heldObject.linearVelocity = Vector3.zero;
        heldObject.angularVelocity = Vector3.zero;

        heldObject = null;
    }

    private void OnDisable()
    {
        DropObject();
    }

    public void ReleaseHeldObject()
    {
        DropObject();
    }
}