using System;
using UnityEngine;

public static class GameVolume
{
    private const string VolumeKey = "MasterVolume";
    private const string MutedKey = "MasterMuted";

    public static float Volume { get; private set; } = 1f;
    public static bool Muted { get; private set; }

    public static event Action Changed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Load()
    {
        Volume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, 1f));
        Muted = PlayerPrefs.GetInt(MutedKey, 0) == 1;
        Apply();
    }

    public static void SetVolume(float volume)
    {
        Volume = Mathf.Clamp01(volume);
        PlayerPrefs.SetFloat(VolumeKey, Volume);
        Apply();
    }

    public static void SetMuted(bool muted)
    {
        Muted = muted;
        PlayerPrefs.SetInt(MutedKey, muted ? 1 : 0);
        Apply();
    }

    public static void ToggleMute()
    {
        SetMuted(!Muted);
    }

    private static void Apply()
    {
        // Squared so the slider feels more even to the ear than a linear value.
        AudioListener.volume = Muted ? 0f : Volume * Volume;
        Changed?.Invoke();
    }
}
