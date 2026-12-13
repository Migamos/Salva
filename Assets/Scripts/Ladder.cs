using UnityEngine;
using System.Collections;

[RequireComponent(typeof(BoxCollider2D))]
public class Ladder : MonoBehaviour
{
    [SerializeField] private Transform lowerLandingPoint;
    [SerializeField] private Transform upperLandingPoint;
    [SerializeField, Min(0.1f)] private float lowerExitClickHalfWidth = 0.8f;
    [SerializeField] private float leftStopPositionX = -4.75f;
    [SerializeField] private float startingStopPositionX = -1f;
    [SerializeField] private float correctStopPositionX = 7.54f;
    [SerializeField, Min(0.1f)] private float slideSpeed = 5f;
    [SerializeField] private GameObject leftArrow;
    [SerializeField] private GameObject rightArrow;
    [SerializeField] private PlayerMovement player;
    [SerializeField, Min(0f)] private float maxSlideDistance = 1.5f;

    [Header("Audio")]
    [SerializeField] private AudioClip slideSound;
    [SerializeField, Range(0f, 1f)] private float slideSoundVolume = 1f;
    [SerializeField] private AudioSource slideAudioSource; // optional, created automatically if empty

    private enum ClimbState
    {
        NotUsing,
        Entering,
        Climbing,
        Exiting
    }

    private BoxCollider2D ladderCollider;
    private BoxCollider2D leftArrowCollider;
    private BoxCollider2D rightArrowCollider;
    private ClimbState climbState;
    private bool mustLeaveAfterExit;
    private PlayerMovement activePlayer;
    private int currentStopIndex = 1;
    private bool isSliding;
    private bool isLockedInCorrectPosition;

    private Camera cam;
    private SpriteRenderer[] leftArrowRenderers;
    private SpriteRenderer[] rightArrowRenderers;
    private bool arrowsVisible = true;

    public bool IsInUse => climbState != ClimbState.NotUsing;

    private void Awake()
    {
        ladderCollider = GetComponent<BoxCollider2D>();
        if (!(leftStopPositionX < startingStopPositionX &&
              startingStopPositionX < correctStopPositionX))
        {
            Debug.LogError(
                "Ladder stops must be ordered left, start, then correct right.",
                this);
            enabled = false;
            return;
        }

        if (leftArrow == null || rightArrow == null)
        {
            Debug.LogError("Assign both ladder slide arrow objects.", this);
            enabled = false;
            return;
        }

        leftArrowCollider = leftArrow.GetComponent<BoxCollider2D>();
        rightArrowCollider = rightArrow.GetComponent<BoxCollider2D>();
        if (leftArrowCollider == null || rightArrowCollider == null)
        {
            Debug.LogError("Both ladder slide arrows need a BoxCollider2D.", this);
            enabled = false;
            return;
        }

        if (!leftArrow.transform.IsChildOf(transform) ||
            !rightArrow.transform.IsChildOf(transform))
        {
            Debug.LogError("Both ladder slide arrows must be children of the ladder.", this);
            enabled = false;
            return;
        }

        if (player == null)
            player = FindObjectOfType<PlayerMovement>();

        if (player == null)
            Debug.LogError("Assign the player so the ladder can check how close they are.", this);

        SetupSlideAudio();

        cam = Camera.main;
        leftArrowRenderers = leftArrow.GetComponentsInChildren<SpriteRenderer>(true);
        rightArrowRenderers = rightArrow.GetComponentsInChildren<SpriteRenderer>(true);

        SetHorizontalPosition(startingStopPositionX);
        SetArrowsVisible(false);
    }

    private void SetupSlideAudio()
    {
        if (slideAudioSource == null)
            slideAudioSource = gameObject.AddComponent<AudioSource>();

        slideAudioSource.playOnAwake = false;
        slideAudioSource.loop = true;
        slideAudioSource.clip = slideSound;
        slideAudioSource.volume = slideSoundVolume;
    }

    private void StartSlideSound()
    {
        if (slideAudioSource == null || slideSound == null)
            return;

        slideAudioSource.clip = slideSound;
        slideAudioSource.volume = slideSoundVolume;
        slideAudioSource.loop = true;
        slideAudioSource.Play();
    }

    private void StopSlideSound()
    {
        if (slideAudioSource != null && slideAudioSource.isPlaying)
            slideAudioSource.Stop();
    }

    private void OnDisable()
    {
        StopSlideSound();
    }

    private void LateUpdate()
    {
        if (IsInUse && activePlayer != null)
            activePlayer.FaceRight();
    }

    private void Update()
    {
        if (leftArrow == null || rightArrow == null || cam == null)
            return;

        bool interactionBlocked =
            GameOverController.IsGameOver || OpenCloseToggle.IsWorldInteractionBlocked;
        bool showArrows =
            IsPointerOverLadderOrArrows() &&
            !interactionBlocked &&
            !isLockedInCorrectPosition &&
            IsPlayerCloseEnoughToSlide();

        SetArrowsVisible(showArrows);
    }

    private bool IsPointerOverLadderOrArrows()
    {
        Vector2 world = cam.ScreenToWorldPoint(Input.mousePosition);
        return ladderCollider.OverlapPoint(world) ||
               leftArrowCollider.OverlapPoint(world) ||
               rightArrowCollider.OverlapPoint(world);
    }

    private bool IsPlayerCloseEnoughToSlide()
    {
        if (player == null || player.InteractionCollider == null)
            return false;

        ColliderDistance2D distance =
            Physics2D.Distance(player.InteractionCollider, ladderCollider);
        return distance.isValid && distance.distance <= maxSlideDistance;
    }

    private void SetArrowsVisible(bool visible)
    {
        if (arrowsVisible == visible)
            return;

        arrowsVisible = visible;
        foreach (SpriteRenderer r in leftArrowRenderers)
            r.enabled = visible;
        foreach (SpriteRenderer r in rightArrowRenderers)
            r.enabled = visible;
    }

    public bool TryHandleSlideArrowClick(Collider2D clickedCollider)
    {
        if (!arrowsVisible || !IsPlayerCloseEnoughToSlide())
            return false;

        if (clickedCollider == leftArrowCollider)
        {
            SlideOnePosition(-1);
            return true;
        }

        if (clickedCollider == rightArrowCollider)
        {
            SlideOnePosition(1);
            return true;
        }

        return false;
    }

    public void Enter(PlayerMovement player)
    {
        if (!isLockedInCorrectPosition)
            return;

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

    private void SlideOnePosition(int direction)
    {
        if (isSliding || isLockedInCorrectPosition || IsInUse)
            return;

        int targetStopIndex = Mathf.Clamp(currentStopIndex + direction, 0, 2);
        if (targetStopIndex == currentStopIndex)
            return;

        currentStopIndex = targetStopIndex;
        float targetX = GetStopPositionX(currentStopIndex);
        StartCoroutine(SlideToPosition(targetX));
    }

    private IEnumerator SlideToPosition(float targetX)
    {
        isSliding = true;
        StartSlideSound();
        while (Mathf.Abs(transform.position.x - targetX) > 0.001f)
        {
            Vector3 nextPosition = transform.position;
            nextPosition.x = Mathf.MoveTowards(
                nextPosition.x,
                targetX,
                slideSpeed * Time.deltaTime);
            transform.position = nextPosition;
            yield return null;
        }

        SetHorizontalPosition(targetX);
        isSliding = false;
        StopSlideSound();
        isLockedInCorrectPosition = currentStopIndex == 2;
    }

    private float GetStopPositionX(int stopIndex)
    {
        switch (stopIndex)
        {
            case 0:
                return leftStopPositionX;
            case 1:
                return startingStopPositionX;
            case 2:
                return correctStopPositionX;
            default:
                Debug.LogError($"Invalid ladder stop index '{stopIndex}'.", this);
                return transform.position.x;
        }
    }

    private void SetHorizontalPosition(float positionX)
    {
        Vector3 position = transform.position;
        position.x = positionX;
        transform.position = position;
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