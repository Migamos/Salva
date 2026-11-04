using UnityEngine;

public class ItemData : MonoBehaviour
{
    [Header("Setup")]
    public Vector3 itemPosition;
    public int itemID, requiredItemID;
    public GameObject[] objectsToRemove;
    public Sprite itemSlotSprite;
    public string itemName;
    public Vector2 itemTagSize = new Vector2(2, 1);

    private void Start()
    {
        itemPosition = transform.position;
    }
}
