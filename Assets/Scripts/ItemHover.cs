
using UnityEngine;

public class ItemHover : MonoBehaviour
{
    private SpriteRenderer spriteRenderer;
    private GameObject outline;

    private void Start()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();

        if (spriteRenderer == null)
            return;

        // Create outline automatically
        outline = new GameObject("Outline");
        outline.transform.SetParent(transform);
        outline.transform.localPosition = Vector3.zero;
        outline.transform.localScale = Vector3.one * 1.05f;

        SpriteRenderer outlineRenderer = outline.AddComponent<SpriteRenderer>();

        outlineRenderer.sprite = spriteRenderer.sprite;
        outlineRenderer.color = Color.black;
        outlineRenderer.sortingLayerID = spriteRenderer.sortingLayerID;
        outlineRenderer.sortingOrder = spriteRenderer.sortingOrder - 1;

        outline.SetActive(false);
    }

    private void OnMouseEnter()
    {
        if (GameOverController.IsGameOver || OpenCloseToggle.IsWorldInteractionBlocked)
            return;

        Debug.Log("Outline!");
        if (outline != null)
            outline.SetActive(true);
    }

    private void Update()
    {
        if ((GameOverController.IsGameOver || OpenCloseToggle.IsWorldInteractionBlocked) &&
            outline != null && outline.activeSelf)
            outline.SetActive(false);
    }

    private void OnMouseExit()
    {
        if (outline != null)
            outline.SetActive(false);
    }
}
