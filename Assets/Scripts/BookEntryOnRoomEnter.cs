using UnityEngine;

public class BookEntryOnRoomEnter : MonoBehaviour
{
    [SerializeField] private string unlockBookEntryID;

    private void OnEnable()
    {
        if (string.IsNullOrWhiteSpace(unlockBookEntryID))
        {
            Debug.LogError("Assign the book entry ID to unlock when entering this room.", this);
            return;
        }

        BookController.Unlock(unlockBookEntryID);
    }
}