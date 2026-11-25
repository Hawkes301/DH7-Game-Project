using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class CubeTransportPlatform : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform startPoint;
    [SerializeField] private Transform endPoint;
    [SerializeField] private BoxCollider transportSurface;

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 2f;
    [SerializeField] private float cubeSettleTime = 0.75f;

    [Header("Tipping")]
    [SerializeField] private float tipAngle = 50f;
    [SerializeField] private float tipDuration = 2f;
    [SerializeField] private float unloadingTime = 3f;

    private Rigidbody body;
    private Quaternion levelRotation;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
        body.interpolation = RigidbodyInterpolation.Interpolate;
    }

    private IEnumerator Start()
    {
        if (startPoint == null ||
            endPoint == null ||
            transportSurface == null)
        {
            Debug.LogError(
                "Assign Start Point, End Point and Transport Surface.",
                this
            );

            yield break;
        }

        levelRotation = body.rotation;
        body.position = startPoint.position;

        // Lower the +X edge to unload the cube.
        Quaternion tippedRotation =
            Quaternion.AngleAxis(tipAngle, Vector3.back) *
            levelRotation;

        while (true)
        {
            // Only depart with a released cube and no player aboard.
            yield return WaitForCube();

            yield return MoveTo(endPoint.position);

            // Let the cube settle before tipping.
            yield return new WaitForSeconds(1f);

            yield return RotateTo(tippedRotation);

            yield return new WaitForSeconds(unloadingTime);

            yield return RotateTo(levelRotation);

            yield return MoveTo(startPoint.position);
        }
    }

    private IEnumerator WaitForCube()
    {
        float settledTime = 0f;
        float requiredTime = Mathf.Max(0.1f, cubeSettleTime);

        while (settledTime < requiredTime)
        {
            yield return new WaitForFixedUpdate();

            if (HasReleasedCube() && !IsPlayerAbove())
                settledTime += Time.fixedDeltaTime;
            else
                settledTime = 0f;
        }
    }

    private IEnumerator MoveTo(Vector3 destination)
    {
        Vector3 origin = body.position;

        float duration = Mathf.Max(
            1f,
            Vector3.Distance(origin, destination) /
            Mathf.Max(0.1f, moveSpeed)
        );

        float elapsed = 0f;

        while (elapsed < duration)
        {
            yield return new WaitForFixedUpdate();

            // Pause if the player jumps onto the transport.
            if (IsPlayerAbove())
                continue;

            elapsed += Time.fixedDeltaTime;

            float progress = Mathf.Clamp01(elapsed / duration);
            progress = Mathf.SmoothStep(0f, 1f, progress);

            body.MovePosition(
                Vector3.Lerp(origin, destination, progress)
            );
        }
    }

    private IEnumerator RotateTo(Quaternion destination)
    {
        Quaternion origin = body.rotation;
        float duration = Mathf.Max(0.1f, tipDuration);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            yield return new WaitForFixedUpdate();

            // Pause tipping if the player is aboard.
            if (IsPlayerAbove())
                continue;

            elapsed += Time.fixedDeltaTime;

            float progress = Mathf.Clamp01(elapsed / duration);
            progress = Mathf.SmoothStep(0f, 1f, progress);

            body.MoveRotation(
                Quaternion.Slerp(origin, destination, progress)
            );
        }
    }

    private Collider[] GetObjectsAboveSurface(float height)
    {
        Transform surface = transportSurface.transform;
        Vector3 scale = surface.lossyScale;

        Vector3 localTop =
            transportSurface.center +
            Vector3.up * transportSurface.size.y * 0.5f;

        Vector3 worldTop = surface.TransformPoint(localTop);

        Vector3 centre =
            worldTop + surface.up * (height * 0.5f);

        Vector3 halfSize = new Vector3(
            transportSurface.size.x *
                Mathf.Abs(scale.x) * 0.5f,

            height * 0.5f,

            transportSurface.size.z *
                Mathf.Abs(scale.z) * 0.5f
        );

        return Physics.OverlapBox(
            centre,
            halfSize,
            surface.rotation,
            ~0,
            QueryTriggerInteraction.Ignore
        );
    }

    private bool IsPlayerAbove()
    {
        foreach (Collider other in GetObjectsAboveSurface(3f))
        {
            if (other.GetComponentInParent<CharacterController>() != null)
                return true;
        }

        return false;
    }

    private bool HasReleasedCube()
    {
        foreach (Collider other in GetObjectsAboveSurface(0.35f))
        {
            Rigidbody cube = other.attachedRigidbody;

            if (cube != null &&
                cube != body &&
                cube.CompareTag("Pickable") &&
                !cube.isKinematic &&
                cube.useGravity)
            {
                return true;
            }
        }

        return false;
    }
}