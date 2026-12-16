using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class JumpPad : MonoBehaviour
{
    [SerializeField] private float forwardSpeed = 12f;
    [SerializeField] private float upwardSpeed = 8f;

    public Vector3 GetLaunchVelocity()
    {
        Vector3 direction = Vector3.ProjectOnPlane(
            transform.forward,
            Vector3.up
        ).normalized;

        return direction * forwardSpeed +
               Vector3.up * upwardSpeed;
    }
}