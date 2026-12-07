using UnityEngine;

public class ItemData : MonoBehaviour
{
    [Header("Setup")]
    public Vector3 itemPosition;
    public string itemID = string.Empty;
    public string requiredItemID = string.Empty;
    public GameObject[] objectsToRemove;
    public Sprite itemSlotSprite;
    public string itemName;
    public Vector2 itemTagSize = new Vector2(2, 1);

    private Shake dropSource;
    private int dropIndex = -1;

    private void Start()
    {
        itemPosition = transform.position;
    }

    public void SetDropSource(Shake source, int index)
    {
        dropSource = source;
        dropIndex = index;
    }

    public void MarkCollected()
    {
        if (dropSource != null)
            dropSource.MarkDropCollected(dropIndex);
    }
}
