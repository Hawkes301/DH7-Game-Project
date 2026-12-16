using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class MovingPlatform : MonoBehaviour
{
    [SerializeField] private Transform startPoint;
    [SerializeField] private Transform endPoint;
    [SerializeField] private float speed = 1.5f;

    private Rigidbody body;
    private bool movingToEnd = true;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
    }

    private void FixedUpdate()
    {
        if (startPoint == null || endPoint == null)
            return;

        Vector3 target = movingToEnd
            ? endPoint.position
            : startPoint.position;

        Vector3 nextPosition = Vector3.MoveTowards(
            body.position,
            target,
            speed * Time.fixedDeltaTime
        );

        body.MovePosition(nextPosition);

        if (Vector3.Distance(nextPosition, target) < 0.001f)
            movingToEnd = !movingToEnd;
    }
}