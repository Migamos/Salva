using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class OpenCloseToggle : MonoBehaviour, IRoomStateParticipant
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

    public static bool IsPointerOverToggleButton()
    {
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem == null)
            return false;

        var pointerData = new PointerEventData(eventSystem)
        {
            position = Input.mousePosition
        };
        var raycastResults = new List<RaycastResult>();
        eventSystem.RaycastAll(pointerData, raycastResults);

        foreach (RaycastResult result in raycastResults)
        {
            OpenCloseToggle toggle = result.gameObject.GetComponentInParent<OpenCloseToggle>();
            if (toggle != null)
                return true;
        }

        return false;
    }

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

    public object CaptureRoomState()
    {
        return isOpen;
    }

    public void RestoreRoomState(object state)
    {
        if (!(state is bool savedState))
            return;

        isOpen = savedState;
        if (toggle != null)
            toggle.SetActive(isOpen);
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
