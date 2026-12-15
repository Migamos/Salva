using System;
using System.Collections.Generic;
using UnityEngine;

public class BookController : MonoBehaviour
{
    [Serializable]
    private sealed class Entry
    {
        public string entryID;
        public GameObject image;
        public string[] requiredItemIDs;
    }

    private static readonly HashSet<string> unlockedEntries =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase);

    private static event Action EntriesChanged;

    public static event Action<string> EntryUnlocked;

    public static bool HasUnseenEntries { get; private set; }

    [SerializeField] private Entry[] entries;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetState()
    {
        unlockedEntries.Clear();
        EntriesChanged = null;
        EntryUnlocked = null;
        HasUnseenEntries = false;
    }

    public static void MarkEntriesSeen()
    {
        HasUnseenEntries = false;
    }

    public static void Unlock(string entryID)
    {
        if (string.IsNullOrWhiteSpace(entryID))
            return;

        string id = entryID.Trim();
        if (!unlockedEntries.Add(id))
            return;

        Debug.Log($"Book entry '{id}' unlocked.");
        HasUnseenEntries = true;
        EntryUnlocked?.Invoke(id);
        EntriesChanged?.Invoke();
    }

    public static bool IsUnlocked(string entryID)
    {
        return !string.IsNullOrWhiteSpace(entryID) &&
               unlockedEntries.Contains(entryID.Trim());
    }

    private void Awake()
    {
        if (entries == null)
            return;

        for (int i = 0; i < entries.Length; i++)
        {
            Entry entry = entries[i];
            if (entry == null || string.IsNullOrWhiteSpace(entry.entryID) || entry.image == null)
                Debug.LogError($"Book entry {i} needs an entry ID and an image.", this);
        }
    }

    private void OnEnable()
    {
        EntriesChanged += RefreshImages;
        RefreshImages();
    }

    private void OnDisable()
    {
        EntriesChanged -= RefreshImages;
    }

    private void Update()
    {
        if (entries == null)
            return;

        RefreshImages();

        if (GameManager.collectedItems == null)
            return;

        foreach (Entry entry in entries)
        {
            if (entry == null ||
                string.IsNullOrWhiteSpace(entry.entryID) ||
                IsUnlocked(entry.entryID) ||
                !IsSatisfiedByInventory(entry))
                continue;

            Unlock(entry.entryID);
        }
    }

    private static bool IsSatisfiedByInventory(Entry entry)
    {
        if (entry.requiredItemIDs == null || entry.requiredItemIDs.Length == 0)
            return HasItem(entry.entryID);

        foreach (string requiredID in entry.requiredItemIDs)
        {
            if (!HasItem(requiredID))
                return false;
        }

        return true;
    }

    private static bool HasItem(string itemID)
    {
        if (string.IsNullOrWhiteSpace(itemID))
            return false;

        string id = itemID.Trim();
        return GameManager.collectedItems.Exists(item =>
            item != null &&
            string.Equals(item.itemID, id, StringComparison.OrdinalIgnoreCase));
    }

    private void RefreshImages()
    {
        if (entries == null)
            return;

        foreach (Entry entry in entries)
        {
            if (entry == null || entry.image == null)
                continue;

            bool shouldShow = IsUnlocked(entry.entryID);
            if (entry.image.activeSelf != shouldShow)
                entry.image.SetActive(shouldShow);
        }
    }
}