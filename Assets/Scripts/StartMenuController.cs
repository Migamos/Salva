using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

public class StartMenuController : MonoBehaviour
{
    [SerializeField] private AudioClip mainSong;
    [SerializeField] private GameObject creditsPanel;
    [SerializeField] private Button creditsBackButton;
    [SerializeField] private GameObject optionsPanel;
    [SerializeField] private Button optionsBackButton;
    [SerializeField] private string webGLVideoFileName = "menu.mp4";

    private VideoPlayer backgroundVideoPlayer;
    private RawImage backgroundVideoImage;
    private RenderTexture backgroundVideoTexture;

    private void Awake()
    {
        if (creditsPanel != null)
            creditsPanel.SetActive(false);
        else
            Debug.LogError("Assign the credits panel in the Inspector.", this);

        if (creditsBackButton != null)
            creditsBackButton.onClick.AddListener(CloseCredits);
        else
            Debug.LogError("Assign the credits back button in the Inspector.", this);

        if (optionsPanel != null)
            optionsPanel.SetActive(false);
        else
            Debug.LogError("Assign the options panel in the Inspector.", this);

        if (optionsBackButton != null)
            optionsBackButton.onClick.AddListener(CloseOptions);
        else
            Debug.LogError("Assign the options back button in the Inspector.", this);

        MainMusicPlayer.EnsurePlaying(mainSong);

        backgroundVideoPlayer = GetComponentInChildren<VideoPlayer>(true);
        if (backgroundVideoPlayer == null)
        {
            Debug.LogError("Assign a VideoPlayer for the start-menu background.", this);
            return;
        }

        backgroundVideoImage = backgroundVideoPlayer.GetComponent<RawImage>();
        if (backgroundVideoImage == null)
        {
            Debug.LogError("The start-menu background VideoPlayer needs a RawImage.", this);
            return;
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        if (string.IsNullOrWhiteSpace(webGLVideoFileName))
        {
            Debug.LogError("Assign the video file name (inside StreamingAssets) for WebGL.", this);
            return;
        }

        backgroundVideoPlayer.source = VideoSource.Url;
        backgroundVideoPlayer.url = Application.streamingAssetsPath + "/" + webGLVideoFileName;
#else
        if (backgroundVideoPlayer.clip == null)
        {
            Debug.LogError("Assign a video clip for the start-menu background.", this);
            return;
        }
#endif

        backgroundVideoTexture = new RenderTexture(1920, 1080, 0, RenderTextureFormat.ARGB32)
        {
            name = "Start Menu Background Video"
        };
        if (!backgroundVideoTexture.Create())
        {
            Debug.LogError("Could not create the start-menu video Render Texture.", this);
            Destroy(backgroundVideoTexture);
            backgroundVideoTexture = null;
            return;
        }

        backgroundVideoPlayer.playOnAwake = false;
        backgroundVideoPlayer.renderMode = VideoRenderMode.RenderTexture;
        backgroundVideoPlayer.targetTexture = backgroundVideoTexture;
        backgroundVideoPlayer.isLooping = true;
        backgroundVideoPlayer.waitForFirstFrame = true;
        backgroundVideoPlayer.skipOnDrop = false;
        backgroundVideoPlayer.sendFrameReadyEvents = true;
        backgroundVideoPlayer.prepareCompleted += OnBackgroundVideoPrepared;
        backgroundVideoPlayer.frameReady += OnBackgroundVideoFrameReady;
        backgroundVideoPlayer.errorReceived += OnBackgroundVideoError;
        backgroundVideoImage.raycastTarget = false;
        backgroundVideoImage.transform.SetAsFirstSibling();
        backgroundVideoPlayer.Prepare();
    }

    private void Update()
    {
        if (!Input.GetKeyDown(KeyCode.Escape))
            return;

        if (optionsPanel != null && optionsPanel.activeSelf)
            CloseOptions();
        else if (creditsPanel != null && creditsPanel.activeSelf)
            CloseCredits();
    }

    private void OnBackgroundVideoPrepared(VideoPlayer source)
    {
        source.Play();
    }

    private void OnBackgroundVideoFrameReady(VideoPlayer source, long frameIndex)
    {
        source.frameReady -= OnBackgroundVideoFrameReady;
        source.sendFrameReadyEvents = false;

        if (backgroundVideoImage != null)
        {
            backgroundVideoImage.texture = backgroundVideoTexture;
            backgroundVideoImage.enabled = true;
        }
    }

    private void OnBackgroundVideoError(VideoPlayer source, string message)
    {
        Debug.LogError($"Start-menu background video failed: {message}", this);
    }

    private void OnDestroy()
    {
        if (creditsBackButton != null)
            creditsBackButton.onClick.RemoveListener(CloseCredits);

        if (optionsBackButton != null)
            optionsBackButton.onClick.RemoveListener(CloseOptions);

        if (backgroundVideoPlayer != null)
        {
            backgroundVideoPlayer.prepareCompleted -= OnBackgroundVideoPrepared;
            backgroundVideoPlayer.frameReady -= OnBackgroundVideoFrameReady;
            backgroundVideoPlayer.errorReceived -= OnBackgroundVideoError;
        }

        if (backgroundVideoPlayer != null && backgroundVideoPlayer.targetTexture == backgroundVideoTexture)
            backgroundVideoPlayer.targetTexture = null;

        if (backgroundVideoImage != null && backgroundVideoImage.texture == backgroundVideoTexture)
            backgroundVideoImage.texture = null;

        if (backgroundVideoTexture != null)
        {
            backgroundVideoTexture.Release();
            Destroy(backgroundVideoTexture);
        }
    }

    public void OnStartClick()
    {
        SceneManager.LoadScene("Intro");
    }

    public void OpenCredits()
    {
        if (creditsPanel == null)
        {
            Debug.LogError("Assign the credits panel in the Inspector.", this);
            return;
        }

        CloseOptions();
        creditsPanel.SetActive(true);
    }

    public void CloseCredits()
    {
        if (creditsPanel != null)
            creditsPanel.SetActive(false);
    }

    public void OpenOptions()
    {
        if (optionsPanel == null)
        {
            Debug.LogError("Assign the options panel in the Inspector.", this);
            return;
        }

        CloseCredits();
        optionsPanel.SetActive(true);
    }

    public void CloseOptions()
    {
        if (optionsPanel != null)
            optionsPanel.SetActive(false);
    }

    public void OnExitClick()
    {
    #if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
    #endif
        Application.Quit();
    }
}