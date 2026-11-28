using UnityEngine;
using UnityEngine.Rendering;

namespace Gorge.Core
{
    // Плавно гасит солнце/амбит/туман при переходе день↔ночь.
    // Значения дня подхватывает текущие из сцены при старте — ночные задаются в инспекторе.
    public class DayNightLighting : MonoBehaviour
    {
        [SerializeField] Light sun = null;
        [SerializeField] float nightSunIntensity = 0.05f;
        [SerializeField] float nightAmbientIntensity = 0.35f;
        [SerializeField] float nightFogDensity = 0.03f;
        [SerializeField] float fadeSeconds = 6f;

        float _daySun, _dayAmbient, _dayFog;
        float _blend; // 0 = день, 1 = ночь
        GameLoopRunner _runner;

        void Start()
        {
            _runner = FindFirstObjectByType<GameLoopRunner>();
            if (sun == null) sun = RenderSettings.sun;
            if (sun != null) _daySun = sun.intensity;
            _dayAmbient = RenderSettings.ambientIntensity;
            _dayFog = RenderSettings.fogDensity;
        }

        void Update()
        {
            if (_runner == null || sun == null) return;
            bool night = _runner.Phase == GamePhase.Night;
            float target = night ? 1f : 0f;
            if (Mathf.Approximately(_blend, target) == false)
                _blend = Mathf.MoveTowards(_blend, target, Time.deltaTime / fadeSeconds);
            sun.intensity = Mathf.Lerp(_daySun, nightSunIntensity, _blend);
            RenderSettings.ambientIntensity = Mathf.Lerp(_dayAmbient, nightAmbientIntensity, _blend);
            RenderSettings.fogDensity = Mathf.Lerp(_dayFog, nightFogDensity, _blend);
        }
    }
}
