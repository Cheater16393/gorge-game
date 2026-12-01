using UnityEngine;
using Gorge.Core;

namespace Gorge.UI.Menu
{
    // Применяет GameSettings к Unity. Синглтон уровня приложения —
    // живёт через DontDestroyOnLoad, читает настройки с диска при старте.
    public class SettingsApplier : MonoBehaviour
    {
        public static SettingsApplier Instance { get; private set; }
        public GameSettings Settings { get; private set; }

        // Slice можно запустить без главного меню — тогда создаём сами.
        public static SettingsApplier Ensure()
            => Instance != null ? Instance : new GameObject("SettingsApplier").AddComponent<SettingsApplier>();

        void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            Settings = GameSettings.LoadFrom(Application.persistentDataPath);
            ApplyAll();
        }

        public void ApplyAll()
        {
            AudioListener.volume = Settings.volume;
            LookTuning.Sensitivity = Settings.mouseSensitivity;
            Screen.fullScreen = Settings.fullscreen;
            QualitySettings.shadows = Settings.shadowQuality > 0 ? ShadowQuality.All : ShadowQuality.Disable;
        }

        public void Save()
        {
            Settings.SaveTo(Application.persistentDataPath);
        }
    }
}
