using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class GameManager : MonoBehaviour
{

    [Header ("Inventory")]
    public GameObject inventoryCanvas;
    public Image[] itemSlots, itemImages;
    public Sprite emptyItemSlotSprite;
    public Color selectedItemColor;
    int selectedCanvasSlotID = 0, selecteditemID;

    public static List<ItemData> collectedItems = new List<ItemData>();

    public void SelectItem(int inventoryCanvasID)
    {
        Debug.Log($"Item slot clicked: {inventoryCanvasID}");

        // change the alpha of previous slot to 0
        Color c = Color.white;
        c.a = 0;
        // doesn't let select empty slots
        if(inventoryCanvasID >= collectedItems.Count)
        {
            // no items selected
            selecteditemID = -1;
            selectedCanvasSlotID = 0;
            return;
        }
        // change the alpha of the new slot to x
        
        itemSlots[selectedCanvasSlotID].color = c;
        // save changes (changing id of currently used item)
        itemSlots[inventoryCanvasID].color = selectedItemColor;
        
        selectedCanvasSlotID = inventoryCanvasID;
        selecteditemID = collectedItems[selectedCanvasSlotID].itemID;
        // if there is no previously selected item

    }

        public void ShowItemName(int inventoryCanvasID)
    {
        Debug.Log($"Pointer entered slot: {inventoryCanvasID}");
    }

}
