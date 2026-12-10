using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using IEnumerator = System.Collections.IEnumerator;

public class SceneController : MonoBehaviour
{
    public static SceneController Instance;
    [SerializeField] Animator transitionAnim;
    [SerializeField] private AudioClip mainSong;

    private static string pendingSpawnPointId;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void RegisterSceneLoadedHandler()
    {
        Instance = null;
        pendingSpawnPointId = null;
        RoomStateStore.Clear();
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void Awake()
    {
        MainMusicPlayer.EnsurePlaying(mainSong);

        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void LoadScene(string sceneName)
    {
        RoomStateStore.Capture(SceneManager.GetActiveScene());
        pendingSpawnPointId = null;
        SceneManager.LoadSceneAsync(sceneName);
    }

    public void LoadScene(string sceneName, string spawnPointId)
    {
        if (string.IsNullOrWhiteSpace(spawnPointId))
        {
            Debug.LogError("A spawn point ID is required when loading a scene with a custom arrival point.", this);
            return;
        }

        RoomStateStore.Capture(SceneManager.GetActiveScene());
        pendingSpawnPointId = spawnPointId;
        Debug.Log($"Loading '{sceneName}' with spawn point ID '{spawnPointId}'.", this);
        AsyncOperation loadOperation = SceneManager.LoadSceneAsync(sceneName);
        if (loadOperation == null)
        {
            Debug.LogError($"Could not start loading scene '{sceneName}'.", this);
            pendingSpawnPointId = null;
        }
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        RoomStateStore.RestoreOrInitialize(scene);

        if (string.IsNullOrEmpty(pendingSpawnPointId))
            return;

        string spawnPointId = pendingSpawnPointId;
        pendingSpawnPointId = null;
        Debug.Log($"Scene '{scene.name}' loaded; resolving spawn point '{spawnPointId}'.");

        PlayerSpawnPoint spawnPoint = null;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (PlayerSpawnPoint candidate in root.GetComponentsInChildren<PlayerSpawnPoint>(true))
            {
                if (candidate.SpawnPointId != spawnPointId)
                    continue;

                if (spawnPoint != null)
                {
                    Debug.LogError($"More than one spawn point with ID '{spawnPointId}' exists in scene '{scene.name}'.");
                    return;
                }

                spawnPoint = candidate;
            }
        }

        if (spawnPoint == null)
        {
            Debug.LogError($"No spawn point with ID '{spawnPointId}' exists in scene '{scene.name}'.");
            return;
        }

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null)
        {
            Debug.LogError($"Cannot place the player after loading '{scene.name}': no GameObject has the Player tag.");
            return;
        }

        player.transform.position = spawnPoint.transform.position;
        Debug.Log(
            $"Placed Player at spawn point '{spawnPointId}' in '{scene.name}'. " +
            $"Player position: {player.transform.position}; marker position: {spawnPoint.transform.position}.",
            player);
    }

    internal static void ClearRoomStates()
    {
        RoomStateStore.Clear();
    }

    IEnumerator LoadLevel()
    {   
        transitionAnim.SetTrigger("End");
        yield return new WaitForSeconds(1); // Wait for the transition animation to complete
        SceneManager.LoadSceneAsync(SceneManager.GetActiveScene().buildIndex + 1);
        transitionAnim.SetTrigger("Start");
    }

}

public interface IRoomStateParticipant
{
    object CaptureRoomState();
    void RestoreRoomState(object state);
}

internal static class RoomStateStore
{
    private sealed class SceneSnapshot
    {
        public readonly HashSet<string> originalObjectPaths = new HashSet<string>();
        public Dictionary<string, GameObjectSnapshot> savedObjects =
            new Dictionary<string, GameObjectSnapshot>();
        public bool hasSavedState;
    }

    private sealed class GameObjectSnapshot
    {
        public bool exists = true;
        public bool activeSelf;
        public Vector3 localPosition;
        public Quaternion localRotation;
        public Vector3 localScale;
        public readonly List<ParticipantSnapshot> participants =
            new List<ParticipantSnapshot>();
    }

    private sealed class ParticipantSnapshot
    {
        public string key;
        public object state;
    }

    private static readonly Dictionary<string, SceneSnapshot> snapshots =
        new Dictionary<string, SceneSnapshot>();

    public static void Clear()
    {
        snapshots.Clear();
    }

    public static void Capture(Scene scene)
    {
        if (!scene.IsValid())
            return;

        Dictionary<string, GameObject> currentObjects = GetSceneObjects(scene);
        if (!snapshots.TryGetValue(scene.name, out SceneSnapshot sceneSnapshot))
        {
            sceneSnapshot = new SceneSnapshot();
            foreach (string path in currentObjects.Keys)
                sceneSnapshot.originalObjectPaths.Add(path);
            snapshots.Add(scene.name, sceneSnapshot);
        }

        var savedObjects = new Dictionary<string, GameObjectSnapshot>();
        foreach (string path in sceneSnapshot.originalObjectPaths)
        {
            if (currentObjects.TryGetValue(path, out GameObject gameObject))
                savedObjects.Add(path, CaptureObject(gameObject));
            else
                savedObjects.Add(path, new GameObjectSnapshot { exists = false });
        }

        sceneSnapshot.savedObjects = savedObjects;
        sceneSnapshot.hasSavedState = true;
    }

    public static void RestoreOrInitialize(Scene scene)
    {
        if (!scene.IsValid())
            return;

        if (!snapshots.TryGetValue(scene.name, out SceneSnapshot sceneSnapshot))
        {
            sceneSnapshot = new SceneSnapshot();
            foreach (string path in GetSceneObjects(scene).Keys)
                sceneSnapshot.originalObjectPaths.Add(path);
            snapshots.Add(scene.name, sceneSnapshot);
            return;
        }

        if (!sceneSnapshot.hasSavedState)
            return;

        Dictionary<string, GameObject> currentObjects = GetSceneObjects(scene);
        var orderedSnapshots = new List<KeyValuePair<string, GameObjectSnapshot>>(
            sceneSnapshot.savedObjects);
        orderedSnapshots.Sort((left, right) =>
            GetPathDepth(left.Key).CompareTo(GetPathDepth(right.Key)));

        foreach (KeyValuePair<string, GameObjectSnapshot> entry in orderedSnapshots)
        {
            if (!currentObjects.TryGetValue(entry.Key, out GameObject gameObject))
            {
                if (entry.Value.exists)
                    Debug.LogWarning(
                        $"Cannot restore room object '{entry.Key}' in scene '{scene.name}'; " +
                        "its hierarchy path changed.");
                continue;
            }

            if (!entry.Value.exists)
            {
                gameObject.SetActive(false);
                continue;
            }

            Transform objectTransform = gameObject.transform;
            objectTransform.localPosition = entry.Value.localPosition;
            objectTransform.localRotation = entry.Value.localRotation;
            objectTransform.localScale = entry.Value.localScale;
            gameObject.SetActive(entry.Value.activeSelf);
            RestoreParticipants(gameObject, entry.Value.participants);
        }
    }

    private static GameObjectSnapshot CaptureObject(GameObject gameObject)
    {
        Transform objectTransform = gameObject.transform;
        var snapshot = new GameObjectSnapshot
        {
            activeSelf = gameObject.activeSelf,
            localPosition = objectTransform.localPosition,
            localRotation = objectTransform.localRotation,
            localScale = objectTransform.localScale
        };

        var typeIndices = new Dictionary<Type, int>();
        foreach (Component component in gameObject.GetComponents<Component>())
        {
            if (component == null)
                continue;

            Type componentType = component.GetType();
            typeIndices.TryGetValue(componentType, out int componentIndex);
            typeIndices[componentType] = componentIndex + 1;

            if (component is IRoomStateParticipant participant)
            {
                snapshot.participants.Add(new ParticipantSnapshot
                {
                    key = componentType.AssemblyQualifiedName + "#" + componentIndex,
                    state = participant.CaptureRoomState()
                });
            }
        }

        return snapshot;
    }

    private static void RestoreParticipants(
        GameObject gameObject,
        List<ParticipantSnapshot> participantSnapshots)
    {
        var participants = new Dictionary<string, IRoomStateParticipant>();
        var typeIndices = new Dictionary<Type, int>();
        foreach (Component component in gameObject.GetComponents<Component>())
        {
            if (component == null)
                continue;

            Type componentType = component.GetType();
            typeIndices.TryGetValue(componentType, out int componentIndex);
            typeIndices[componentType] = componentIndex + 1;

            if (component is IRoomStateParticipant participant)
            {
                string key = componentType.AssemblyQualifiedName + "#" + componentIndex;
                participants[key] = participant;
            }
        }

        foreach (ParticipantSnapshot snapshot in participantSnapshots)
        {
            if (participants.TryGetValue(snapshot.key, out IRoomStateParticipant participant))
                participant.RestoreRoomState(snapshot.state);
        }
    }

    private static Dictionary<string, GameObject> GetSceneObjects(Scene scene)
    {
        var objects = new Dictionary<string, GameObject>();
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Transform objectTransform in root.GetComponentsInChildren<Transform>(true))
            {
                string path = GetHierarchyPath(objectTransform);
                if (objects.ContainsKey(path))
                    Debug.LogError(
                        $"Duplicate room-state hierarchy path '{path}' in scene '{scene.name}'.");
                else
                    objects.Add(path, objectTransform.gameObject);
            }
        }

        return objects;
    }

    private static string GetHierarchyPath(Transform objectTransform)
    {
        var segments = new Stack<string>();
        for (Transform current = objectTransform; current != null; current = current.parent)
        {
            int sameNameIndex = 0;
            if (current.parent != null)
            {
                for (int i = 0; i < current.GetSiblingIndex(); i++)
                {
                    if (current.parent.GetChild(i).name == current.name)
                        sameNameIndex++;
                }
            }
            else
            {
                foreach (GameObject root in current.gameObject.scene.GetRootGameObjects())
                {
                    if (root.transform == current)
                        break;

                    if (root.name == current.name)
                        sameNameIndex++;
                }
            }

            segments.Push(current.name + "[" + sameNameIndex + "]");
        }

        return string.Join("/", segments.ToArray());
    }

    private static int GetPathDepth(string path)
    {
        int depth = 1;
        foreach (char character in path)
        {
            if (character == '/')
                depth++;
        }

        return depth;
    }
}
