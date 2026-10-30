using UnityEngine;

public class ItemData : MonoBehaviour
{
    public Vector3 goToPoint;
    public int itemID, requiredItemID;

    private void Start()
    {
        goToPoint = transform.position;
    }
}
