using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

public class BookPuzzleController : MonoBehaviour, IRoomStateParticipant
{
    private static BookPuzzleController openPuzzle;

    [Serializable]
    private sealed class BookSpriteEntry
    {
        public string itemID;
        public Sprite puzzleSprite;
    }

    [Serializable]
    private sealed class BookData
    {
        public string itemID;
        public Sprite puzzleSprite;
        public string itemName;
        public int sourceInstanceID;
    }

    [Serializable]
    private struct RoomState
    {
        public BookData[] books;
    }

    [SerializeField] private GameManager gameManager;
    [SerializeField] private Button[] bookSlots = new Button[3];
    [SerializeField] private Image[] bookSlotImages = new Image[3];
    [SerializeField] private SpriteRenderer[] clockBookSlotRenderers = new SpriteRenderer[3];
    [SerializeField] private BookSpriteEntry[] bookSprites;
    [SerializeField] private string bookIDSuffix = "book";
    [SerializeField] private NextRoom nextRoomDoor;

    [Header("Audio")]
    [SerializeField] private AudioClip bookPlaceSound;
    [SerializeField] private AudioClip bookSwapSound; // optional, falls back to bookPlaceSound
    [SerializeField, Range(0f, 1f)] private float soundVolume = 1f;
    [SerializeField] private AudioSource audioSource; // optional, see PlaySound

    private BookData[] booksInSlots;
    private UnityAction[] slotClickHandlers;
    private int selectedPlacedSlot = -1;
    private bool isOpen;
    private bool isInitialized;
    private bool initializationFailed;

    public bool HasCorrectBookOrder
    {
        get
        {
            return EnsureInitialized() &&
                booksInSlots[0] != null &&
                booksInSlots[1] != null &&
                booksInSlots[2] != null &&
                string.Equals(booksInSlots[0].itemID, "redbook", StringComparison.OrdinalIgnoreCase) &&
                string.Equals(booksInSlots[1].itemID, "bluebook", StringComparison.OrdinalIgnoreCase) &&
                string.Equals(booksInSlots[2].itemID, "yellowbook", StringComparison.OrdinalIgnoreCase);
        }
    }

    public static bool IsPuzzleOpen => openPuzzle != null && openPuzzle.isOpen;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOpenPuzzle()
    {
        openPuzzle = null;
    }

    private void Awake()
    {
        EnsureInitialized();
    }

    private void Start()
    {
        CompletePuzzleIfSolved();
    }

    private bool EnsureInitialized()
    {
        if (isInitialized)
            return true;

        if (initializationFailed)
            return false;

        if (gameManager == null)
            gameManager = FindObjectOfType<GameManager>();

        if (gameManager == null)
        {
            return FailInitialization("Assign the GameManager for the book puzzle.", this);
        }

        if (bookSlots == null || bookSlots.Length != 3 ||
            bookSlotImages == null || bookSlotImages.Length != bookSlots.Length ||
            clockBookSlotRenderers == null ||
            clockBookSlotRenderers.Length != bookSlots.Length)
        {
            return FailInitialization(
                "Assign exactly three book slots, overlay images, and clock book renderers.",
                this);
        }

        booksInSlots = new BookData[bookSlots.Length];
        slotClickHandlers = new UnityAction[bookSlots.Length];

        for (int i = 0; i < bookSlots.Length; i++)
        {
            if (bookSlots[i] == null || bookSlotImages[i] == null ||
                clockBookSlotRenderers[i] == null)
            {
                return FailInitialization(
                    $"A book slot reference at index {i} is not assigned.",
                    this);
            }

            if (!bookSlotImages[i].transform.IsChildOf(bookSlots[i].transform))
            {
                return FailInitialization(
                    $"The overlay image for slot {i} must be a child of its button.",
                    bookSlotImages[i]);
            }

            bookSlotImages[i].raycastTarget = false;
            if (bookSlotImages[i].sprite != null)
            {
                string itemID = GetItemID(bookSlotImages[i].sprite);
                if (itemID == null)
                {
                    return FailInitialization(
                        $"The pre-attached book image for slot {i} has no matching book mapping.",
                        bookSlotImages[i]);
                }

                booksInSlots[i] = new BookData
                {
                    itemID = itemID,
                    puzzleSprite = bookSlotImages[i].sprite
                };
            }

            UpdateBookImage(i);

            int slotIndex = i;
            slotClickHandlers[i] = () => HandleSlotClick(slotIndex);
            bookSlots[i].onClick.AddListener(slotClickHandlers[i]);
        }

        isInitialized = true;
        return true;
    }

    private bool FailInitialization(string message, UnityEngine.Object context)
    {
        initializationFailed = true;
        Debug.LogError(message, context);
        enabled = false;
        return false;
    }

    public object CaptureRoomState()
    {
        if (!EnsureInitialized())
            throw new InvalidOperationException(
                "BookPuzzleController could not initialize before capturing room state.");

        var savedBooks = new BookData[booksInSlots.Length];
        for (int i = 0; i < booksInSlots.Length; i++)
            savedBooks[i] = CopyItem(booksInSlots[i]);

        return new RoomState { books = savedBooks };
    }

    public void OpenPuzzle()
    {
        if (GameOverController.IsGameOver ||
            !EnsureInitialized() ||
            HasCorrectBookOrder)
            return;

        if (!gameObject.activeSelf)
            gameObject.SetActive(true);

        if (!enabled)
            return;

        isOpen = true;
        openPuzzle = this;
        transform.localScale = Vector3.one;
    }

    public void ClosePuzzle()
    {
        isOpen = false;
        if (openPuzzle == this)
            openPuzzle = null;

        transform.localScale = Vector3.zero;
        SetSelectedPlacedSlot(-1);
        gameObject.SetActive(false);
    }

    public static bool HandlePuzzleClick(Vector2 screenPosition, bool clickedInventorySlot)
    {
        if (openPuzzle == null || !openPuzzle.isOpen)
            return false;

        if (clickedInventorySlot)
            return true;

        if (openPuzzle.bookSlots != null)
        {
            Camera eventCamera = openPuzzle.GetPuzzleCamera();
            foreach (Button bookSlot in openPuzzle.bookSlots)
            {
                if (bookSlot != null &&
                    RectTransformUtility.RectangleContainsScreenPoint(
                        (RectTransform)bookSlot.transform,
                        screenPosition,
                        eventCamera))
                    return true;
            }
        }

        openPuzzle.ClosePuzzle();
        return true;
    }

    private Camera GetPuzzleCamera()
    {
        Canvas canvas = GetComponent<Canvas>();
        return canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? canvas.worldCamera
            : null;
    }

    public void RestoreRoomState(object state)
    {
        if (!EnsureInitialized())
            throw new InvalidOperationException(
                "BookPuzzleController could not initialize before restoring room state.");

        if (!(state is RoomState savedState) ||
            savedState.books == null ||
            savedState.books.Length != bookSlots.Length)
            return;

        for (int i = 0; i < booksInSlots.Length; i++)
        {
            booksInSlots[i] = CopyItem(savedState.books[i]);
            UpdateBookImage(i);
        }

        SetSelectedPlacedSlot(-1);
        CompletePuzzleIfSolved();
    }

    private void HandleSlotClick(int slotIndex)
    {
        if (GameOverController.IsGameOver)
            return;

        if (gameManager.selectedCanvasSlotID >= 0)
        {
            PlaceSelectedInventoryBook(slotIndex);
            return;
        }

        if (selectedPlacedSlot < 0)
        {
            if (!IsSlotEmpty(slotIndex))
                SetSelectedPlacedSlot(slotIndex);
            return;
        }

        if (selectedPlacedSlot == slotIndex)
        {
            SetSelectedPlacedSlot(-1);
            return;
        }

        if (IsSlotEmpty(selectedPlacedSlot) || booksInSlots[selectedPlacedSlot] == null ||
            IsSlotEmpty(slotIndex) != (booksInSlots[slotIndex] == null))
        {
            Debug.LogError("Book slot image and saved contents are out of sync.", this);
            SetSelectedPlacedSlot(-1);
            return;
        }

        BookData swappedBook = booksInSlots[slotIndex];
        booksInSlots[slotIndex] = booksInSlots[selectedPlacedSlot];
        booksInSlots[selectedPlacedSlot] = swappedBook;

        int previousSelectedSlot = selectedPlacedSlot;
        SetSelectedPlacedSlot(-1);
        UpdateBookImage(previousSelectedSlot);
        UpdateBookImage(slotIndex);
        PlaySound(bookSwapSound != null ? bookSwapSound : bookPlaceSound);
        CompletePuzzleIfSolved();
    }

    private void PlaceSelectedInventoryBook(int slotIndex)
    {
        int selectedInventorySlot = gameManager.selectedCanvasSlotID;
        if (selectedInventorySlot >= GameManager.collectedItems.Count)
        {
            Debug.LogWarning("The selected inventory slot no longer contains an item.", this);
            gameManager.DeselectItem();
            return;
        }

        InventoryItemData selectedBook = GameManager.collectedItems[selectedInventorySlot];
        if (selectedBook == null ||
            string.IsNullOrWhiteSpace(bookIDSuffix) ||
            string.IsNullOrWhiteSpace(selectedBook.itemID) ||
            !selectedBook.itemID.EndsWith(
                bookIDSuffix,
                StringComparison.OrdinalIgnoreCase))
        {
            Debug.LogWarning("Select a book from the inventory before choosing a slot.", this);
            return;
        }

        if (!IsSlotEmpty(slotIndex))
        {
            Debug.LogWarning("That slot already contains a book. Select two placed books to swap them.", this);
            return;
        }

        Sprite puzzleSprite = GetPuzzleSprite(selectedBook.itemID);
        if (puzzleSprite == null)
        {
            Debug.LogError(
                $"No book-puzzle sprite is configured for '{selectedBook.itemID}'.",
                this);
            return;
        }

        BookData placedBook = CopyItem(selectedBook, puzzleSprite);
        if (!gameManager.ConsumeSelectedItem(placedBook.itemID))
        {
            Debug.LogWarning("The selected book could not be removed from the inventory.", this);
            return;
        }

        booksInSlots[slotIndex] = placedBook;
        SetSelectedPlacedSlot(-1);
        UpdateBookImage(slotIndex);
        PlaySound(bookPlaceSound);
        CompletePuzzleIfSolved();
    }

    private void CompletePuzzleIfSolved()
    {
        if (!HasCorrectBookOrder)
            return;

        ClosePuzzle();
        if (nextRoomDoor == null)
            Debug.LogError("Assign the next room door for the solved book puzzle.", this);
        else
            nextRoomDoor.Unlock();
    }

    private void PlaySound(AudioClip clip)
    {
        if (clip == null)
            return;

        if (audioSource != null && audioSource.gameObject.activeInHierarchy)
        {
            audioSource.PlayOneShot(clip, soundVolume);
            return;
        }

        // Fallback: creates a temporary audio object, so the sound
        // is not cut off if this puzzle object gets deactivated.
        Camera cam = Camera.main;
        Vector3 position = cam != null ? cam.transform.position : Vector3.zero;
        AudioSource.PlayClipAtPoint(clip, position, soundVolume);
    }

    private bool IsSlotEmpty(int slotIndex)
    {
        return bookSlotImages[slotIndex].sprite == null;
    }

    private void SetSelectedPlacedSlot(int slotIndex)
    {
        selectedPlacedSlot = slotIndex;
    }

    private void UpdateBookImage(int slotIndex)
    {
        BookData book = booksInSlots[slotIndex];
        Sprite sprite = book != null ? book.puzzleSprite : null;
        bookSlotImages[slotIndex].sprite = sprite;
        bookSlotImages[slotIndex].enabled = sprite != null;
        bookSlotImages[slotIndex].color = Color.white;
        bookSlotImages[slotIndex].transform.SetAsLastSibling();
        clockBookSlotRenderers[slotIndex].sprite = sprite;
    }

    private string GetItemID(Sprite puzzleSprite)
    {
        if (bookSprites == null)
            return null;

        foreach (BookSpriteEntry entry in bookSprites)
        {
            if (entry != null && entry.puzzleSprite == puzzleSprite)
                return entry.itemID;
        }

        return null;
    }

    private Sprite GetPuzzleSprite(string itemID)
    {
        if (bookSprites == null)
            return null;

        foreach (BookSpriteEntry entry in bookSprites)
        {
            if (entry != null &&
                string.Equals(entry.itemID, itemID, StringComparison.OrdinalIgnoreCase))
                return entry.puzzleSprite;
        }

        return null;
    }

    private static BookData CopyItem(InventoryItemData item, Sprite puzzleSprite)
    {
        if (item == null)
            return null;

        return new BookData
        {
            itemID = item.itemID,
            puzzleSprite = puzzleSprite,
            itemName = item.itemName,
            sourceInstanceID = item.sourceInstanceID
        };
    }

    private static BookData CopyItem(BookData item)
    {
        if (item == null)
            return null;

        return new BookData
        {
            itemID = item.itemID,
            puzzleSprite = item.puzzleSprite,
            itemName = item.itemName,
            sourceInstanceID = item.sourceInstanceID
        };
    }

    private void OnDestroy()
    {
        if (openPuzzle == this)
            openPuzzle = null;

        if (bookSlots == null || slotClickHandlers == null)
            return;

        for (int i = 0; i < bookSlots.Length && i < slotClickHandlers.Length; i++)
        {
            if (bookSlots[i] != null && slotClickHandlers[i] != null)
                bookSlots[i].onClick.RemoveListener(slotClickHandlers[i]);
        }
    }
}