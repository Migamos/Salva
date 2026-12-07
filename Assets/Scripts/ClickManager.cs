
using UnityEngine;

public class ClickManager : MonoBehaviour
{
    public PlayerMovement player;
    public Camera mainCamera;
    public GameManager gameManager;
    [SerializeField] private bool debugBookPuzzleClickDetection = true;
    private Ladder activeLadder;

    private void Awake()
    {
        if (mainCamera == null)
            mainCamera = Camera.main;

        if (gameManager == null)
            gameManager = GetComponent<GameManager>();

        if (gameManager == null)
            Debug.LogError("ClickManager requires a GameManager reference.", this);
    }

    private void Update()
    {
        if (GameOverController.IsGameOver)
            return;

        bool clickedToggleButton = false;
        if (Input.GetMouseButtonDown(0))
        {
            clickedToggleButton = OpenCloseToggle.IsPointerOverToggleButton();
            bool clickedInventorySlot =
                (gameManager != null && gameManager.IsPointerOverInventorySlot()) ||
                clickedToggleButton;
            if (BookPuzzleController.HandlePuzzleClick(
                    Input.mousePosition,
                    clickedInventorySlot))
                return;

            if (ClockPuzzleController.HandlePuzzleClick(
                    Input.mousePosition,
                    clickedInventorySlot))
                return;
        }

        if (OpenCloseToggle.IsWorldInteractionBlocked)
        {
            if (Input.GetMouseButtonDown(0) && debugBookPuzzleClickDetection)
                Debug.Log("[BookPuzzleClick] World interaction is blocked by an open toggle.", this);

            if (player != null)
                player.Stop();
            return;
        }

        if (!Input.GetMouseButtonDown(0))
            return;

        UnityEngine.EventSystems.EventSystem eventSystem =
            UnityEngine.EventSystems.EventSystem.current;
        bool pointerOverUI =
            eventSystem != null && eventSystem.IsPointerOverGameObject();
        if (gameManager.IsPointerOverInventorySlot() || clickedToggleButton)
        {
            if (debugBookPuzzleClickDetection)
                Debug.Log("[BookPuzzleClick] Click ignored over an inventory slot or toggle button.", this);
            return;
        }

        Vector3 mousePosition = mainCamera.ScreenToWorldPoint(
            Input.mousePosition
        );

        Vector2 clickPosition = new Vector2(
            mousePosition.x,
            mousePosition.y
        );

        Collider2D[] hitColliders = Physics2D.OverlapPointAll(clickPosition);
        if (debugBookPuzzleClickDetection)
        {
            string[] colliderNames = new string[hitColliders.Length];
            for (int i = 0; i < hitColliders.Length; i++)
                colliderNames[i] = hitColliders[i].name;

            Debug.Log(
                $"[BookPuzzleClick] World point {clickPosition}; over UI: {pointerOverUI}; " +
                $"overlapping colliders: [{string.Join(", ", colliderNames)}].",
                this);
        }

        foreach (Collider2D hitCollider in hitColliders)
        {
            BookPuzzleAccessTarget bookPuzzleTarget =
                hitCollider.GetComponentInParent<BookPuzzleAccessTarget>();
            if (bookPuzzleTarget == null)
                continue;

            if (activeLadder != null)
                activeLadder.StopUsing();
            activeLadder = null;
            if (debugBookPuzzleClickDetection)
                Debug.Log(
                    $"[BookPuzzleClick] DETECTED target '{bookPuzzleTarget.name}' via collider '{hitCollider.name}'.",
                    bookPuzzleTarget);
            bookPuzzleTarget.Interact(player);
            return;
        }

        if (debugBookPuzzleClickDetection)
            Debug.Log("[BookPuzzleClick] No BookPuzzleAccessTarget was hit by this click.", this);

        if (!pointerOverUI)
        {
            foreach (Collider2D hitCollider in hitColliders)
            {
                ItemData item = hitCollider.GetComponentInParent<ItemData>();
                if (item == null)
                    continue;

                if (activeLadder != null)
                    activeLadder.StopUsing();
                activeLadder = null;
                GoToItem(item);
                return;
            }

            if (activeLadder != null && activeLadder.IsInUse)
            {
                activeLadder.HandleClick(player, clickPosition);
                return;
            }

            activeLadder = null;
            foreach (Collider2D hitCollider in hitColliders)
            {
                Ladder ladder = hitCollider.GetComponentInParent<Ladder>();
                if (ladder == null)
                    continue;

                ladder.Enter(player);
                activeLadder = ladder.IsInUse ? ladder : null;
                return;
            }
        }

        foreach (Collider2D hitCollider in hitColliders)
        {
            ItemUseTarget itemUseTarget = hitCollider.GetComponentInParent<ItemUseTarget>();
            if (itemUseTarget == null)
                continue;

            if (string.IsNullOrWhiteSpace(gameManager.selectedItemID))
            {
                Debug.Log($"Clicked '{itemUseTarget.name}' without an inventory item selected.", itemUseTarget);
                continue;
            }

            Debug.Log(
                $"Trying '{gameManager.selectedItemID}' on '{itemUseTarget.name}' " +
                $"(requires '{itemUseTarget.RequiredItemID}').",
                itemUseTarget);

            if (itemUseTarget.HasBeenUsed)
            {
                ClockPuzzleController usedTargetClock =
                    itemUseTarget.GetComponentInParent<ClockPuzzleController>();
                if (usedTargetClock != null && usedTargetClock.TryOpenPuzzle())
                    return;

                Debug.LogWarning($"'{itemUseTarget.name}' has already been used.", itemUseTarget);
                return;
            }

            if (!string.Equals(
                    gameManager.selectedItemID,
                    itemUseTarget.RequiredItemID,
                    System.StringComparison.OrdinalIgnoreCase))
            {
                Debug.LogWarning(
                    $"'{itemUseTarget.name}' requires '{itemUseTarget.RequiredItemID}', " +
                    $"but '{gameManager.selectedItemID}' is selected.",
                    itemUseTarget);
                return;
            }

            string usedItemID = gameManager.selectedItemID;
            player.MoveToContact(hitCollider, () =>
            {
                if (!string.Equals(
                        gameManager.selectedItemID,
                        usedItemID,
                        System.StringComparison.OrdinalIgnoreCase) ||
                    itemUseTarget.HasBeenUsed)
                {
                    Debug.LogWarning("The selected item changed before reaching the target.", this);
                    return;
                }

                Debug.Log($"Reached '{itemUseTarget.name}'; applying '{usedItemID}'.", itemUseTarget);
                itemUseTarget.React();
                if (itemUseTarget.ConsumeItem)
                    gameManager.ConsumeSelectedItem(usedItemID);
            });
            return;
        }

        if (!pointerOverUI)
        {
            foreach (Collider2D hitCollider in hitColliders)
            {
                ClockPuzzleController clockPuzzle =
                    hitCollider.GetComponentInParent<ClockPuzzleController>();
                if (clockPuzzle != null && clockPuzzle.TryOpenPuzzle())
                    return;
            }
        }

        if (pointerOverUI)
        {
            if (!string.IsNullOrWhiteSpace(gameManager.selectedItemID))
                Debug.LogWarning(
                    $"The click was over UI and no item-use target collider was hit at {clickPosition}.",
                    this);
            return;
        }

        if (!string.IsNullOrWhiteSpace(gameManager.selectedItemID))
            Debug.LogWarning(
                $"No item-use target collider was hit at {clickPosition}.",
                this);

        foreach (Collider2D hitCollider in hitColliders)
        {
            Shake shake = hitCollider.GetComponentInParent<Shake>();
            if (shake != null)
            {
                player.MoveToContact(hitCollider, shake.StartShake);
                return;
            }
        }

        // No interactable item was clicked: move to the ground position.
        gameManager.DeselectItem();
        player.MoveTo(clickPosition);
    }

    public void GoToItem(ItemData item)
    {
        Collider2D itemCollider = item.GetComponentInChildren<Collider2D>();
        if (itemCollider == null)
        {
            Debug.LogError("The item needs a Collider2D to be picked up on contact.", item);
            return;
        }

        Collider2D playerCollider = player.InteractionCollider;
        if (playerCollider == null)
        {
            Debug.LogError("The player needs a Collider2D to pick up items on contact.", player);
            return;
        }

        if (Physics2D.Distance(playerCollider, itemCollider).distance <= 0f)
        {
            player.Stop();
            TryGettingItem(item);
            return;
        }

        player.MoveToContact(itemCollider, () => TryGettingItem(item));
    }

    private void TryGettingItem(ItemData item)
    {
        int itemInstanceID = item.GetInstanceID();
        if (GameManager.collectedItems.Exists(
                collectedItem => collectedItem.sourceInstanceID == itemInstanceID))
            return;

        if (string.IsNullOrWhiteSpace(item.requiredItemID) ||
            item.requiredItemID == "-1" ||
            string.Equals(
                gameManager.selectedItemID,
                item.requiredItemID,
                System.StringComparison.OrdinalIgnoreCase))
        {
            GameManager.collectedItems.Add(new InventoryItemData(item));
            item.MarkCollected();
            foreach(GameObject g in item.objectsToRemove)
                Destroy(g);
            //Debug.Log("Item colected: " + item.itemID);
            gameManager.UpdateInventoryCanvas();
        }
        else
        {
            Debug.Log("Required item: " + item.requiredItemID);
        }
    }
}
