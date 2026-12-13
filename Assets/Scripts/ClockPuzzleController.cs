using UnityEngine;

public class ClockPuzzleController : MonoBehaviour, IRoomStateParticipant
{
    private struct RoomState
    {
        public bool isUnlocked;
        public bool isSolved;
    }

    private static ClockPuzzleController openPuzzle;

    [SerializeField] private ClockPointer hourPointer;
    [SerializeField] private ClockPointer minutePointer;
    [SerializeField] private GameObject openClock;
    [SerializeField] private GameObject closedClock;
    [SerializeField] private GameObject puzzlePanel;
    [SerializeField] private RectTransform clockWindow;

    [Header("Audio")]
    [SerializeField] private AudioClip openSound;
    [SerializeField, Range(0f, 1f)] private float openVolume = 1f;
    [SerializeField] private AudioClip rotationSound;
    [SerializeField, Range(0f, 1f)] private float rotationVolume = 1f;
    [SerializeField] private AudioClip solvedSound;
    [SerializeField, Range(0f, 1f)] private float solvedVolume = 1f;

    private const float RotationSoundGraceTime = 0.1f;
    private const float RotationThresholdDegrees = 0.05f;

    private bool isUnlocked;
    private bool isSolved;
    private bool isOpen;
    private AudioSource rotationAudioSource;
    private float lastHourAngle;
    private float lastMinuteAngle;
    private float lastRotationTime = float.NegativeInfinity;

    public static bool HandlePuzzleClick(Vector2 screenPosition, bool clickedInventorySlot)
    {
        if (openPuzzle == null || !openPuzzle.isOpen)
            return false;

        if (clickedInventorySlot)
            return true;

        if (openPuzzle.clockWindow == null)
        {
            Debug.LogError("The clock puzzle window is not assigned.", openPuzzle);
            openPuzzle.ClosePuzzle();
        }
        else if (!RectTransformUtility.RectangleContainsScreenPoint(
                     openPuzzle.clockWindow,
                     screenPosition,
                     openPuzzle.GetPuzzleCamera()))
            openPuzzle.ClosePuzzle();

        return true;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOpenPuzzle()
    {
        openPuzzle = null;
    }

    private void Awake()
    {
        if (hourPointer == null || minutePointer == null)
            Debug.LogError("Assign both clock pointers.", this);

        if (openClock == null || closedClock == null)
            Debug.LogError("Assign the open and closed clock objects.", this);

        if (puzzlePanel == null || clockWindow == null)
            Debug.LogError("Assign the clock puzzle panel and its window.", this);

        if (puzzlePanel != null)
            puzzlePanel.SetActive(false);

        if (rotationSound != null)
        {
            rotationAudioSource = gameObject.AddComponent<AudioSource>();
            rotationAudioSource.clip = rotationSound;
            rotationAudioSource.playOnAwake = false;
            rotationAudioSource.loop = true;
            rotationAudioSource.volume = rotationVolume;
            rotationAudioSource.spatialBlend = 0f;
        }
    }

    private void Update()
    {
        UpdateRotationSound();

        if (!isOpen || isSolved || hourPointer == null || minutePointer == null ||
            openClock == null || closedClock == null ||
            hourPointer.IsDragging || minutePointer.IsDragging)
            return;

        if (hourPointer.IsCorrectlyPositioned && minutePointer.IsCorrectlyPositioned)
            CompletePuzzle();
    }

    private void UpdateRotationSound()
    {
        if (rotationAudioSource == null)
            return;

        if (!isOpen || isSolved || hourPointer == null || minutePointer == null)
        {
            StopRotationSound();
            return;
        }

        float hourAngle = hourPointer.transform.localEulerAngles.z;
        float minuteAngle = minutePointer.transform.localEulerAngles.z;
        if (Mathf.Abs(Mathf.DeltaAngle(lastHourAngle, hourAngle)) > RotationThresholdDegrees ||
            Mathf.Abs(Mathf.DeltaAngle(lastMinuteAngle, minuteAngle)) > RotationThresholdDegrees)
            lastRotationTime = Time.unscaledTime;

        lastHourAngle = hourAngle;
        lastMinuteAngle = minuteAngle;

        bool rotating = Time.unscaledTime - lastRotationTime < RotationSoundGraceTime;
        if (rotating && !rotationAudioSource.isPlaying)
            rotationAudioSource.Play();
        else if (!rotating && rotationAudioSource.isPlaying)
            rotationAudioSource.Stop();
    }

    private void StopRotationSound()
    {
        if (rotationAudioSource != null && rotationAudioSource.isPlaying)
            rotationAudioSource.Stop();
    }

    private static void PlaySound(AudioClip clip, float volume)
    {
        if (clip == null)
            return;

        Camera cam = Camera.main;
        Vector3 position = cam != null ? cam.transform.position : Vector3.zero;
        AudioSource.PlayClipAtPoint(clip, position, volume);
    }

    public object CaptureRoomState()
    {
        return new RoomState
        {
            isUnlocked = isUnlocked,
            isSolved = isSolved
        };
    }

    public void RestoreRoomState(object state)
    {
        if (!(state is RoomState savedState))
            return;

        isUnlocked = savedState.isUnlocked;
        isSolved = savedState.isSolved;
        ClosePuzzle();
        UpdateClockObjects();
    }

    public void UnlockClock()
    {
        isUnlocked = true;
    }

    public bool TryOpenPuzzle()
    {
        if (!isUnlocked || isSolved || puzzlePanel == null)
            return false;

        puzzlePanel.SetActive(true);
        isOpen = true;
        openPuzzle = this;

        if (hourPointer != null)
            lastHourAngle = hourPointer.transform.localEulerAngles.z;
        if (minutePointer != null)
            lastMinuteAngle = minutePointer.transform.localEulerAngles.z;
        lastRotationTime = float.NegativeInfinity;

        PlaySound(openSound, openVolume);
        return true;
    }

    private void CompletePuzzle()
    {
        isSolved = true;
        UpdateClockObjects();
        ClosePuzzle();
        PlaySound(solvedSound, solvedVolume);
    }

    private void ClosePuzzle()
    {
        isOpen = false;
        if (openPuzzle == this)
            openPuzzle = null;

        StopRotationSound();

        if (puzzlePanel != null)
            puzzlePanel.SetActive(false);
    }

    private Camera GetPuzzleCamera()
    {
        Canvas canvas = puzzlePanel != null ? puzzlePanel.GetComponent<Canvas>() : null;
        return canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? canvas.worldCamera
            : null;
    }

    private void UpdateClockObjects()
    {
        if (openClock != null)
            openClock.SetActive(isSolved);

        if (closedClock != null)
            closedClock.SetActive(!isSolved);
    }

    private void OnDestroy()
    {
        if (openPuzzle == this)
            openPuzzle = null;
    }
}