using UnityEngine;

internal static class MainMusicPlayer
{
    private static AudioSource musicSource;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset()
    {
        musicSource = null;
    }

    public static void EnsurePlaying(AudioClip musicClip)
    {
        if (musicSource != null)
            return;

        if (musicClip == null)
        {
            Debug.LogError("Assign the main music AudioClip.");
            return;
        }

        GameObject musicObject = new GameObject("Main Music");
        UnityEngine.Object.DontDestroyOnLoad(musicObject);

        musicSource = musicObject.AddComponent<AudioSource>();
        musicSource.volume = 0.05f;
        musicSource.clip = musicClip;
        musicSource.loop = true;
        musicSource.playOnAwake = false;
        musicSource.spatialBlend = 0f;
        musicSource.Play();
    }
}
