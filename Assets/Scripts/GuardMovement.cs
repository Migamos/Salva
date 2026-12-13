using UnityEngine;
using System.Collections;

public class GuardMovement : MonoBehaviour, IRoomStateParticipant
{
    private const int GuardAnimationFrameCount = 28;
    private const string NormalFramePrefix = "soldado_NORMAL_walk_";
    private const string AffectedFramePrefix = "soldado_walk_";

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
    [SerializeField] private AudioClip angrySound;
    [SerializeField, Range(0f, 1f)] private float angryVolume = 1f;
    [SerializeField] private Sprite[] normalGuardSprites;
    [SerializeField] private Sprite[] affectedGuardSprites;
    [SerializeField] private string unlockBookEntryID;

    private Vector2 targetPosition;
    private bool isMoving;
    private bool isWaitingForAngrySound;
    private bool markChandelierReachedOnArrival;
    private SpriteRenderer guardSpriteRenderer;
    private bool hasLoggedMissingGuardFrame;
    private AudioSource walkingAudioSource;
    private AudioSource angryAudioSource;

    private void Awake()
    {
        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        guardSpriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (guardSpriteRenderer == null)
            Debug.LogError("The guard needs a child SpriteRenderer.", this);

        ValidateGuardSprites(normalGuardSprites, "normal");
        ValidateGuardSprites(affectedGuardSprites, "affected");

        if (walkingSound == null)
        {
            Debug.LogError("Assign the guard walking AudioClip.", this);
        }
        else
        {
            walkingAudioSource = GetComponent<AudioSource>();
            if (walkingAudioSource == null)
                walkingAudioSource = gameObject.AddComponent<AudioSource>();

            walkingAudioSource.clip = walkingSound;
            walkingAudioSource.playOnAwake = false;
            walkingAudioSource.loop = true;
            walkingAudioSource.volume = walkingVolume;
            walkingAudioSource.spatialBlend = 0f;
        }

        if (angrySound != null)
        {
            angryAudioSource = gameObject.AddComponent<AudioSource>();
            angryAudioSource.playOnAwake = false;
            angryAudioSource.loop = false;
            angryAudioSource.clip = angrySound;
            angryAudioSource.volume = angryVolume;
            angryAudioSource.spatialBlend = 0f;
        }
    }

    private void LateUpdate()
    {
        if (guardSpriteRenderer == null ||
            guardSpriteRenderer.sprite == null ||
            normalGuardSprites == null ||
            affectedGuardSprites == null)
            return;

        string animatedSpriteName = guardSpriteRenderer.sprite.name;
        int framePrefixLength;
        if (animatedSpriteName.StartsWith(
                AffectedFramePrefix,
                System.StringComparison.Ordinal))
            framePrefixLength = AffectedFramePrefix.Length;
        else if (animatedSpriteName.StartsWith(
                     NormalFramePrefix,
                     System.StringComparison.Ordinal))
            framePrefixLength = NormalFramePrefix.Length;
        else
            return;

        if (!int.TryParse(
                animatedSpriteName.Substring(framePrefixLength),
                out int frameIndex))
            return;

        Sprite[] desiredSprites = GameManager.GuardReceivedItem
            ? affectedGuardSprites
            : normalGuardSprites;
        if (frameIndex < 0 ||
            frameIndex >= desiredSprites.Length ||
            desiredSprites[frameIndex] == null)
        {
            if (!hasLoggedMissingGuardFrame)
            {
                Debug.LogError(
                    $"No guard sprite is assigned for animation frame {frameIndex}.",
                    this);
                hasLoggedMissingGuardFrame = true;
            }
            return;
        }

        if (guardSpriteRenderer.sprite != desiredSprites[frameIndex])
            guardSpriteRenderer.sprite = desiredSprites[frameIndex];
    }

    private void ValidateGuardSprites(Sprite[] sprites, string variantName)
    {
        if (sprites == null || sprites.Length < GuardAnimationFrameCount)
        {
            Debug.LogError(
                $"Assign all {GuardAnimationFrameCount} {variantName} guard animation sprites.",
                this);
            return;
        }

        for (int i = 0; i < GuardAnimationFrameCount; i++)
        {
            if (sprites[i] == null)
                Debug.LogError($"The {variantName} guard animation sprite {i} is not assigned.", this);
        }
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
        BookController.Unlock(unlockBookEntryID);

        if (angrySound == null)
        {
            SetWalking(true);
            return;
        }

        isWaitingForAngrySound = true;
        if (!PlayAngrySound())
        {
            isWaitingForAngrySound = false;
            SetWalking(true);
            return;
        }

        StartCoroutine(BeginWalkingAfterAngrySound());
    }

    private IEnumerator BeginWalkingAfterAngrySound()
    {
        yield return new WaitWhile(() => angryAudioSource.isPlaying);
        isWaitingForAngrySound = false;

        if (isMoving)
            SetWalking(true);
    }

    private bool PlayAngrySound()
    {
        if (angrySound.loadState == AudioDataLoadState.Unloaded &&
            !angrySound.LoadAudioData())
        {
            Debug.LogError($"Could not load the angry sound '{angrySound.name}'.", this);
            return false;
        }

        if (angrySound.loadState != AudioDataLoadState.Loaded)
        {
            Debug.LogWarning(
                $"Angry sound '{angrySound.name}' is not loaded yet " +
                $"(state: {angrySound.loadState}).",
                this);
            return false;
        }

        angryAudioSource.Play();
        if (angryAudioSource.isPlaying)
        {
            Debug.Log($"Angry sound '{angrySound.name}' is playing.", this);
            return true;
        }

        Debug.LogWarning($"Angry sound '{angrySound.name}' did not start playing.", this);
        return false;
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
        if (!isMoving || isWaitingForAngrySound)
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
        isWaitingForAngrySound = false;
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