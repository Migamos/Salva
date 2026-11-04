
using UnityEngine;

public class ClickManager : MonoBehaviour
{
    public PlayerMovement player;
    public Camera mainCamera;
    public GameManager gameManager;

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
        if (!Input.GetMouseButtonDown(0))
            return;

        UnityEngine.EventSystems.EventSystem eventSystem =
            UnityEngine.EventSystems.EventSystem.current;
        if (eventSystem != null && eventSystem.IsPointerOverGameObject())
        {
            if (!gameManager.IsPointerOverInventorySlot())
                gameManager.DeselectItem();
            return;
        }

        Vector3 mousePosition = mainCamera.ScreenToWorldPoint(
            Input.mousePosition
        );

        Vector2 clickPosition = new Vector2(
            mousePosition.x,
            mousePosition.y
        );

        RaycastHit2D hit = Physics2D.Raycast(
            clickPosition,
            Vector2.zero
        );

        if (hit.collider != null)
        {
            ItemData item = hit.collider.GetComponentInParent<ItemData>();

            if (item != null)
            {
                GoToItem(item);
                return;
            }
        }

        // No interactable item was clicked: move to the ground position.
        gameManager.DeselectItem();
        player.MoveTo(clickPosition);
    }

    public void GoToItem(ItemData item)
    {
        player.MoveTo(item.transform.position, () =>
        {
            TryGettingItem(item);
        });
    }

    private void TryGettingItem(ItemData item)
    {
        int itemInstanceID = item.GetInstanceID();
        if (GameManager.collectedItems.Exists(
                collectedItem => collectedItem.sourceInstanceID == itemInstanceID))
            return;

        if (item.requiredItemID == -1 || gameManager.selecteditemID == item.requiredItemID)
        {
            GameManager.collectedItems.Add(new InventoryItemData(item));
            foreach(GameObject g in item.objectsToRemove)
                Destroy(g);
            //Debug.Log("Item colected: " + item.itemID);
            gameManager.UpdateInventoryCanvas();
        }
        else
        {
            Debug.Log("Required item ID: " + item.requiredItemID);
        }
    }
}
