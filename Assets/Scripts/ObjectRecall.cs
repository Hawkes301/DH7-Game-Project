using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class ObjectRecall : MonoBehaviour
{
    [SerializeField] private float fallLimit = -5f;

    private Rigidbody body;
    private Vector3 startingPosition;
    private Quaternion startingRotation;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();

        startingPosition = body.position;
        startingRotation = body.rotation;
    }

    private void FixedUpdate()
    {
        if (body.position.y < fallLimit)
            Recall();
    }

    public void Recall()
    {
        // Stop the object from continuing its fall.
        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;

        // Return it to its original position and rotation.
        body.position = startingPosition;
        body.rotation = startingRotation;

        body.WakeUp();
    }
}