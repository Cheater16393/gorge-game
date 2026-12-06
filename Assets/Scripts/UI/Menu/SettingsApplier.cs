using UnityEngine;
using Gorge.Core;

namespace Gorge.UI.Menu
{
    // Applies GameSettings to Unity. Application-level singleton —
    // lives through DontDestroyOnLoad, reads settings from disk at startup.
    public class SettingsApplier : MonoBehaviour
    {
        public static SettingsApplier Instance { get; private set; }
        public GameSettings Settings { get; private set; }

        // Slice can launch without the main menu — then we create it ourselves.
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
            // In URP QualitySettings.shadows is dead — the pipeline asset controls
            // shadows. Distance 0 disables them; the original is remembered once.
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
