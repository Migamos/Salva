
using UnityEngine;
using System;

public class PlayerMovement : MonoBehaviour
{
    public float moveSpeed = 3f;
    [SerializeField, Range(0f, 1f)]
    private float contactDistanceMultiplier = 0.9f;
    [SerializeField] private PolygonCollider2D walkableArea;
    [SerializeField] private Collider2D movementCollider;
    [SerializeField] private Collider2D interactionCollider;
    [SerializeField] private SpriteRenderer playerSpriteRenderer;
    [SerializeField] private Animator animator;

    private Vector3 targetPosition;
    private Action onArrival;
    private bool isMoving;
    private bool ignoreWalkableAreaForCurrentMove;

    public Collider2D InteractionCollider => interactionCollider;
    public Vector3 MovementColliderPosition =>
        movementCollider != null ? movementCollider.bounds.center : transform.position;

    public bool IsWalkableMovementPosition(Vector3 position)
    {
        if (walkableArea == null || movementCollider == null)
            return true;

        Vector3 movementColliderOffset = movementCollider.bounds.center - transform.position;
        return IsInsideWalkableArea(position - movementColliderOffset);
    }

    private void Awake()
    {
        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        if (interactionCollider == null)
            interactionCollider = GetComponent<Collider2D>();

        if (playerSpriteRenderer == null)
        {
            SpriteRenderer[] spriteRenderers = GetComponentsInChildren<SpriteRenderer>();
            foreach (SpriteRenderer candidate in spriteRenderers)
            {
                if (candidate.enabled)
                {
                    playerSpriteRenderer = candidate;
                    break;
                }
            }
        }

        if (playerSpriteRenderer == null)
            Debug.LogError("Assign an enabled player SpriteRenderer to face movement direction.", this);

        if (walkableArea != null && movementCollider == null)
            Debug.LogError("Assign a movement Collider2D for the walkable-area check.", this);

        targetPosition = transform.position;
    }

    private void Update()
    {
        if (!isMoving)
            return;

        Vector3 currentPosition = transform.position;
        Vector3 nextPosition = Vector3.MoveTowards(
            currentPosition,
            targetPosition,
            moveSpeed * Time.deltaTime
        );

        if (!ignoreWalkableAreaForCurrentMove && walkableArea != null)
        {
            if (movementCollider == null)
            {
                isMoving = false;
                onArrival = null;
                ignoreWalkableAreaForCurrentMove = false;
                SetWalking(false);
                return;
            }

            if (!IsInsideWalkableArea(nextPosition))
            {
                nextPosition = GetFurthestWalkablePosition(currentPosition, nextPosition);
                if ((nextPosition - currentPosition).sqrMagnitude <= 0.000001f)
                {
                    isMoving = false;
                    onArrival = null;
                    ignoreWalkableAreaForCurrentMove = false;
                    SetWalking(false);
                    return;
                }
            }
        }

        UpdateFacingDirection(nextPosition.x - currentPosition.x);
        transform.position = nextPosition;

        if (Vector3.Distance(transform.position, targetPosition) < 0.01f)
        {
            transform.position = targetPosition;
            CompleteMove();
        }
    }

    private Vector3 ConstrainTargetToWalkableArea(Vector3 destination)
    {
        if (walkableArea == null || movementCollider == null ||
            IsInsideWalkableArea(destination) ||
            !IsInsideWalkableArea(transform.position))
            return destination;

        return GetFurthestWalkablePosition(transform.position, destination);
    }

    private void UpdateFacingDirection(float horizontalMovement)
    {
        if (playerSpriteRenderer != null && Mathf.Abs(horizontalMovement) > 0.0001f)
            playerSpriteRenderer.flipX = horizontalMovement < 0f;
    }

    public void FaceRight()
    {
        if (playerSpriteRenderer != null)
            playerSpriteRenderer.flipX = false;
    }

    private Vector3 GetFurthestWalkablePosition(Vector3 start, Vector3 end)
    {
        float validFraction = 0f;
        float invalidFraction = 1f;
        for (int i = 0; i < 20; i++)
        {
            float testFraction = (validFraction + invalidFraction) * 0.5f;
            Vector3 candidate = Vector3.Lerp(start, end, testFraction);
            if (IsInsideWalkableArea(candidate))
                validFraction = testFraction;
            else
                invalidFraction = testFraction;
        }

        return Vector3.Lerp(start, end, validFraction);
    }

    public void MoveTo(Vector3 position, Action arrivalAction = null)
    {
        SetMovementTarget(position, arrivalAction, false);
    }

    public void MoveToLadderPoint(Vector3 position, Action arrivalAction = null)
    {
        SetMovementTarget(position, arrivalAction, true);
    }

    public void TeleportTo(Vector3 position)
    {
        Vector3 movementColliderOffset = movementCollider != null
            ? movementCollider.bounds.center - transform.position
            : Vector3.zero;
        Stop();
        transform.position = new Vector3(
            position.x - movementColliderOffset.x,
            position.y - movementColliderOffset.y,
            transform.position.z);
        targetPosition = transform.position;
    }

    private void SetMovementTarget(
        Vector3 position,
        Action arrivalAction,
        bool ignoreWalkableArea)
    {
        Vector3 movementColliderOffset = movementCollider != null
            ? movementCollider.bounds.center - transform.position
            : Vector3.zero;
        Vector3 playerTargetPosition = position - movementColliderOffset;

        targetPosition = new Vector3(
            playerTargetPosition.x,
            playerTargetPosition.y,
            transform.position.z
        );
        if (!ignoreWalkableArea)
            targetPosition = ConstrainTargetToWalkableArea(targetPosition);

        onArrival = arrivalAction;
        ignoreWalkableAreaForCurrentMove = ignoreWalkableArea;
        isMoving = true;
        SetWalking(true);
    }

    public void Stop()
    {
        targetPosition = transform.position;
        onArrival = null;
        isMoving = false;
        ignoreWalkableAreaForCurrentMove = false;
        SetWalking(false);
    }

    private bool IsInsideWalkableArea(Vector3 playerPosition)
    {
        Vector2 movementOffset = playerPosition - transform.position;
        Bounds bounds = movementCollider.bounds;
        Vector2 center = (Vector2)bounds.center + movementOffset;
        Vector2 extents = bounds.extents;

        return IsPointInsideWalkableArea(center) &&
               IsPointInsideWalkableArea(center + new Vector2(extents.x, extents.y)) &&
               IsPointInsideWalkableArea(center + new Vector2(extents.x, -extents.y)) &&
               IsPointInsideWalkableArea(center + new Vector2(-extents.x, extents.y)) &&
               IsPointInsideWalkableArea(center + new Vector2(-extents.x, -extents.y));
    }

    private bool IsPointInsideWalkableArea(Vector2 point)
    {
        return walkableArea.OverlapPoint(point);
    }

    public void MoveToContact(Collider2D targetCollider, Action contactAction = null)
    {
        if (interactionCollider == null || targetCollider == null)
        {
            Debug.LogError("Player and target need interaction Collider2D components to move to contact.", this);
            return;
        }

        if (Physics2D.Distance(interactionCollider, targetCollider).distance <= 0f)
        {
            targetPosition = transform.position;
            onArrival = contactAction;
            isMoving = false;
            SetWalking(false);
            CompleteMove();
            return;
        }

        Vector2 playerCenter = interactionCollider.bounds.center;
        Vector2 targetPoint = targetCollider.ClosestPoint(playerCenter);
        Vector2 direction = (playerCenter - targetPoint).normalized;
        Vector3 playerExtents = interactionCollider.bounds.extents;
        float contactDistance =
            Mathf.Abs(direction.x) * playerExtents.x +
            Mathf.Abs(direction.y) * playerExtents.y;
        contactDistance *= contactDistanceMultiplier;
        Vector2 contactCenter = targetPoint + direction * contactDistance;

        Vector3 contactPosition =
            transform.position + (Vector3)(contactCenter - playerCenter);
        targetPosition = ConstrainTargetToWalkableArea(contactPosition);
        if (contactAction == null)
        {
            onArrival = null;
        }
        else
        {
            onArrival = () =>
            {
                if (targetCollider == null || !targetCollider.enabled)
                {
                    Debug.LogWarning("The target collider was disabled before contact.", this);
                    return;
                }

                float actualDistance =
                    Physics2D.Distance(interactionCollider, targetCollider).distance;
                if (actualDistance > 0f)
                {
                    Debug.LogWarning(
                        $"Could not reach '{targetCollider.name}'; walkable-area distance is " +
                        $"{actualDistance:F2}.",
                        this);
                    return;
                }

                Debug.Log($"Reached contact with '{targetCollider.name}'.", this);
                contactAction();
            };
        }

        isMoving = true;
        SetWalking(true);
    }

    private void CompleteMove()
    {
        isMoving = false;
        ignoreWalkableAreaForCurrentMove = false;
        SetWalking(false);

        Action callback = onArrival;
        onArrival = null;
        callback?.Invoke();
    }

    private void SetWalking(bool walking)
    {
        if (animator != null)
            animator.SetBool("IsWalking", walking);
    }
}
