using UnityEngine;
using UnityEngine.Events;

public class ItemUseTarget : MonoBehaviour
{
    [SerializeField] private string requiredItemID;
    [SerializeField] private Animator targetAnimator;
    [SerializeField] private SpriteRenderer targetSpriteRenderer;
    [SerializeField] private string reactionTrigger;
    [SerializeField] private bool changeColorOnUse;
    [SerializeField] private Color reactionColor = Color.green;
    [SerializeField] private bool consumeItem = true;
    [SerializeField] private bool oneTimeUse = true;
    [SerializeField] private UnityEvent onItemUsed;

    private bool hasBeenUsed;

    public string RequiredItemID => requiredItemID;
    public bool ConsumeItem => consumeItem;
    public bool HasBeenUsed => oneTimeUse && hasBeenUsed;

    public void React()
    {
        if (changeColorOnUse)
        {
            if (targetSpriteRenderer == null)
                targetSpriteRenderer = GetComponent<SpriteRenderer>();

            if (targetSpriteRenderer == null)
                Debug.LogError("Assign a SpriteRenderer to change the target color.", this);
            else
                targetSpriteRenderer.color = reactionColor;
        }

        if (!string.IsNullOrWhiteSpace(reactionTrigger))
        {
            if (targetAnimator == null)
                Debug.LogError("Assign an Animator for the configured reaction trigger.", this);
            else
                targetAnimator.SetTrigger(reactionTrigger);
        }

        if (GetComponent<GuardMovement>() != null)
            GameManager.MarkGuardReceivedItem();

        onItemUsed?.Invoke();
        hasBeenUsed = true;
    }
}
