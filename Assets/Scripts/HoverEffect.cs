using UnityEngine;

public class HoverEffect : MonoBehaviour
{
    private Vector3 originalScale;

    private void Awake()
    {
        originalScale = transform.localScale;
    }

    public void OnHoverEnterEffect()
    {
        if (GameOverController.IsGameOver || OpenCloseToggle.IsWorldInteractionBlocked)
            return;

        transform.localScale = originalScale * 1.2f;
    }

    public void OnHoverExitEffect()
    {
        transform.localScale = originalScale;
    }

    private void Update()
    {
        if ((GameOverController.IsGameOver || OpenCloseToggle.IsWorldInteractionBlocked) &&
            transform.localScale != originalScale)
            transform.localScale = originalScale;
    }
}
