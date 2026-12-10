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
    [SerializeField] private Animator animator;
    [SerializeField] private AudioClip walkingSound;
    [SerializeField, Range(0f, 1f)] private float walkingVolume = 1f;

    private Vector2 targetPosition;
    private bool isMoving;
    private bool markChandelierReachedOnArrival;
    private AudioSource walkingAudioSource;

    private void Awake()
    {
        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        if (walkingSound == null)
        {
            Debug.LogError("Assign the guard walking AudioClip.", this);
            return;
        }

        walkingAudioSource = GetComponent<AudioSource>();
        if (walkingAudioSource == null)
            walkingAudioSource = gameObject.AddComponent<AudioSource>();

        walkingAudioSource.clip = walkingSound;
        walkingAudioSource.playOnAwake = false;
        walkingAudioSource.loop = true;
        walkingAudioSource.volume = walkingVolume;
        walkingAudioSource.spatialBlend = 0f;
    }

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
        SetWalking(true);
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
            SetWalking(false);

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
        SetWalking(isMoving);
    }

    private void SetWalking(bool walking)
    {
        if (animator != null)
            animator.SetBool("IsWalking", walking);

        if (walkingAudioSource == null)
            return;

        if (walking)
        {
            if (!walkingAudioSource.isPlaying)
                walkingAudioSource.Play();
        }
        else if (walkingAudioSource.isPlaying)
        {
            walkingAudioSource.Stop();
        }
    }
}
