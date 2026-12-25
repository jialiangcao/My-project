using System.Collections.Generic;
using System.Linq;
using Game.Player;
using Game.Sounds;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// Mouse sensitivity, resolution, full screen and volume. Used in the start menu and the Esc menu. Unity
    /// itself remembers the resolution and full screen for a built game. In the editor those two do
    /// nothing, because there the Game view decides the size.
    /// </summary>
    public class SettingsPanel : MonoBehaviour
    {
        const float Step = 0.05f;

        [SerializeField] Slider sensitivitySlider;
        [SerializeField] TMP_Text sensitivityText;
        [SerializeField] TMP_Dropdown resolutionDropdown;
        [SerializeField] Toggle fullScreenToggle;
        [SerializeField] Slider volumeSlider, ambienceSlider;
        [SerializeField] TMP_Text volumeText, ambienceText;

        readonly List<Vector2Int> sizes = new();

        void Awake()
        {
            // The slider counts in whole steps, so it always lands on a round number.
            sensitivitySlider.wholeNumbers = true;
            sensitivitySlider.minValue = Mathf.Round(LookSettings.Slowest / Step);
            sensitivitySlider.maxValue = Mathf.Round(LookSettings.Fastest / Step);
            sensitivitySlider.onValueChanged.AddListener(steps =>
            {
                LookSettings.Sensitivity = steps * Step;
                ShowSensitivity();
            });
            SetUpVolume(volumeSlider, volume => SoundSettings.Volume = volume);
            SetUpVolume(ambienceSlider, volume => SoundSettings.Ambience = volume);
            resolutionDropdown.onValueChanged.AddListener(_ => ApplyScreen());
            fullScreenToggle.onValueChanged.AddListener(_ => ApplyScreen());
        }

        // Runs each time it opens, so it always shows what is really in use.
        void OnEnable()
        {
            sensitivitySlider.SetValueWithoutNotify(LookSettings.Sensitivity / Step);
            ShowSensitivity();
            volumeSlider.SetValueWithoutNotify(Mathf.Round(SoundSettings.Volume / Step));
            ambienceSlider.SetValueWithoutNotify(Mathf.Round(SoundSettings.Ambience / Step));
            ShowVolumes();
            fullScreenToggle.SetIsOnWithoutNotify(Screen.fullScreen);
            ListSizes();
        }

        void OnDisable() => PlayerPrefs.Save();

        void ShowSensitivity() => sensitivityText.text = LookSettings.Sensitivity.ToString("0.00");

        void SetUpVolume(Slider slider, System.Action<float> apply)
        {
            slider.wholeNumbers = true;
            slider.minValue = 0f;
            slider.maxValue = Mathf.Round(1f / Step);
            slider.onValueChanged.AddListener(steps =>
            {
                apply(steps * Step);
                ShowVolumes();
            });
        }

        void ShowVolumes()
        {
            volumeText.text = $"{Mathf.RoundToInt(SoundSettings.Volume * 100f)}%";
            ambienceText.text = $"{Mathf.RoundToInt(SoundSettings.Ambience * 100f)}%";
        }

        void ListSizes()
        {
            var current = new Vector2Int(Screen.width, Screen.height);
            sizes.Clear();
            // The screen lists each size once per refresh rate. A window can also have a size of its own.
            sizes.AddRange(Screen.resolutions.Select(size => new Vector2Int(size.width, size.height))
                                 .Append(current).Distinct().OrderByDescending(size => size.x).ThenByDescending(size => size.y));

            resolutionDropdown.ClearOptions();
            resolutionDropdown.AddOptions(sizes.Select(size => $"{size.x} x {size.y}").ToList());
            resolutionDropdown.SetValueWithoutNotify(sizes.IndexOf(current));
        }

        void ApplyScreen()
        {
            Vector2Int size = sizes[resolutionDropdown.value];
            Screen.SetResolution(size.x, size.y, fullScreenToggle.isOn ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
        }
    }
}
