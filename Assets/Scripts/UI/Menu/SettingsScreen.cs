using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Gorge.UI.Menu
{
    // Настройки: громкость, чувствительность, полный экран, тени.
    // Применение сразу, сохранение при закрытии экрана (кнопка назад).
    public class SettingsScreen : MonoBehaviour
    {
        [SerializeField] ScreenManager screens = null;
        [SerializeField] Slider volumeSlider = null;
        [SerializeField] Slider sensitivitySlider = null;
        [SerializeField] Toggle fullscreenToggle = null;
        [SerializeField] Toggle shadowsToggle = null;

        void OnEnable()
        {
            var s = SettingsApplier.Instance != null ? SettingsApplier.Instance.Settings : null;
            if (s == null) return;
            if (volumeSlider != null) volumeSlider.value = s.volume;
            if (sensitivitySlider != null) sensitivitySlider.value = s.mouseSensitivity;
            if (fullscreenToggle != null) fullscreenToggle.isOn = s.fullscreen;
            if (shadowsToggle != null) shadowsToggle.isOn = s.shadowQuality > 0;
        }

        public void OnVolumeChanged(float v) => Mutate(s => s.volume = v);
        public void OnSensitivityChanged(float v) => Mutate(s => s.mouseSensitivity = v);
        public void OnFullscreenChanged(bool v) => Mutate(s => s.fullscreen = v);
        public void OnShadowsChanged(bool v) => Mutate(s => s.shadowQuality = v ? 1 : 0);

        void Mutate(System.Action<Gorge.Core.GameSettings> edit)
        {
            var applier = SettingsApplier.Instance;
            if (applier == null) return;
            edit(applier.Settings);
            applier.ApplyAll();
        }

        public void OnBack()
        {
            if (SettingsApplier.Instance != null) SettingsApplier.Instance.Save();
            if (screens != null) screens.Show("MainMenu");
            else gameObject.SetActive(false);
        }
    }
}
