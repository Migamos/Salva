using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class PauseMenuController : MonoBehaviour
{
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameObject optionsPanel;
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button optionsButton;
    [SerializeField] private Button optionsBackButton;
    [SerializeField] private Button backToMenuButton;
    [SerializeField] private Button exitButton;
    [SerializeField] private string startMenuSceneName = "StartMenu";
    [SerializeField] private GameObject[] hideWhilePaused;

    private bool[] hiddenWasActive;

    public static bool IsPaused { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetState()
    {
        IsPaused = false;
    }

    private void Awake()
    {
        if (pausePanel == null || optionsPanel == null ||
            resumeButton == null || optionsButton == null ||
            optionsBackButton == null || backToMenuButton == null ||
            exitButton == null)
        {
            Debug.LogError("Assign every panel and button of the pause menu.", this);
            enabled = false;
            return;
        }

        if (hideWhilePaused != null)
        {
            foreach (GameObject hidden in hideWhilePaused)
            {
                if (hidden != null && !CanHide(hidden))
                    Debug.LogError(
                        $"'{hidden.name}' contains the pause menu, so it can't be hidden while paused.",
                        this);
            }
        }

        pausePanel.SetActive(false);
        optionsPanel.SetActive(false);

        resumeButton.onClick.AddListener(Resume);
        optionsButton.onClick.AddListener(OpenOptions);
        optionsBackButton.onClick.AddListener(CloseOptions);
        backToMenuButton.onClick.AddListener(BackToMenu);
        exitButton.onClick.AddListener(ExitGame);
    }

    private void Update()
    {
        if (!Input.GetKeyDown(KeyCode.Escape))
            return;

        if (IsPaused)
        {
            if (optionsPanel.activeSelf)
                CloseOptions();
            else
                Resume();
            return;
        }

        if (CanPause())
            Pause();
    }

    private bool CanPause()
    {
        return !GameOverController.IsGameOver &&
               !OpenCloseToggle.IsWorldInteractionBlocked &&
               !ZoomImageTarget.IsViewerOpen &&
               !BookPuzzleController.IsPuzzleOpen;
    }

    public void Pause()
    {
        if (IsPaused)
            return;

        IsPaused = true;
        Time.timeScale = 0f;
        HideObjects();
        optionsPanel.SetActive(false);
        pausePanel.SetActive(true);
    }

    public void Resume()
    {
        if (!IsPaused)
            return;

        IsPaused = false;
        Time.timeScale = 1f;
        optionsPanel.SetActive(false);
        pausePanel.SetActive(false);
        RestoreObjects();
    }

    private bool CanHide(GameObject target)
    {
        return target != gameObject && !pausePanel.transform.IsChildOf(target.transform);
    }

    private void HideObjects()
    {
        if (hideWhilePaused == null)
            return;

        hiddenWasActive = new bool[hideWhilePaused.Length];
        for (int i = 0; i < hideWhilePaused.Length; i++)
        {
            GameObject target = hideWhilePaused[i];
            if (target == null || !CanHide(target))
                continue;

            hiddenWasActive[i] = target.activeSelf;
            target.SetActive(false);
        }
    }

    private void RestoreObjects()
    {
        if (hideWhilePaused == null || hiddenWasActive == null)
            return;

        for (int i = 0; i < hideWhilePaused.Length && i < hiddenWasActive.Length; i++)
        {
            GameObject target = hideWhilePaused[i];
            if (target != null && CanHide(target))
                target.SetActive(hiddenWasActive[i]);
        }

        hiddenWasActive = null;
    }

    public void OpenOptions()
    {
        optionsPanel.SetActive(true);
    }

    public void CloseOptions()
    {
        optionsPanel.SetActive(false);
    }

    public void BackToMenu()
    {
        IsPaused = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene(startMenuSceneName);
    }

    public void ExitGame()
    {
        IsPaused = false;
        Time.timeScale = 1f;
    #if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
    #endif
        Application.Quit();
    }

    private void OnDestroy()
    {
        if (IsPaused)
        {
            IsPaused = false;
            Time.timeScale = 1f;
        }

        if (resumeButton != null)
            resumeButton.onClick.RemoveListener(Resume);
        if (optionsButton != null)
            optionsButton.onClick.RemoveListener(OpenOptions);
        if (optionsBackButton != null)
            optionsBackButton.onClick.RemoveListener(CloseOptions);
        if (backToMenuButton != null)
            backToMenuButton.onClick.RemoveListener(BackToMenu);
        if (exitButton != null)
            exitButton.onClick.RemoveListener(ExitGame);
    }
}