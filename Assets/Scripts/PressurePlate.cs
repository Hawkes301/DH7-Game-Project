using System.Collections.Generic;
using UnityEngine;

public class PressurePlate : MonoBehaviour
{
    [SerializeField] private bool isActivated;

    private readonly HashSet<Collider> objectsOnPlate =
        new HashSet<Collider>();

    public bool IsActivated => isActivated;

    private void OnTriggerEnter(Collider other)
    {
        Rigidbody body = other.attachedRigidbody;

        if (body == null || !body.CompareTag("Pickable"))
            return;

        objectsOnPlate.Add(other);
        UpdatePlate();
    }

    private void OnTriggerExit(Collider other)
    {
        if (objectsOnPlate.Remove(other))
            UpdatePlate();
    }

    private void UpdatePlate()
    {
        bool newState = objectsOnPlate.Count > 0;

        if (newState == isActivated)
            return;

        isActivated = newState;

        Debug.Log(
            isActivated
                ? "Pressure plate activated"
                : "Pressure plate deactivated",
            this
        );
    }

    private void OnDisable()
    {
        objectsOnPlate.Clear();
        isActivated = false;
    }
}