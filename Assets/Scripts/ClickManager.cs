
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

        Collider2D[] hitColliders = Physics2D.OverlapPointAll(clickPosition);
        foreach (Collider2D hitCollider in hitColliders)
        {
            Shake shake = hitCollider.GetComponentInParent<Shake>();
            if (shake != null)
            {
                player.MoveToContact(hitCollider, shake.StartShake);
                return;
            }
        }

        foreach (Collider2D hitCollider in hitColliders)
        {
            ItemData item = hitCollider.GetComponentInParent<ItemData>();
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
