using UnityEngine;

public class NextRoom : MonoBehaviour
{
    private enum ProgressionRequirement
    {
        None,
        GuardReceivedItemAndReachedChandelier,
        CorrectBookOrder
    }

    [SerializeField] string levelName;
    [SerializeField] private string spawnPointId;
    [SerializeField] private ProgressionRequirement progressionRequirement;
    [SerializeField] private BookPuzzleController bookPuzzleController;
    [SerializeField] private AudioClip unlockSound;
    [SerializeField, Range(0f, 1f)] private float unlockVolume = 1f;
    private bool transitionStarted;
    private bool isUnlocked = true;
    private bool unlockSoundPlayed;

    private void Awake()
    {
        if (progressionRequirement == ProgressionRequirement.None)
            return;

        isUnlocked = false;
        Collider2D doorCollider = GetComponent<Collider2D>();
        if (doorCollider == null)
            Debug.LogError("A collider is required for the locked room exit.", this);
        else
            doorCollider.enabled = false;
    }

    private void Update()
    {
        if (progressionRequirement == ProgressionRequirement.None ||
            isUnlocked || !CanProgress())
            return;

        Debug.Log($"Unlock requirements met for door '{name}'.", this);
        Unlock();
    }

    public void Unlock()
    {
        Collider2D doorCollider = GetComponent<Collider2D>();
        if (doorCollider == null)
        {
            Debug.LogError("A collider is required to unlock this room exit.", this);
            return;
        }

        isUnlocked = true;
        doorCollider.enabled = true;
        Debug.Log($"Door '{name}' unlocked.", this);

        if (unlockSoundPlayed)
            return;

        unlockSoundPlayed = true;
        if (unlockSound == null)
        {
            Debug.LogWarning("Assign an unlock sound to this room exit.", this);
            return;
        }

        if (unlockSound.loadState == AudioDataLoadState.Unloaded &&
            !unlockSound.LoadAudioData())
        {
            Debug.LogError($"Could not load the unlock sound '{unlockSound.name}'.", this);
            return;
        }

        if (unlockSound.loadState != AudioDataLoadState.Loaded)
        {
            Debug.LogWarning(
                $"Unlock sound '{unlockSound.name}' is not loaded yet " +
                $"(state: {unlockSound.loadState}).",
                this);
            return;
        }

        GameObject soundObject = new GameObject($"{name} Unlock Sound");
        soundObject.transform.position = transform.position;
        DontDestroyOnLoad(soundObject);

        AudioSource audioSource = soundObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.clip = unlockSound;
        audioSource.volume = unlockVolume;
        audioSource.spatialBlend = 1f;
        audioSource.rolloffMode = AudioRolloffMode.Linear;
        audioSource.minDistance = 6f;
        audioSource.maxDistance = 80f;
        audioSource.Play();

        if (audioSource.isPlaying)
            Debug.Log($"Door unlock sound '{unlockSound.name}' is playing.", this);
        else
            Debug.LogWarning($"Door unlock sound '{unlockSound.name}' did not start playing.", this);

        Destroy(soundObject, unlockSound.length);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!collision.CompareTag("Player") || transitionStarted || !isUnlocked)
            return;

        if (!CanProgress())
            return;

        transitionStarted = true;
        Debug.Log($"Door '{name}' loading '{levelName}' with spawn point ID '{spawnPointId}'.", this);
        if (!string.IsNullOrWhiteSpace(spawnPointId))
            SceneController.Instance.LoadScene(levelName, spawnPointId);
        else
            SceneController.Instance.LoadScene(levelName);
    }

    private bool CanProgress()
    {
        switch (progressionRequirement)
        {
            case ProgressionRequirement.None:
                return true;
            case ProgressionRequirement.GuardReceivedItemAndReachedChandelier:
                return GameManager.GuardReceivedItem && GameManager.GuardReachedChandelier;
            case ProgressionRequirement.CorrectBookOrder:
                if (bookPuzzleController == null)
                {
                    Debug.LogError("Assign the book puzzle controller for this room exit.", this);
                    return false;
                }

                return bookPuzzleController.HasCorrectBookOrder;
            default:
                Debug.LogError($"Unknown progression requirement '{progressionRequirement}'.", this);
                return false;
        }
    }
}
