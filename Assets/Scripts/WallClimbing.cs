using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class WallClimbing : MonoBehaviour
{
    [Header("Climbing Section")]
    [SerializeField] private Collider climbWall;
    [SerializeField] private Transform climbExit;
    [SerializeField] private LayerMask climbableLayers;

    [Header("Climbing")]
    [SerializeField] private float checkDistance = 1f;
    [SerializeField] private float climbSpeed = 2.5f;
    [SerializeField] private float maxClimbTime = 8f;

    [Header("Pull Up")]
    [SerializeField] private float pullUpSpeed = 3f;
    [SerializeField] private float pullUpStartDistance = 1f;
    [SerializeField] private float pullBackDistance = 0.6f;
    [SerializeField] private float topClearance = 0.15f;
    [SerializeField] private float pullUpTimeout = 6f;

    [Header("Jump Away")]
    [SerializeField] private float jumpAwaySpeed = 5f;
    [SerializeField] private float jumpUpSpeed = 6f;

    private enum ClimbState
    {
        None,
        Climbing,
        BackingAway,
        Lifting,
        MovingAcross,
        Settling
    }

    private CharacterController controller;
    private ClimbState state;

    private Vector3 wallNormal;
    private Vector3 targetFeet;
    private Vector3 exitFeet;

    private float climbTime;
    private float pullUpTime;
    private float cooldown;
    private float lostContactTime;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
    }

    public bool TryMove(
        Keyboard keyboard,
        float deltaTime,
        out Vector3 jumpVelocity)
    {
        jumpVelocity = Vector3.zero;
        cooldown = Mathf.Max(0f, cooldown - deltaTime);

        if (climbWall == null || climbExit == null)
        {
            if (state != ClimbState.None)
                StopClimbing();

            return false;
        }

        if (state == ClimbState.None)
        {
            if (controller.isGrounded)
                climbTime = 0f;

            if (controller.isGrounded ||
                cooldown > 0f ||
                !keyboard.wKey.isPressed ||
                climbTime >= maxClimbTime)
            {
                return false;
            }

            Vector3 origin =
                transform.TransformPoint(controller.center);

            bool foundWall = Physics.Raycast(
                origin,
                transform.forward,
                out RaycastHit hit,
                checkDistance,
                climbableLayers,
                QueryTriggerInteraction.Ignore
            );

            if (!foundWall ||
                hit.collider != climbWall ||
                Mathf.Abs(hit.normal.y) > 0.2f ||
                Vector3.Dot(transform.forward, -hit.normal) < 0.5f)
            {
                return false;
            }

            wallNormal = hit.normal;
            state = ClimbState.Climbing;
            lostContactTime = 0f;
        }

        if (keyboard.spaceKey.wasPressedThisFrame)
        {
            jumpVelocity =
                wallNormal * jumpAwaySpeed +
                Vector3.up * jumpUpSpeed;

            StopClimbing();
            return false;
        }

        if (!keyboard.wKey.isPressed)
        {
            StopClimbing();
            return false;
        }

        if (state != ClimbState.Climbing)
            return MovePullUp(deltaTime);

        Vector3 feet = FeetPosition();

        // Begin the pull-up before the lower ray loses the wall.
        float heightRemaining = climbExit.position.y - feet.y;

        if (heightRemaining <= pullUpStartDistance)
        {
            exitFeet = climbExit.position;

            if (!ExitIsClear(exitFeet))
            {
                StopClimbing(
                    "ClimbExit is obstructed. Move it farther " +
                    "onto the platform and check headroom."
                );

                return false;
            }

            pullUpTime = 0f;

            // Back away slightly to clear a small overhanging lip.
            targetFeet =
                feet + wallNormal * pullBackDistance;

            state = ClimbState.BackingAway;
            return true;
        }

        climbTime += deltaTime;

        if (climbTime >= maxClimbTime)
        {
            StopClimbing("Maximum climbing time reached.");
            return false;
        }

        Vector3 lowerOrigin = feet + Vector3.up * 0.2f;

        bool touchingWall = Physics.Raycast(
            lowerOrigin,
            -wallNormal,
            out RaycastHit lowerHit,
            checkDistance,
            climbableLayers,
            QueryTriggerInteraction.Ignore
        );

        if (touchingWall && lowerHit.collider == climbWall)
            lostContactTime = 0f;
        else
            lostContactTime += deltaTime;

        if (lostContactTime > 0.2f)
        {
            StopClimbing(
                "Lost the climbing wall before reaching " +
                "the pull-up area."
            );

            return false;
        }

        controller.Move(
            (Vector3.up * climbSpeed - wallNormal * 0.5f) *
            deltaTime
        );

        return true;
    }

    private bool MovePullUp(float deltaTime)
    {
        pullUpTime += deltaTime;

        if (pullUpTime > pullUpTimeout)
        {
            StopClimbing(
                "Pull-up blocked or too far away. Check the " +
                "platform edge and ClimbExit position."
            );

            return false;
        }

        Vector3 feet = FeetPosition();

        Vector3 nextFeet = Vector3.MoveTowards(
            feet,
            targetFeet,
            pullUpSpeed * deltaTime
        );

        // Move through the controller so solid objects still block us.
        controller.Move(nextFeet - feet);

        if (Vector3.Distance(
                FeetPosition(),
                targetFeet) > 0.04f)
        {
            return true;
        }

        switch (state)
        {
            case ClimbState.BackingAway:
                targetFeet = FeetPosition();
                targetFeet.y = Mathf.Max(
                    targetFeet.y,
                    exitFeet.y + topClearance
                );

                state = ClimbState.Lifting;
                break;

            case ClimbState.Lifting:
                targetFeet = exitFeet;
                targetFeet.y = FeetPosition().y;

                state = ClimbState.MovingAcross;
                break;

            case ClimbState.MovingAcross:
                targetFeet = exitFeet;
                state = ClimbState.Settling;
                break;

            case ClimbState.Settling:
                StopClimbing();
                break;
        }

        return true;
    }

    private Vector3 FeetPosition()
    {
        return transform.TransformPoint(
            controller.center -
            Vector3.up * controller.height * 0.5f
        );
    }

    private bool ExitIsClear(Vector3 feet)
    {
        float radius = Mathf.Max(
            0.05f,
            controller.radius - controller.skinWidth
        );

        Vector3 bottom =
            feet + Vector3.up * radius;

        Vector3 top =
            feet + Vector3.up *
            (controller.height - radius);

        Collider[] overlaps = Physics.OverlapCapsule(
            bottom,
            top,
            radius,
            ~0,
            QueryTriggerInteraction.Ignore
        );

        foreach (Collider other in overlaps)
        {
            if (other == controller ||
                other.transform.IsChildOf(transform))
            {
                continue;
            }

            return false;
        }

        return true;
    }

    private void StopClimbing(string reason = null)
    {
        state = ClimbState.None;
        cooldown = 0.4f;
        lostContactTime = 0f;

        if (!string.IsNullOrEmpty(reason))
            Debug.LogWarning(reason, this);
    }

    private void OnDisable()
    {
        StopClimbing();
        climbTime = 0f;
    }
}