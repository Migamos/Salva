using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

public class IntroManager : MonoBehaviour
{
    public enum Side
    {
        Left,
        Right
    }

    [Serializable]
    public class DialogueLine
    {
        public Side side;
        public Sprite sprite;
        [TextArea(2, 5)] public string text;
    }

    [Header("Video")]
    [SerializeField] private GameObject videoRoot;
    [SerializeField] private VideoPlayer videoPlayer;
    [SerializeField] private RawImage videoImage;
    [SerializeField] private Button skipVideoButton;
    [SerializeField, Min(0f)] private float skipButtonDelay = 3f;
    [SerializeField] private string webGLVideoFileName = "intro.mp4";

    [Header("Dialogue")]
    [SerializeField] private GameObject dialogueRoot;
    [SerializeField] private Button advanceButton;
    [SerializeField] private Button skipDialogueButton;
    [SerializeField, Min(0)] private int skipDialogueAfterLines = 5;
    [SerializeField] private Image leftPortrait;
    [SerializeField] private Image rightPortrait;
    [SerializeField] private Text dialogueText;
    [SerializeField, Min(1f)] private float charactersPerSecond = 40f;
    [SerializeField, Min(0.01f)] private float portraitScale = 1f;
    [SerializeField] private DialogueLine[] lines;

    [Header("Next scene")]
    [SerializeField] private string nextSceneName = "Room1";

    private RenderTexture videoTexture;
    private AudioSource videoAudioSource;
    private bool videoReady;
    private bool dialogueStarted;
    private bool finished;
    private bool isTyping;
    private int lineIndex = -1;
    private Coroutine typingRoutine;
    private readonly List<AudioSource> pausedSources = new List<AudioSource>();

    private void Awake()
    {
        if (videoRoot == null || videoPlayer == null || videoImage == null ||
            skipVideoButton == null || dialogueRoot == null || advanceButton == null ||
            skipDialogueButton == null || leftPortrait == null || rightPortrait == null ||
            dialogueText == null || string.IsNullOrWhiteSpace(nextSceneName))
        {
            Debug.LogError("Assign every video and dialogue reference and the next scene name.", this);
            enabled = false;
            return;
        }

        if (skipVideoButton == skipDialogueButton)
        {
            Debug.LogError(
                "The video skip button and the dialogue skip button must be two different buttons.",
                this);
            enabled = false;
            return;
        }

        videoRoot.SetActive(true);
        dialogueRoot.SetActive(false);
        skipVideoButton.gameObject.SetActive(false);
        skipDialogueButton.gameObject.SetActive(false);

        skipVideoButton.onClick.AddListener(StartDialogue);
        advanceButton.onClick.AddListener(Advance);
        skipDialogueButton.onClick.AddListener(Finish);

        SetupVideo();
    }

    private void Start()
    {
        if (!videoReady)
        {
            StartDialogue();
            return;
        }

        PauseOtherAudio();
        videoPlayer.Prepare();
    }

    private void PauseOtherAudio()
    {
        foreach (AudioSource source in FindObjectsOfType<AudioSource>())
        {
            if (source == videoAudioSource || !source.isPlaying)
                continue;

            source.Pause();
            pausedSources.Add(source);
        }
    }

    private void ResumeOtherAudio()
    {
        foreach (AudioSource source in pausedSources)
        {
            if (source != null)
                source.UnPause();
        }

        pausedSources.Clear();
    }

    private void SetupVideo()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        if (string.IsNullOrWhiteSpace(webGLVideoFileName))
        {
            Debug.LogError("Assign the video file name (inside StreamingAssets) for WebGL.", this);
            return;
        }

        videoPlayer.source = VideoSource.Url;
        videoPlayer.url = Application.streamingAssetsPath + "/" + webGLVideoFileName;
#else
        if (videoPlayer.clip == null)
        {
            Debug.LogError("Assign a video clip to the VideoPlayer.", this);
            return;
        }
#endif

        videoTexture = new RenderTexture(1920, 1080, 0, RenderTextureFormat.ARGB32)
        {
            name = "Cutscene Video"
        };
        if (!videoTexture.Create())
        {
            Debug.LogError("Could not create the cutscene Render Texture.", this);
            Destroy(videoTexture);
            videoTexture = null;
            return;
        }

        videoAudioSource = videoPlayer.GetComponent<AudioSource>();
        if (videoAudioSource == null)
            videoAudioSource = videoPlayer.gameObject.AddComponent<AudioSource>();
        videoAudioSource.playOnAwake = false;

        videoPlayer.playOnAwake = false;
        videoPlayer.isLooping = false;
        videoPlayer.waitForFirstFrame = true;
        videoPlayer.renderMode = VideoRenderMode.RenderTexture;
        videoPlayer.targetTexture = videoTexture;
        videoPlayer.audioOutputMode = VideoAudioOutputMode.AudioSource;
        videoPlayer.controlledAudioTrackCount = 1;
        videoPlayer.EnableAudioTrack(0, true);
        videoPlayer.SetTargetAudioSource(0, videoAudioSource);

        videoImage.texture = videoTexture;
        videoImage.raycastTarget = false;

        videoPlayer.prepareCompleted += OnVideoPrepared;
        videoPlayer.loopPointReached += OnVideoEnded;
        videoPlayer.errorReceived += OnVideoError;
        videoReady = true;
    }

    private void OnVideoPrepared(VideoPlayer source)
    {
        source.Play();
        StartCoroutine(ShowSkipButtonAfterDelay());
    }

    private IEnumerator ShowSkipButtonAfterDelay()
    {
        yield return new WaitForSecondsRealtime(skipButtonDelay);

        if (!dialogueStarted && !finished)
            skipVideoButton.gameObject.SetActive(true);
    }

    private void OnVideoEnded(VideoPlayer source)
    {
        StartDialogue();
    }

    private void OnVideoError(VideoPlayer source, string message)
    {
        Debug.LogError($"Cutscene video failed: {message}", this);
        StartDialogue();
    }

    private void StartDialogue()
    {
        if (dialogueStarted || finished)
            return;

        dialogueStarted = true;
        videoPlayer.Stop();
        ResumeOtherAudio();
        videoRoot.SetActive(false);
        dialogueRoot.SetActive(true);

        if (lines == null || lines.Length == 0)
        {
            Finish();
            return;
        }

        ShowLine(0);
    }

    private void Update()
    {
        if (dialogueStarted && !finished && Input.GetKeyDown(KeyCode.Space))
            Advance();
    }

    private void Advance()
    {
        if (!dialogueStarted || finished)
            return;

        if (isTyping)
        {
            CompleteTyping();
            return;
        }

        ShowLine(lineIndex + 1);
    }

    private void ShowLine(int index)
    {
        if (index >= lines.Length)
        {
            Finish();
            return;
        }

        lineIndex = index;
        DialogueLine line = lines[index];

        if (lineIndex >= skipDialogueAfterLines &&
            !skipDialogueButton.gameObject.activeSelf)
            skipDialogueButton.gameObject.SetActive(true);

        Image speakerPortrait = line.side == Side.Left ? leftPortrait : rightPortrait;
        Image otherPortrait = line.side == Side.Left ? rightPortrait : leftPortrait;

        otherPortrait.gameObject.SetActive(false);
        ApplyPortraitSprite(speakerPortrait, line.sprite);
        speakerPortrait.gameObject.SetActive(line.sprite != null);

        if (typingRoutine != null)
            StopCoroutine(typingRoutine);
        typingRoutine = StartCoroutine(TypeLine(line.text ?? string.Empty));
    }

    private void ApplyPortraitSprite(Image portrait, Sprite sprite)
    {
        portrait.sprite = sprite;
        if (sprite == null)
            return;

        portrait.preserveAspect = false;
        portrait.SetNativeSize();
        portrait.rectTransform.sizeDelta *= portraitScale;
    }

    private IEnumerator TypeLine(string text)
    {
        isTyping = true;
        dialogueText.text = string.Empty;

        float elapsed = 0f;
        int shown = 0;
        while (shown < text.Length)
        {
            elapsed += Time.deltaTime * charactersPerSecond;
            int target = Mathf.Min(text.Length, (int)elapsed);
            if (target != shown)
            {
                shown = target;
                dialogueText.text = text.Substring(0, shown);
            }

            yield return null;
        }

        isTyping = false;
        typingRoutine = null;
    }

    private void CompleteTyping()
    {
        if (typingRoutine != null)
            StopCoroutine(typingRoutine);

        typingRoutine = null;
        isTyping = false;
        dialogueText.text = lines[lineIndex].text ?? string.Empty;
    }

    private void Finish()
    {
        if (finished)
            return;

        finished = true;
        SceneManager.LoadScene(nextSceneName);
    }

    private void OnDestroy()
    {
        ResumeOtherAudio();

        if (skipVideoButton != null)
            skipVideoButton.onClick.RemoveListener(StartDialogue);
        if (advanceButton != null)
            advanceButton.onClick.RemoveListener(Advance);
        if (skipDialogueButton != null)
            skipDialogueButton.onClick.RemoveListener(Finish);

        if (videoPlayer != null)
        {
            videoPlayer.prepareCompleted -= OnVideoPrepared;
            videoPlayer.loopPointReached -= OnVideoEnded;
            videoPlayer.errorReceived -= OnVideoError;

            if (videoPlayer.targetTexture == videoTexture)
                videoPlayer.targetTexture = null;
        }

        if (videoImage != null && videoImage.texture == videoTexture)
            videoImage.texture = null;

        if (videoTexture != null)
        {
            videoTexture.Release();
            Destroy(videoTexture);
        }
    }
}