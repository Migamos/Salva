
using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.Events;

public class Shake : MonoBehaviour, IRoomStateParticipant
{
    private struct DropRecord
    {
        public Vector3 position;
        public Quaternion rotation;
        public bool collected;
    }

    private sealed class RoomState
    {
        public bool itemDropped;
        public List<DropRecord> droppedItems;
    }

    public AnimationCurve curve;
    public float duration;
    public float strength;
    public float shakeSpeed;

    [Header("Audio")]
    [SerializeField] private AudioClip shakeSound;
    [SerializeField, Range(0f, 1f)] private float shakeSoundVolume = 1f;

    [Header("Drop")]
    [SerializeField] private GameObject itemToDrop;
    [SerializeField] private Transform dropPoint;
    [SerializeField] private bool dropOnlyOnce = true;
    [SerializeField] private GameObject replacementObject;
    [SerializeField] private AudioClip dropSound;
    [SerializeField, Range(0f, 1f)] private float dropSoundVolume = 1f;
    [SerializeField] private UnityEvent onDropCompleted = new UnityEvent();
    [SerializeField] private bool requireGuardItemBeforeShake;
    [SerializeField] private GuardMovement guardMovement;

    private bool isShaking = false;
    private bool itemDropped = false;
    private AudioSource shakeAudioSource;
    private List<DropRecord> droppedItems = new List<DropRecord>();

    private void Start()
    {
        if (itemToDrop != null && itemToDrop != gameObject && itemToDrop.scene.IsValid())
            itemToDrop.SetActive(false);
    }

    public void StartShake()
    {
        if (!isShaking)
        {
            if (shakeAudioSource == null || !shakeAudioSource.isPlaying)
            {
                shakeAudioSource = PlaySoundAtPosition(
                    shakeSound, shakeSoundVolume, transform.position, "Shake");
            }

            bool showGameOverAfterArrival =
                requireGuardItemBeforeShake && !GameManager.GuardReceivedItem;
            StartCoroutine(Shaking(showGameOverAfterArrival));
        }
    }

    IEnumerator Shaking(bool showGameOverAfterArrival)
    {
        isShaking = true;

        Vector3 startPosition = transform.position;
        float elapsedTime = 0f;
        float shakeDuration = Mathf.Max(duration, 0.01f);
        AnimationCurve shakeCurve = curve != null && curve.length > 0
            ? curve
            : AnimationCurve.EaseInOut(0f, 1f, 1f, 0f);

        while (elapsedTime < shakeDuration)
        {
            elapsedTime += Time.deltaTime;

            float progress = elapsedTime / shakeDuration;
            float shakeStrength = shakeCurve.Evaluate(progress);

            float x = Mathf.PerlinNoise(Time.time * shakeSpeed, 0f) - 0.5f;
            float y = Mathf.PerlinNoise(0f, Time.time * shakeSpeed) - 0.5f;

            Vector3 offset = new Vector3(x, y, 0f) * 2f * strength * shakeStrength;

            transform.position = startPosition + offset;

            yield return null;
        }

        transform.position = startPosition;

        bool didDropItem = false;
        AudioSource dropAudioSource = null;
        if (itemToDrop != null &&
            itemToDrop != replacementObject &&
            (!dropOnlyOnce || !itemDropped))
        {
            Transform spawnPoint = dropPoint != null ? dropPoint : transform;
            var dropRecord = new DropRecord
            {
                position = spawnPoint.position,
                rotation = spawnPoint.rotation
            };
            int dropIndex = droppedItems.Count;
            droppedItems.Add(dropRecord);
            GameObject droppedItem = Instantiate(
                itemToDrop, dropRecord.position, dropRecord.rotation);
            droppedItem.SetActive(true);
            ItemData itemData = droppedItem.GetComponentInChildren<ItemData>(true);
            if (itemData != null)
                itemData.SetDropSource(this, dropIndex);
            itemDropped = true;
            didDropItem = true;
            dropAudioSource = PlaySoundAtPosition(
                dropSound, dropSoundVolume, dropRecord.position, "Drop");
        }

        bool replacedObject = replacementObject != null && replacementObject != gameObject;
        if (replacedObject)
        {
            if (replacementObject.transform.IsChildOf(transform))
                replacementObject.transform.SetParent(null, true);

            replacementObject.SetActive(true);

            foreach (Renderer renderer in GetComponentsInChildren<Renderer>(true))
                renderer.enabled = false;

            foreach (Collider2D collider in GetComponentsInChildren<Collider2D>(true))
                collider.enabled = false;

            if (!didDropItem)
                dropAudioSource = PlaySoundAtPosition(
                    dropSound, dropSoundVolume, replacementObject.transform.position, "Drop");
        }

        if (dropAudioSource != null)
            yield return new WaitWhile(() => dropAudioSource != null && dropAudioSource.isPlaying);

        isShaking = false;

        if (didDropItem || replacedObject)
        {
            onDropCompleted?.Invoke();

            if (requireGuardItemBeforeShake && !showGameOverAfterArrival)
            {
                if (guardMovement == null)
                    Debug.LogError("A GuardMovement is required for the chandelier sequence.", this);
                else
                    guardMovement.MarkChandelierArrivalOnArrival();
            }

            if (showGameOverAfterArrival)
            {
                if (guardMovement == null)
                    Debug.LogError("A GuardMovement is required for the chandelier game-over sequence.", this);
                else
                    guardMovement.ShowGameOverOneSecondAfterArrival();
            }
        }

        if (replacedObject)
        {
            gameObject.SetActive(false);
        }
    }

    private AudioSource PlaySoundAtPosition(
        AudioClip sound,
        float volume,
        Vector3 position,
        string soundType)
    {
        if (sound == null)
            return null;

        if (sound.loadState == AudioDataLoadState.Unloaded &&
            !sound.LoadAudioData())
        {
            Debug.LogError($"Could not load the {soundType.ToLowerInvariant()} sound '{sound.name}'.", this);
            return null;
        }

        if (sound.loadState != AudioDataLoadState.Loaded)
        {
            Debug.LogWarning(
                $"{soundType} sound '{sound.name}' is not loaded yet " +
                $"(state: {sound.loadState}).",
                this);
            return null;
        }

        GameObject soundObject = new GameObject($"{name} {soundType} Sound");
        soundObject.transform.position = position;
        DontDestroyOnLoad(soundObject);

        AudioSource audioSource = soundObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.clip = sound;
        audioSource.volume = volume;
        audioSource.spatialBlend = 1f;
        audioSource.rolloffMode = AudioRolloffMode.Linear;
        audioSource.minDistance = 6f;
        audioSource.maxDistance = 80f;
        audioSource.Play();

        if (audioSource.isPlaying)
            Debug.Log($"{soundType} sound '{sound.name}' is playing.", this);
        else
            Debug.LogWarning($"{soundType} sound '{sound.name}' did not start playing.", this);

        Destroy(soundObject, sound.length);
        return audioSource;
    }

    public object CaptureRoomState()
    {
        return new RoomState
        {
            itemDropped = itemDropped,
            droppedItems = new List<DropRecord>(droppedItems)
        };
    }

    public void RestoreRoomState(object state)
    {
        if (!(state is RoomState savedState))
            return;

        isShaking = false;
        itemDropped = savedState.itemDropped;
        droppedItems = new List<DropRecord>(savedState.droppedItems);

        for (int i = 0; i < droppedItems.Count; i++)
        {
            DropRecord dropRecord = droppedItems[i];
            if (dropRecord.collected)
                continue;

            if (itemToDrop == null)
            {
                Debug.LogError(
                    $"Cannot restore dropped item {i} on '{name}': no item is assigned to drop.",
                    this);
                continue;
            }

            GameObject droppedItem = Instantiate(
                itemToDrop, dropRecord.position, dropRecord.rotation);
            droppedItem.SetActive(true);
            ItemData itemData = droppedItem.GetComponentInChildren<ItemData>(true);
            if (itemData != null)
                itemData.SetDropSource(this, i);
        }
    }

    public void MarkDropCollected(int dropIndex)
    {
        if (dropIndex < 0 || dropIndex >= droppedItems.Count)
            return;

        DropRecord dropRecord = droppedItems[dropIndex];
        dropRecord.collected = true;
        droppedItems[dropIndex] = dropRecord;
    }
}
