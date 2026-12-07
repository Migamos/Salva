using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[System.Serializable]
public class InventoryCombinationRecipe
{
    public string firstItemID;
    public string secondItemID;
    public string resultItemID;
    public string resultItemName;
    public Sprite resultItemSprite;
}

[System.Serializable]
public class InventoryItemData
{
    public string itemID;
    public Sprite itemSlotSprite;
    public string itemName;
    public int sourceInstanceID;

    public InventoryItemData(ItemData item)
    {
        itemID = item.itemID;
        itemSlotSprite = item.itemSlotSprite;
        itemName = item.itemName;
        sourceInstanceID = item.GetInstanceID();
    }

    public InventoryItemData(InventoryCombinationRecipe recipe)
    {
        itemID = recipe.resultItemID;
        itemSlotSprite = recipe.resultItemSprite;
        itemName = recipe.resultItemName;
    }
}

public class GameManager : MonoBehaviour
{

    [Header ("Inventory")]
    public GameObject inventoryCanvas;
    public Image[] itemSlots, itemImages;
    public Sprite emptyItemSlotSprite;
    public Color selectedItemColor;
    [Header("Item Combinations")]
    public List<InventoryCombinationRecipe> combinationRecipes =
        new List<InventoryCombinationRecipe>();
    public int selectedCanvasSlotID = 0;
    public string selectedItemID = string.Empty;
    public Text itemTag;
    [Min(1)] public int itemTagFontSize = 14;
    private int hoveredInventorySlot = -1;

    public static List<InventoryItemData> collectedItems = new List<InventoryItemData>();
    public static bool GuardReceivedItem { get; private set; }
    public static bool GuardReachedChandelier { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetCollectedItems()
    {
        collectedItems.Clear();
        GuardReceivedItem = false;
        GuardReachedChandelier = false;
    }

    public static void MarkGuardReceivedItem()
    {
        GuardReceivedItem = true;
    }

    public static void MarkGuardReachedChandelier()
    {
        if (GuardReceivedItem)
            GuardReachedChandelier = true;
    }

    public static void ResetGameProgress()
    {
        collectedItems.Clear();
        GuardReceivedItem = false;
        GuardReachedChandelier = false;
    }

    private void Awake()
    {
        if (itemTag == null)
            Debug.LogError("Assign the inventory item name tag Text in the Inspector.", this);
        else
        {
            itemTag.gameObject.SetActive(false);
            itemTag.raycastTarget = false;
            itemTag.color = Color.white;
            itemTag.resizeTextForBestFit = false;
            itemTag.fontSize = itemTagFontSize;
        }

        for (int i = 0; i < itemSlots.Length; i++)
        {
            if (itemSlots[i] == null)
            {
                Debug.LogError($"Inventory slot {i} is not assigned.", this);
                continue;
            }

            EventTrigger eventTrigger = itemSlots[i].GetComponent<EventTrigger>();
            if (eventTrigger == null)
                eventTrigger = itemSlots[i].gameObject.AddComponent<EventTrigger>();

            eventTrigger.triggers.RemoveAll(entry =>
                entry.eventID == EventTriggerType.PointerClick ||
                entry.eventID == EventTriggerType.PointerEnter);

            int slotIndex = i;
            AddSlotEvent(eventTrigger, EventTriggerType.PointerClick,
                _ => SelectItem(slotIndex));
            AddSlotEvent(eventTrigger, EventTriggerType.PointerEnter,
                _ => ShowItemName(slotIndex));
            AddSlotEvent(eventTrigger, EventTriggerType.PointerExit,
                _ => HideItemName());
        }

        DeselectItem();
    }

    private void Start()
    {
        UpdateInventoryCanvas();
    }

    private void Update()
    {
        if (GameOverController.IsGameOver || OpenCloseToggle.IsWorldInteractionBlocked)
        {
            HideItemName();
            return;
        }

        if (hoveredInventorySlot >= 0 && itemTag != null && itemTag.gameObject.activeSelf)
            PositionItemTagAtPointer();
    }

    private static void AddSlotEvent(
        EventTrigger eventTrigger,
        EventTriggerType eventType,
        System.Action<BaseEventData> callback)
    {
        EventTrigger.Entry entry = new EventTrigger.Entry { eventID = eventType };
        entry.callback.AddListener(data => callback(data));
        eventTrigger.triggers.Add(entry);
    }

    public void SelectItem(int inventoryCanvasID)
    {
        if (GameOverController.IsGameOver || OpenCloseToggle.IsWorldInteractionBlocked)
            return;

        Debug.Log($"Item slot clicked: {inventoryCanvasID}");

        if (inventoryCanvasID >= collectedItems.Count ||
            inventoryCanvasID < 0 ||
            inventoryCanvasID >= itemSlots.Length)
        {
            DeselectItem();
            return;
        }

        if (selectedCanvasSlotID >= 0)
        {
            if (selectedCanvasSlotID == inventoryCanvasID)
            {
                DeselectItem();
                return;
            }

            if (TryCombineItems(selectedCanvasSlotID, inventoryCanvasID))
                return;
        }

        SetSelectedItem(inventoryCanvasID);
    }

    private void SetSelectedItem(int inventoryCanvasID)
    {
        DeselectItem();
        itemSlots[inventoryCanvasID].color = selectedItemColor;
        selectedCanvasSlotID = inventoryCanvasID;
        selectedItemID = collectedItems[selectedCanvasSlotID].itemID;
    }

    private bool TryCombineItems(int firstSlot, int secondSlot)
    {
        InventoryItemData firstItem = collectedItems[firstSlot];
        InventoryItemData secondItem = collectedItems[secondSlot];
        foreach (InventoryCombinationRecipe recipe in combinationRecipes)
        {
            if (recipe == null ||
                string.IsNullOrWhiteSpace(recipe.firstItemID) ||
                string.IsNullOrWhiteSpace(recipe.secondItemID) ||
                !((MatchesItemIDs(firstItem.itemID, recipe.firstItemID) &&
                   MatchesItemIDs(secondItem.itemID, recipe.secondItemID)) ||
                  (MatchesItemIDs(firstItem.itemID, recipe.secondItemID) &&
                   MatchesItemIDs(secondItem.itemID, recipe.firstItemID))))
                continue;

            if (string.IsNullOrWhiteSpace(recipe.resultItemID) ||
                string.IsNullOrWhiteSpace(recipe.resultItemName) ||
                recipe.resultItemSprite == null)
            {
                Debug.LogError(
                    $"Combination recipe for '{firstItem.itemID}' and '{secondItem.itemID}' " +
                    "needs a result item ID, name, and sprite.",
                    this);
                return false;
            }

            int firstEmptySlot = collectedItems.Count - 2;
            int slotCapacity = Mathf.Min(itemSlots.Length, itemImages.Length);
            if (firstEmptySlot >= slotCapacity)
            {
                Debug.LogError("The inventory has no empty slot for the combined item.", this);
                return false;
            }

            DeselectItem();
            int higherSlot = Mathf.Max(firstSlot, secondSlot);
            int lowerSlot = Mathf.Min(firstSlot, secondSlot);
            collectedItems.RemoveAt(higherSlot);
            collectedItems.RemoveAt(lowerSlot);
            collectedItems.Add(new InventoryItemData(recipe));
            UpdateInventoryCanvas();
            return true;
        }

        return false;
    }

    private static bool MatchesItemIDs(string itemID, string recipeItemID)
    {
        return string.Equals(
            itemID,
            recipeItemID,
            System.StringComparison.OrdinalIgnoreCase);
    }

    public void DeselectItem()
    {
        if (selectedCanvasSlotID >= 0 && selectedCanvasSlotID < itemSlots.Length &&
            itemSlots[selectedCanvasSlotID] != null)
        {
            Color unselectedColor = Color.white;
            unselectedColor.a = 0;
            itemSlots[selectedCanvasSlotID].color = unselectedColor;
        }

        selectedCanvasSlotID = -1;
        selectedItemID = string.Empty;
    }

    public bool ConsumeSelectedItem(string expectedItemID)
    {
        if (selectedCanvasSlotID < 0 ||
            selectedCanvasSlotID >= collectedItems.Count ||
            !MatchesItemIDs(collectedItems[selectedCanvasSlotID].itemID, expectedItemID))
            return false;

        collectedItems.RemoveAt(selectedCanvasSlotID);
        DeselectItem();
        UpdateInventoryCanvas();
        return true;
    }

    public bool IsPointerOverInventorySlot()
    {
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem == null)
            return false;

        PointerEventData pointerData = new PointerEventData(eventSystem)
        {
            position = Input.mousePosition
        };
        List<RaycastResult> results = new List<RaycastResult>();
        eventSystem.RaycastAll(pointerData, results);

        foreach (RaycastResult result in results)
        {
            Transform hitTransform = result.gameObject.transform;
            foreach (Image slot in itemSlots)
            {
                if (slot != null &&
                    (hitTransform == slot.transform || hitTransform.IsChildOf(slot.transform)))
                    return true;
            }
        }

        return false;
    }

    public void ShowItemName(int inventoryCanvasID)
    {
        if (GameOverController.IsGameOver || OpenCloseToggle.IsWorldInteractionBlocked)
            return;

        if (itemTag == null)
            return;

        if (inventoryCanvasID < 0 || inventoryCanvasID >= collectedItems.Count)
        {
            HideItemName();
            return;
        }

        InventoryItemData item = collectedItems[inventoryCanvasID];
        if (string.IsNullOrWhiteSpace(item.itemName))
        {
            HideItemName();
            Debug.LogWarning($"Inventory item in slot {inventoryCanvasID} has no name.", this);
            return;
        }

        hoveredInventorySlot = inventoryCanvasID;
        if (itemTag.canvas == null)
        {
            Debug.LogError("The item name tag must be inside a Canvas.", itemTag);
            return;
        }

        itemTag.text = item.itemName;
        itemTag.resizeTextForBestFit = false;
        itemTag.fontSize = itemTagFontSize;
        itemTag.horizontalOverflow = HorizontalWrapMode.Overflow;
        itemTag.verticalOverflow = VerticalWrapMode.Overflow;

        RectTransform tagRect = itemTag.rectTransform;
        RectTransform tagParent = tagRect.parent as RectTransform;
        if (tagParent == null)
        {
            Debug.LogError("The item name tag must have a RectTransform parent.", itemTag);
            return;
        }

        float maxWidth = Mathf.Min(480f, tagParent.rect.width - 32f);
        float maxHeight = tagParent.rect.height - 32f;
        if (maxWidth <= 0f || maxHeight <= 0f)
        {
            Debug.LogError("The item name tag's parent is too small to display the tag.", itemTag);
            return;
        }

        float width = Mathf.Min(maxWidth, Mathf.Max(120f, itemTag.preferredWidth + 24f));
        tagRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
        itemTag.horizontalOverflow = HorizontalWrapMode.Wrap;
        LayoutRebuilder.ForceRebuildLayoutImmediate(tagRect);

        float preferredHeight = itemTag.preferredHeight + 16f;
        float height = Mathf.Min(
            maxHeight,
            Mathf.Max(itemTagFontSize + 16f, preferredHeight));
        tagRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);

        if (preferredHeight > maxHeight)
        {
            itemTag.resizeTextMinSize = Mathf.Min(itemTagFontSize, 12);
            itemTag.resizeTextMaxSize = itemTagFontSize;
            itemTag.resizeTextForBestFit = true;
            itemTag.verticalOverflow = VerticalWrapMode.Truncate;
        }

        tagRect.localScale = Vector3.one;
        if (itemTag.canvas.renderMode == RenderMode.WorldSpace)
        {
            Camera worldCamera = itemTag.canvas.worldCamera != null
                ? itemTag.canvas.worldCamera
                : Camera.main;
            if (worldCamera != null)
            {
                float worldUnitsPerPixel = worldCamera.orthographic
                    ? worldCamera.orthographicSize * 2f / worldCamera.pixelHeight
                    : 2f * Vector3.Distance(worldCamera.transform.position, tagRect.position) *
                      Mathf.Tan(worldCamera.fieldOfView * 0.5f * Mathf.Deg2Rad) /
                      worldCamera.pixelHeight;
                float parentScale = Mathf.Max(0.0001f, tagRect.parent.lossyScale.y);
                tagRect.localScale = Vector3.one *
                    (worldUnitsPerPixel / parentScale);
            }
        }

        itemTag.transform.SetAsLastSibling();
        itemTag.gameObject.SetActive(true);
        PositionItemTagAtPointer();
    }

    private void PositionItemTagAtPointer()
    {
        Canvas tagCanvas = itemTag.canvas;
        RectTransform tagRect = itemTag.rectTransform;
        RectTransform tagParent = tagRect.parent as RectTransform;
        if (tagCanvas == null || tagParent == null)
        {
            Debug.LogError("The item name tag must be inside a Canvas.", itemTag);
            return;
        }

        Camera uiCamera = tagCanvas.renderMode == RenderMode.ScreenSpaceOverlay
            ? null
            : tagCanvas.worldCamera != null ? tagCanvas.worldCamera : Camera.main;
        if (tagCanvas.renderMode != RenderMode.ScreenSpaceOverlay && uiCamera == null)
        {
            Debug.LogError("The World Space item name tag Canvas needs a camera.", tagCanvas);
            return;
        }
        Rect viewport = uiCamera != null
            ? uiCamera.pixelRect
            : new Rect(0f, 0f, Screen.width, Screen.height);
        float tagWidth = tagRect.rect.width * tagRect.lossyScale.x /
            (uiCamera != null && uiCamera.orthographic
                ? uiCamera.orthographicSize * 2f / uiCamera.pixelHeight
                : 1f);
        float tagHeight = tagRect.rect.height * tagRect.lossyScale.y /
            (uiCamera != null && uiCamera.orthographic
                ? uiCamera.orthographicSize * 2f / uiCamera.pixelHeight
                : 1f);
        Vector2 screenPosition = (Vector2)Input.mousePosition + new Vector2(16f, 20f);
        screenPosition.x = Mathf.Clamp(screenPosition.x,
            viewport.xMin + tagWidth * 0.5f, viewport.xMax - tagWidth * 0.5f);
        screenPosition.y = Mathf.Clamp(screenPosition.y,
            viewport.yMin + tagHeight * 0.5f, viewport.yMax - tagHeight * 0.5f);
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                tagParent, screenPosition, uiCamera, out Vector2 localPosition))
        {
            Vector2 anchorReference = tagParent.rect.min +
                Vector2.Scale(tagParent.rect.size, (tagRect.anchorMin + tagRect.anchorMax) * 0.5f);
            tagRect.anchoredPosition = localPosition - anchorReference;
        }
    }

    public void HideItemName()
    {
        hoveredInventorySlot = -1;
        if (itemTag != null)
            itemTag.gameObject.SetActive(false);
    }

    public void UpdateInventoryCanvas()
    {
        int slotCount = Mathf.Min(itemSlots.Length, itemImages.Length);
        for (int i = 0; i < slotCount; i++)
        {
            bool hasItem = i < collectedItems.Count;
            Image itemImage = itemImages[i];
            itemImage.enabled = hasItem;

            if (hasItem)
            {
                itemImage.sprite = collectedItems[i].itemSlotSprite;
                itemImage.color = Color.white;
            }
            else
            {
                itemImage.sprite = null;
            }
        }

        if (selectedCanvasSlotID >= collectedItems.Count)
            DeselectItem();
    }
}
