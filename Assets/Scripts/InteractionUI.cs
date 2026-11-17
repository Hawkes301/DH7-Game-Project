using TMPro;
using UnityEngine;

public class InteractionUI : MonoBehaviour
{
    [SerializeField] private Transform playerCamera;
    [SerializeField] private PlayerInteraction playerInteraction;
    [SerializeField] private TMP_Text promptText;
    [SerializeField] private float interactionDistance = 3f;

    private void Update()
    {
        if (promptText == null)
            return;

        promptText.text = "";

        if (playerCamera == null || playerInteraction == null)
            return;

        if (Cursor.lockState != CursorLockMode.Locked)
            return;

        if (playerInteraction.IsHoldingObject)
        {
            promptText.text = "Press E to drop";
            return;
        }

        bool hitSomething = Physics.Raycast(
            playerCamera.position,
            playerCamera.forward,
            out RaycastHit hit,
            interactionDistance,
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore
        );

        if (!hitSomething)
            return;

        Rigidbody body = hit.rigidbody;

        if (body != null &&
            !body.isKinematic &&
            body.CompareTag("Pickable"))
        {
            promptText.text = "Press E to pick up";
        }
    }
}