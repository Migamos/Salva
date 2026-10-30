
using UnityEngine;

public class ClickManager : MonoBehaviour
{
    public PlayerMovement player;
    public Camera mainCamera;

    private void Awake()
    {
        if (mainCamera == null)
            mainCamera = Camera.main;
    }

    private void Update()
    {
        if (!Input.GetMouseButtonDown(0))
            return;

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
        if (item.requiredItemID == -1)
        {
            Debug.Log("Interacted with item: " + item.itemID);
        }
        else
        {
            Debug.Log("Required item ID: " + item.requiredItemID);
        }
    }
}
