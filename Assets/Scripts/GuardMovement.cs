using UnityEngine;
using System.Collections;

public class GuardMovement : MonoBehaviour, IRoomStateParticipant
{
    private struct RoomState
    {
        public Vector2 targetPosition;
        public bool isMoving;
        public bool markChandelierReachedOnArrival;
    }

    [SerializeField] private Transform destination;
    [SerializeField, Min(0.01f)] private float moveSpeed = 2f;

    private Vector2 targetPosition;
    private bool isMoving;
    private bool markChandelierReachedOnArrival;

    public void MoveToDestination()
    {
        if (destination == null)
        {
            Debug.LogError("Assign a destination for the guard to move to.", this);
            return;
        }

        SpriteRenderer spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (spriteRenderer == null)
        {
            Debug.LogError("The guard needs a child SpriteRenderer to align its bottom to the destination.", this);
            return;
        }

        Vector2 bottomCenterOffset = new Vector2(
            spriteRenderer.bounds.center.x - transform.position.x,
            spriteRenderer.bounds.min.y - transform.position.y);
        targetPosition = (Vector2)destination.position - bottomCenterOffset;
        isMoving = true;
    }

    public void ShowGameOverOneSecondAfterArrival()
    {
        if (!isMoving)
        {
            Debug.LogError("The guard must be moving before scheduling the game-over screen.", this);
            return;
        }

        StartCoroutine(ShowGameOverAfterArrival());
    }

    public void MarkChandelierArrivalOnArrival()
    {
        if (!isMoving)
        {
            Debug.LogError("The guard must be moving before marking its chandelier arrival.", this);
            return;
        }

        markChandelierReachedOnArrival = true;
    }

    private IEnumerator ShowGameOverAfterArrival()
    {
        yield return new WaitUntil(() => !isMoving);
        yield return new WaitForSeconds(1f);
        GameOverController.ShowGameOver();
    }

    private void Update()
    {
        if (!isMoving)
            return;

        Vector2 nextPosition = Vector2.MoveTowards(
            transform.position,
            targetPosition,
            moveSpeed * Time.deltaTime);
        transform.position = new Vector3(
            nextPosition.x,
            nextPosition.y,
            transform.position.z);

        if ((nextPosition - targetPosition).sqrMagnitude <= 0.0001f)
        {
            transform.position = new Vector3(
                targetPosition.x,
                targetPosition.y,
                transform.position.z);
            isMoving = false;

            if (markChandelierReachedOnArrival)
            {
                markChandelierReachedOnArrival = false;
                GameManager.MarkGuardReachedChandelier();
            }
        }
    }

    public object CaptureRoomState()
    {
        return new RoomState
        {
            targetPosition = targetPosition,
            isMoving = isMoving,
            markChandelierReachedOnArrival = markChandelierReachedOnArrival
        };
    }

    public void RestoreRoomState(object state)
    {
        if (!(state is RoomState savedState))
            return;

        targetPosition = savedState.targetPosition;
        isMoving = savedState.isMoving;
        markChandelierReachedOnArrival = savedState.markChandelierReachedOnArrival;
    }
}
