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

        float _baseShadowDistance = -1f;

        public void ApplyAll()
        {
            AudioListener.volume = Settings.volume;
            LookTuning.Sensitivity = Settings.mouseSensitivity;
            Screen.fullScreen = Settings.fullscreen;
            // В URP QualitySettings.shadows мёртв — тенями управляет ассет
            // пайплайна. Дистанция 0 гасит тени; исходную запоминаем один раз.
            var urp = UnityEngine.Rendering.Universal.UniversalRenderPipeline.asset;
            if (urp != null)
            {
                if (_baseShadowDistance < 0f) _baseShadowDistance = urp.shadowDistance;
                urp.shadowDistance = Settings.shadowQuality > 0 ? _baseShadowDistance : 0f;
            }
        }

        public void Save()
        {
            Settings.SaveTo(Application.persistentDataPath);
        }
    }
}
