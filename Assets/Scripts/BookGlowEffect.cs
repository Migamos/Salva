using UnityEngine;
using UnityEngine.UI;

public class BookGlowEffect : MonoBehaviour
{
    private const float FadeOutTime = 0.5f;

    [SerializeField] private Transform bookIcon;
    [SerializeField] private GameObject bookPanel;
    [SerializeField, Min(0.5f)] private float glowDuration = 3f;
    [SerializeField] private Color glowColor = new Color(1f, 0.85f, 0.4f, 1f);
    [SerializeField, Range(0f, 1f)] private float tintStrength = 0.5f;
    [SerializeField, Min(0f)] private float haloSize = 6f;
    [SerializeField, Min(1f)] private float maxScale = 1.1f;
    [SerializeField, Min(0.1f)] private float pulsesPerSecond = 0.8f;
    [SerializeField] private AudioClip newClueSound;
    [SerializeField, Range(0f, 1f)] private float soundVolume = 1f;

    private Graphic graphic;
    private SpriteRenderer spriteRenderer;
    private Outline outline;
    private Vector3 baseScale;
    private Color baseColor;
    private bool glowing;
    private float glowEndTime;

    private void Awake()
    {
        if (bookIcon == null || bookPanel == null)
        {
            Debug.LogError("Assign the book icon and the book panel.", this);
            enabled = false;
            return;
        }

        graphic = bookIcon.GetComponent<Graphic>();
        spriteRenderer = bookIcon.GetComponent<SpriteRenderer>();
        if (graphic == null && spriteRenderer == null)
        {
            Debug.LogError("The book icon needs a UI Image or a SpriteRenderer.", this);
            enabled = false;
            return;
        }

        baseScale = bookIcon.localScale;
        baseColor = graphic != null ? graphic.color : spriteRenderer.color;

        if (graphic != null)
        {
            outline = bookIcon.GetComponent<Outline>();
            if (outline == null)
                outline = bookIcon.gameObject.AddComponent<Outline>();

            outline.useGraphicAlpha = false;
            outline.enabled = false;
        }
    }

    private void OnEnable()
    {
        BookController.EntryUnlocked += OnEntryUnlocked;

        if (BookController.HasUnseenEntries)
            StartGlow();
    }

    private void OnDisable()
    {
        BookController.EntryUnlocked -= OnEntryUnlocked;
    }

    private void OnEntryUnlocked(string entryID)
    {
        if (bookPanel.activeInHierarchy)
        {
            BookController.MarkEntriesSeen();
            return;
        }

        StartGlow();
    }

    private void Update()
    {
        if (!glowing)
            return;

        if (bookPanel.activeInHierarchy || Time.unscaledTime >= glowEndTime)
        {
            StopGlow();
            return;
        }

        float fade = Mathf.Clamp01((glowEndTime - Time.unscaledTime) / FadeOutTime);
        float pulse = (Mathf.Sin(Time.unscaledTime * pulsesPerSecond * Mathf.PI * 2f) + 1f) * 0.5f;
        pulse *= fade;

        bookIcon.localScale = baseScale * Mathf.Lerp(1f, maxScale, pulse);

        Color tint = Color.Lerp(baseColor, glowColor, pulse * tintStrength);
        tint.a = baseColor.a;
        SetIconColor(tint);

        if (outline != null)
        {
            Color halo = glowColor;
            halo.a = Mathf.Lerp(0f, 0.9f, pulse);
            outline.effectColor = halo;

            float distance = Mathf.Lerp(1f, haloSize, pulse);
            outline.effectDistance = new Vector2(distance, distance);
        }
    }

    private void StartGlow()
    {
        BookController.MarkEntriesSeen();
        glowEndTime = Time.unscaledTime + glowDuration;

        if (glowing)
            return;

        glowing = true;
        if (outline != null)
            outline.enabled = true;

        PlayNewClueSound();
    }

    private void StopGlow()
    {
        glowing = false;
        bookIcon.localScale = baseScale;
        SetIconColor(baseColor);

        if (outline != null)
            outline.enabled = false;
    }

    private void PlayNewClueSound()
    {
        if (newClueSound == null)
            return;

        Camera cam = Camera.main;
        Vector3 position = cam != null ? cam.transform.position : Vector3.zero;
        AudioSource.PlayClipAtPoint(newClueSound, position, soundVolume);
    }

    private void SetIconColor(Color color)
    {
        if (graphic != null)
            graphic.color = color;
        else
            spriteRenderer.color = color;
    }
}