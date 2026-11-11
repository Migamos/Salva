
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

    private Vector3 targetPosition;
    private Action onArrival;
    private bool isMoving;

    public Collider2D InteractionCollider => interactionCollider;

    private void Awake()
    {
        if (interactionCollider == null)
            interactionCollider = GetComponent<Collider2D>();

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

        if (walkableArea != null)
        {
            if (movementCollider == null)
            {
                isMoving = false;
                onArrival = null;
                return;
            }

            if (!IsInsideWalkableArea(nextPosition))
            {
                nextPosition = GetFurthestWalkablePosition(currentPosition, nextPosition);
                if ((nextPosition - currentPosition).sqrMagnitude <= 0.000001f)
                {
                    isMoving = false;
                    onArrival = null;
                    return;
                }
            }
        }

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
        Vector3 movementColliderOffset = movementCollider != null
            ? movementCollider.bounds.center - transform.position
            : Vector3.zero;
        Vector3 playerTargetPosition = position - movementColliderOffset;

        targetPosition = new Vector3(
            playerTargetPosition.x,
            playerTargetPosition.y,
            transform.position.z
        );
        targetPosition = ConstrainTargetToWalkableArea(targetPosition);

        onArrival = arrivalAction;
        isMoving = true;
    }

    public void Stop()
    {
        targetPosition = transform.position;
        onArrival = null;
        isMoving = false;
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
        onArrival = (targetPosition - contactPosition).sqrMagnitude <= 0.0001f
            ? contactAction
            : null;
        isMoving = true;
    }

    private void CompleteMove()
    {
        isMoving = false;

        Action callback = onArrival;
        onArrival = null;
        callback?.Invoke();
    }
}
