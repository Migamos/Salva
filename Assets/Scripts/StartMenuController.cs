using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

public class StartMenuController : MonoBehaviour
{
    [SerializeField] private AudioClip mainSong;

    private VideoPlayer backgroundVideoPlayer;
    private RawImage backgroundVideoImage;
    private RenderTexture backgroundVideoTexture;

    private void Awake()
    {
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

        if (backgroundVideoPlayer.clip == null)
        {
            Debug.LogError("Assign a video clip for the start-menu background.", this);
            return;
        }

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
        SceneManager.LoadScene("Room1");
    }

    public void OnExitClick()
    {
    #if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
    #endif
        Application.Quit();
    }
}
