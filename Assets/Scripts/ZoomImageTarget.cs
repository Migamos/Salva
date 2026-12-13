using UnityEngine;
using UnityEngine.Serialization;

public class ZoomImageTarget : MonoBehaviour
{
    private static ZoomImageTarget openViewer;

    [Header("UI (children of a Canvas, NOT of this object)")]
    [Tooltip("Root of the viewer: contains the background and the image. Starts hidden.")]
    [SerializeField] private GameObject viewerPanel;
    [Tooltip("RectTransform of the image. Clicks outside it close the viewer.")]
    [SerializeField] private RectTransform imageRect;

    [Header("Proximity")]
    [Tooltip("Max distance between the player and this object to open the image. " +
             "If the player is farther away, they walk to the object first.")]
    [SerializeField, Min(0f)] private float maxViewDistance = 0.5f;

    [Header("Book (optional)")]
    [FormerlySerializedAs("unlockJournalEntryID")]
    [SerializeField] private string unlockBookEntryID;

    [Header("Audio (optional)")]
    [SerializeField] private AudioClip openSound;
    [SerializeField, Range(0f, 1f)] private float soundVolume = 1f;

    public static bool IsViewerOpen => openViewer != null;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOpenViewer()
    {
        openViewer = null;
    }

    private void Awake()
    {
        if (viewerPanel == null || imageRect == null)
        {
            Debug.LogError("Assign the viewer panel and the image RectTransform.", this);
            enabled = false;
            return;
        }

        if (viewerPanel.transform.IsChildOf(transform))
        {
            Debug.LogError(
                "The viewer panel must be on a Canvas, not a child of the clickable object.",
                this);
            enabled = false;
            return;
        }

        if (!imageRect.transform.IsChildOf(viewerPanel.transform) &&
            imageRect.gameObject != viewerPanel)
        {
            Debug.LogError("The image must be a child of the viewer panel.", this);
            enabled = false;
            return;
        }

        viewerPanel.SetActive(false);
    }

    public void Interact(PlayerMovement player, Collider2D clickedCollider)
    {
        if (!enabled || GameOverController.IsGameOver || IsViewerOpen)
            return;

        if (player == null || player.InteractionCollider == null)
        {
            Debug.LogError("The player needs an interaction collider to view the image.", this);
            return;
        }

        if (clickedCollider == null)
        {
            Debug.LogError("A collider is required to view the image.", this);
            return;
        }

        ColliderDistance2D distance =
            Physics2D.Distance(player.InteractionCollider, clickedCollider);
        if (distance.isValid && distance.distance <= maxViewDistance)
        {
            player.Stop();
            ShowViewer();
            return;
        }

        player.MoveToContact(clickedCollider, ShowViewer);
    }

    public static bool HandleViewerClick(Vector2 screenPosition)
    {
        if (openViewer == null)
            return false;

        openViewer.ProcessViewerClick(screenPosition);
        return true;
    }

    private void ProcessViewerClick(Vector2 screenPosition)
    {
        if (!RectTransformUtility.RectangleContainsScreenPoint(
                imageRect,
                screenPosition,
                GetCanvasCamera()))
            CloseViewer();
    }

    private void ShowViewer()
    {
        if (!enabled || GameOverController.IsGameOver || IsViewerOpen)
            return;

        viewerPanel.SetActive(true);
        openViewer = this;
        PlayOpenSound();
        BookController.Unlock(unlockBookEntryID);
    }

    private void CloseViewer()
    {
        if (openViewer == this)
            openViewer = null;

        if (viewerPanel != null)
            viewerPanel.SetActive(false);
    }

    private Camera GetCanvasCamera()
    {
        Canvas canvas = viewerPanel.GetComponentInParent<Canvas>();
        if (canvas == null)
            return null;

        canvas = canvas.rootCanvas;
        return canvas.renderMode == RenderMode.ScreenSpaceOverlay
            ? null
            : canvas.worldCamera;
    }

    private void PlayOpenSound()
    {
        if (openSound == null)
            return;

        Camera cam = Camera.main;
        Vector3 position = cam != null ? cam.transform.position : Vector3.zero;
        AudioSource.PlayClipAtPoint(openSound, position, soundVolume);
    }

    private void OnDisable()
    {
        if (openViewer == this)
            CloseViewer();
    }

    private void OnDestroy()
    {
        if (openViewer == this)
            openViewer = null;
    }
}