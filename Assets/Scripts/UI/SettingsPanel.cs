using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SettingsPanel : MonoBehaviour
{
    [SerializeField] private Slider masterVolumeSlider;
    [SerializeField] private TMP_Text masterVolumeLabel;
    [SerializeField] private TMP_Dropdown qualityDropdown;

    private bool _suppressCallbacks;

    private void OnEnable()
    {
        BindControls();
        RefreshFromPrefs();
    }

    private void OnDisable()
    {
        UnbindControls();
    }

    private void BindControls()
    {
        if (masterVolumeSlider != null)
            masterVolumeSlider.onValueChanged.AddListener(OnMasterVolumeChanged);

        if (qualityDropdown != null)
            qualityDropdown.onValueChanged.AddListener(OnQualityChanged);
    }

    private void UnbindControls()
    {
        if (masterVolumeSlider != null)
            masterVolumeSlider.onValueChanged.RemoveListener(OnMasterVolumeChanged);

        if (qualityDropdown != null)
            qualityDropdown.onValueChanged.RemoveListener(OnQualityChanged);
    }

    private void RefreshFromPrefs()
    {
        _suppressCallbacks = true;

        float volume = GameSettings.GetMasterVolume();
        if (masterVolumeSlider != null)
        {
            masterVolumeSlider.minValue = 0f;
            masterVolumeSlider.maxValue = 1f;
            masterVolumeSlider.SetValueWithoutNotify(volume);
        }

        UpdateVolumeLabel(volume);

        if (qualityDropdown != null)
        {
            string[] names = GameSettings.GetQualityNames();
            qualityDropdown.ClearOptions();
            var options = new List<TMP_Dropdown.OptionData>(names.Length);
            for (int i = 0; i < names.Length; i++)
                options.Add(new TMP_Dropdown.OptionData(names[i]));
            qualityDropdown.AddOptions(options);
            qualityDropdown.SetValueWithoutNotify(GameSettings.GetQualityLevel());
            qualityDropdown.RefreshShownValue();
        }

        _suppressCallbacks = false;
    }

    private void OnMasterVolumeChanged(float value)
    {
        if (_suppressCallbacks)
            return;

        GameSettings.SetMasterVolume(value);
        UpdateVolumeLabel(value);
    }

    private void OnQualityChanged(int index)
    {
        if (_suppressCallbacks)
            return;

        GameSettings.SetQualityLevel(index);
    }

    private void UpdateVolumeLabel(float volume)
    {
        if (masterVolumeLabel == null)
            return;

        masterVolumeLabel.text = $"Master volume: {Mathf.RoundToInt(volume * 100f)}%";
    }
}
