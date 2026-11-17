using UnityEngine;

public class PuzzleDoor : MonoBehaviour
{
    [SerializeField] private PressurePlate pressurePlate;
    [SerializeField] private float openHeight = 3.2f;
    [SerializeField] private float moveSpeed = 2f;

    private Vector3 closedPosition;
    private Vector3 openPosition;

    private void Start()
    {
        closedPosition = transform.position;
        openPosition = closedPosition + Vector3.up * openHeight;
    }

    private void Update()
    {
        if (pressurePlate == null)
            return;

        Vector3 targetPosition = pressurePlate.IsActivated
            ? openPosition
            : closedPosition;

        transform.position = Vector3.MoveTowards(
            transform.position,
            targetPosition,
            moveSpeed * Time.deltaTime
        );
    }
}