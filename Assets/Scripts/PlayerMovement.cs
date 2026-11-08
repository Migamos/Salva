
using UnityEngine;
using System;

public class PlayerMovement : MonoBehaviour
{
    public float moveSpeed = 3f;

    private Vector3 targetPosition;
    private Action onArrival;
    private bool isMoving;
    private Collider2D movementCollider;

    private void Start()
    {
        targetPosition = transform.position;
        movementCollider = GetComponentInChildren<Collider2D>();
    }

    private void Update()
    {
        if (!isMoving)
            return;

        transform.position = Vector3.MoveTowards(
            transform.position,
            targetPosition,
            moveSpeed * Time.deltaTime
        );

        if (Vector3.Distance(transform.position, targetPosition) < 0.01f)
        {
            transform.position = targetPosition;
            CompleteMove();
        }
    }

    public void MoveTo(Vector3 position, Action arrivalAction = null)
    {
        targetPosition = new Vector3(
            position.x,
            position.y,
            transform.position.z
        );

        onArrival = arrivalAction;
        isMoving = true;
    }

    public void MoveToContact(Collider2D targetCollider, Action contactAction = null)
    {
        if (movementCollider == null)
            movementCollider = GetComponentInChildren<Collider2D>();

        if (movementCollider == null || targetCollider == null)
        {
            Debug.LogError("Player and target need Collider2D components to move to contact.", this);
            return;
        }

        if (Physics2D.Distance(movementCollider, targetCollider).distance <= 0f)
        {
            targetPosition = transform.position;
            onArrival = contactAction;
            isMoving = false;
            CompleteMove();
            return;
        }

        Vector2 playerCenter = movementCollider.bounds.center;
        Vector2 targetPoint = targetCollider.ClosestPoint(playerCenter);
        Vector2 direction = (playerCenter - targetPoint).normalized;
        Vector3 playerExtents = movementCollider.bounds.extents;
        float contactDistance =
            Mathf.Abs(direction.x) * playerExtents.x +
            Mathf.Abs(direction.y) * playerExtents.y;
        Vector2 contactCenter = targetPoint + direction * contactDistance;

        targetPosition = transform.position + (Vector3)(contactCenter - playerCenter);
        onArrival = contactAction;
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
