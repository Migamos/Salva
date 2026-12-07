using UnityEngine;

public class BookPuzzleAccessTarget : MonoBehaviour
{
    [SerializeField] private BookPuzzleController bookPuzzleController;
    [SerializeField, Min(0f)] private float interactionRange = 1.5f;

    public void Interact(PlayerMovement player)
    {
        if (bookPuzzleController == null)
        {
            Debug.LogError("Assign the book puzzle controller.", this);
            return;
        }

        if (player == null || player.InteractionCollider == null)
        {
            Debug.LogError("Assign a player with an interaction collider.", this);
            return;
        }

        Collider2D targetCollider = GetComponent<Collider2D>();
        if (targetCollider == null)
        {
            Debug.LogError("The book puzzle access target needs a Collider2D.", this);
            return;
        }

        if (Physics2D.Distance(player.InteractionCollider, targetCollider).distance >
            interactionRange)
        {
            Debug.Log("Move closer to the book puzzle to use it.", this);
            return;
        }

        bookPuzzleController.OpenPuzzle();
    }
}
