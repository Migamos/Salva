using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public class Ladder : MonoBehaviour
{
    [SerializeField] private Transform lowerLandingPoint;
    [SerializeField] private Transform upperLandingPoint;
    [SerializeField, Min(0.1f)] private float lowerExitClickHalfWidth = 0.8f;

    private enum ClimbState
    {
        NotUsing,
        Entering,
        Climbing,
        Exiting
    }

    private BoxCollider2D ladderCollider;
    private ClimbState climbState;
    private bool mustLeaveAfterExit;
    private PlayerMovement activePlayer;

    public bool IsInUse => climbState != ClimbState.NotUsing;

    private void Awake()
    {
        ladderCollider = GetComponent<BoxCollider2D>();
    }

    private void LateUpdate()
    {
        if (IsInUse && activePlayer != null)
            activePlayer.FaceRight();
    }

    public void Enter(PlayerMovement player)
    {
        if (climbState != ClimbState.NotUsing)
            return;

        if (!ValidateSetup(player))
            return;

        if (mustLeaveAfterExit)
        {
            if (IsWithinLadderPath(player.MovementColliderPosition))
                return;

            mustLeaveAfterExit = false;
        }

        if (upperLandingPoint.position.y <= lowerLandingPoint.position.y)
        {
            Debug.LogError("The upper ladder point must be above the lower point.", this);
            return;
        }

        activePlayer = player;
        player.FaceRight();
        climbState = ClimbState.Entering;
        player.MoveToContact(ladderCollider, () =>
        {
            if (climbState != ClimbState.Entering)
                return;

            player.TeleportTo(lowerLandingPoint.position);
            climbState = ClimbState.Climbing;
        });
    }

    public void HandleClick(PlayerMovement player, Vector2 clickPosition)
    {
        if (!ValidateSetup(player))
            return;

        if (climbState == ClimbState.Entering)
        {
            if (!IsWithinLadderPath(clickPosition))
            {
                climbState = ClimbState.NotUsing;
                player.MoveTo(clickPosition);
            }

            return;
        }

        if (climbState == ClimbState.Exiting)
            return;

        bool isAtBottom = Vector2.Distance(
            player.MovementColliderPosition,
            lowerLandingPoint.position) <= 0.05f;
        if (climbState == ClimbState.Climbing &&
            isAtBottom &&
            IsLowerEndClick(clickPosition) &&
            player.IsWalkableMovementPosition(clickPosition))
        {
            ExitAtBottom(player, clickPosition);
            return;
        }

        if (clickPosition.y > player.MovementColliderPosition.y ||
            IsWithinLadderPath(clickPosition))
        {
            float targetY = Mathf.Clamp(
                clickPosition.y,
                lowerLandingPoint.position.y,
                upperLandingPoint.position.y);
            float climbFraction = Mathf.InverseLerp(
                lowerLandingPoint.position.y,
                upperLandingPoint.position.y,
                targetY);
            Vector3 climbPosition = Vector3.Lerp(
                lowerLandingPoint.position,
                upperLandingPoint.position,
                climbFraction);
            player.MoveToLadderPoint(climbPosition);
            return;
        }

        ExitToBottom(player);
    }

    private bool IsLowerEndClick(Vector2 clickPosition)
    {
        return clickPosition.y < lowerLandingPoint.position.y &&
               Mathf.Abs(clickPosition.x - lowerLandingPoint.position.x) <= lowerExitClickHalfWidth;
    }

    private bool IsWithinLadderPath(Vector2 position)
    {
        float halfWidth = Mathf.Min(ladderCollider.bounds.extents.x, 0.25f);
        float lowerY = Mathf.Min(lowerLandingPoint.position.y, upperLandingPoint.position.y);
        float upperY = Mathf.Max(lowerLandingPoint.position.y, upperLandingPoint.position.y);

        return Mathf.Abs(position.x - ladderCollider.bounds.center.x) <= halfWidth &&
               position.y >= lowerY &&
               position.y <= upperY;
    }

    public void StopUsing()
    {
        climbState = ClimbState.NotUsing;
    }

    private void ExitToBottom(PlayerMovement player)
    {
        climbState = ClimbState.Exiting;
        player.MoveToLadderPoint(lowerLandingPoint.position, () =>
        {
            if (climbState == ClimbState.Exiting)
                climbState = ClimbState.Climbing;
        });
    }

    private void ExitAtBottom(PlayerMovement player, Vector2 exitPosition)
    {
        climbState = ClimbState.Exiting;
        player.MoveToLadderPoint(exitPosition, () =>
        {
            if (climbState == ClimbState.Exiting)
            {
                climbState = ClimbState.NotUsing;
                mustLeaveAfterExit = true;
            }
        });
    }

    private bool ValidateSetup(PlayerMovement player)
    {
        if (player == null)
        {
            Debug.LogError("A player is required to use the ladder.", this);
            return false;
        }

        if (lowerLandingPoint == null || upperLandingPoint == null)
        {
            Debug.LogError("Assign both ladder landing points.", this);
            return false;
        }

        if (player.InteractionCollider == null)
        {
            Debug.LogError("The player needs an interaction collider to reach the ladder.", this);
            return false;
        }

        if (ladderCollider == null)
        {
            Debug.LogError("The ladder needs a BoxCollider2D for click detection.", this);
            return false;
        }

        return true;
    }
}
