using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameOverController : MonoBehaviour
{
    private static GameOverController instance;

    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private Button restartButton;
    private CanvasGroup screenCanvasGroup;

    public static bool IsGameOver { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetState()
    {
        instance = null;
        IsGameOver = false;
    }

    private void Awake()
    {
        if (gameOverPanel == null || restartButton == null)
        {
            Debug.LogError("Assign the game-over panel and restart button.", this);
            return;
        }

        instance = this;
        screenCanvasGroup = GetComponent<CanvasGroup>();
        if (screenCanvasGroup == null)
            screenCanvasGroup = gameObject.AddComponent<CanvasGroup>();

        screenCanvasGroup.alpha = 0f;
        screenCanvasGroup.interactable = false;
        screenCanvasGroup.blocksRaycasts = false;
        gameOverPanel.SetActive(false);
        restartButton.onClick.AddListener(Restart);
    }

    public static void ShowGameOver()
    {
        if (instance == null)
        {
            Debug.LogError("No configured GameOverController exists in the active scene.");
            return;
        }

        instance.gameOverPanel.SetActive(true);
        instance.screenCanvasGroup.alpha = 1f;
        instance.screenCanvasGroup.interactable = true;
        instance.screenCanvasGroup.blocksRaycasts = true;
        IsGameOver = true;
        Time.timeScale = 0f;
    }

    private static void Restart()
    {
        Time.timeScale = 1f;
        GameManager.ResetGameProgress();
        RoomStateStore.Clear();
        IsGameOver = false;
        instance = null;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
