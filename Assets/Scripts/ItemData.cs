using UnityEngine;

public class ItemData : MonoBehaviour
{
    public Vector3 itemPosition;
    public int itemID, requiredItemID;
    public GameObject[] objectsToRemove;
    public Sprite itemSlotSprite;

    private void Start()
    {
        itemPosition = transform.position;
    }
}
