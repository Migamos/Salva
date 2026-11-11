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
        transform.localScale = originalScale * 1.2f;
    }

    public void OnHoverExitEffect()
    {
        transform.localScale = originalScale;
    }
}
