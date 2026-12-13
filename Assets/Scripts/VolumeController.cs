using UnityEngine;
using UnityEngine.UI;

public class VolumeControls : MonoBehaviour
{
    [SerializeField] private Slider volumeSlider;
    [SerializeField] private Button muteButton;
    [SerializeField] private Text volumeText;
    [SerializeField] private GameObject soundOnIcon;
    [SerializeField] private GameObject mutedIcon;

    private void Awake()
    {
        if (volumeSlider == null || muteButton == null)
        {
            Debug.LogError("Assign the volume slider and the mute button.", this);
            enabled = false;
            return;
        }

        volumeSlider.minValue = 0f;
        volumeSlider.maxValue = 1f;
        volumeSlider.wholeNumbers = false;

        volumeSlider.onValueChanged.AddListener(OnSliderChanged);
        muteButton.onClick.AddListener(GameVolume.ToggleMute);
    }

    private void OnEnable()
    {
        if (volumeSlider == null || muteButton == null)
            return;

        GameVolume.Changed += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        GameVolume.Changed -= Refresh;
    }

    private void OnDestroy()
    {
        if (volumeSlider != null)
            volumeSlider.onValueChanged.RemoveListener(OnSliderChanged);

        if (muteButton != null)
            muteButton.onClick.RemoveListener(GameVolume.ToggleMute);
    }

    private void OnSliderChanged(float value)
    {
        GameVolume.SetVolume(value);

        // Moving the slider while muted brings the sound back.
        if (GameVolume.Muted && value > 0f)
            GameVolume.SetMuted(false);
    }

    private void Refresh()
    {
        volumeSlider.SetValueWithoutNotify(GameVolume.Volume);

        if (volumeText != null)
            volumeText.text = $"{Mathf.RoundToInt(GameVolume.Volume * 100f)}/100";

        if (soundOnIcon != null)
            soundOnIcon.SetActive(!GameVolume.Muted);
        if (mutedIcon != null)
            mutedIcon.SetActive(GameVolume.Muted);
    }
}