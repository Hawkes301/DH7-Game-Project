using UnityEngine;

public class PressurePlateVisual : MonoBehaviour
{
    [SerializeField] private PressurePlate pressurePlate;
    [SerializeField] private Transform plateVisual;
    [SerializeField] private float pressDepth = 0.25f;
    [SerializeField] private float moveSpeed = 2f;

    private Vector3 restingPosition;

    private void Start()
    {
        if (plateVisual != null)
            restingPosition = plateVisual.localPosition;
    }

    private void Update()
    {
        if (pressurePlate == null || plateVisual == null)
            return;

        Vector3 target = restingPosition;

        if (pressurePlate.IsActivated)
            target += Vector3.down * pressDepth;

        plateVisual.localPosition = Vector3.MoveTowards(
            plateVisual.localPosition,
            target,
            moveSpeed * Time.deltaTime
        );
    }
}