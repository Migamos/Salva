using UnityEngine;
using UnityEngine.UI;

public class OpenCloseToggle : MonoBehaviour
{
    private static OpenCloseToggle worldInteractionBlocker;

    [SerializeField] private GameObject toggle;
    [SerializeField] private Sprite openSprite;
    [SerializeField] private Sprite closedSprite;
    [SerializeField] private bool startsOpen;
    [SerializeField] private bool blockWorldInteractionWhenOpen;

    private bool isOpen;
    private SpriteRenderer spriteRenderer;
    private Image image;

    public static bool IsWorldInteractionBlocked =>
        worldInteractionBlocker != null &&
        worldInteractionBlocker.toggle != null &&
        worldInteractionBlocker.toggle.activeInHierarchy;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetWorldInteractionBlocker()
    {
        worldInteractionBlocker = null;
    }

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        image = GetComponent<Image>();

        isOpen = toggle != null ? toggle.activeSelf : startsOpen;
        if (blockWorldInteractionWhenOpen)
            worldInteractionBlocker = this;

        UpdateSprite();

        if (openSprite == null || closedSprite == null)
            Debug.LogError("Assign both open and closed sprites in the Inspector.", this);

        if (spriteRenderer == null && image == null)
            Debug.LogError("Add or assign a SpriteRenderer or UI Image for the toggle sprite.", this);
    }

    public void ToggleState()
    {
        if (IsWorldInteractionBlocked && worldInteractionBlocker != this)
            return;

        isOpen = !isOpen;

        if (toggle != null)
        {
            toggle.SetActive(!toggle.activeSelf);
            isOpen = toggle.activeSelf;
        }

        UpdateSprite();
    }

    private void OnDestroy()
    {
        if (worldInteractionBlocker == this)
            worldInteractionBlocker = null;
    }

    private void UpdateSprite()
    {
        Sprite sprite = isOpen ? openSprite : closedSprite;

        if (spriteRenderer != null)
            spriteRenderer.sprite = sprite;
        if (image != null)
            image.sprite = sprite;
    }
}
