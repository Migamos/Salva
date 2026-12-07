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

    private bool isUnlocked;
    private bool isSolved;
    private bool isOpen;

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
    }

    private void Update()
    {
        if (!isOpen || isSolved || hourPointer == null || minutePointer == null ||
            openClock == null || closedClock == null ||
            hourPointer.IsDragging || minutePointer.IsDragging)
            return;

        if (hourPointer.IsCorrectlyPositioned && minutePointer.IsCorrectlyPositioned)
            CompletePuzzle();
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
        return true;
    }

    private void CompletePuzzle()
    {
        isSolved = true;
        UpdateClockObjects();
        ClosePuzzle();
    }

    private void ClosePuzzle()
    {
        isOpen = false;
        if (openPuzzle == this)
            openPuzzle = null;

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
