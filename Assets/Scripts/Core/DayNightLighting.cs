using UnityEngine;
using UnityEngine.Rendering;

namespace Gorge.Core
{
    // Плавно гасит солнце/амбиент/туман при переходе день↔ночь.
    // Днём (_blend == 0) ничего не пишет — только запоминает текущие значения:
    // туман выставляет SessionObjectsGate уже после старта сцены (соло/кооп),
    // и затирать его своим снимком из Start нельзя. Ночные значения — доли
    // от дневных, поэтому кооп остаётся прозрачнее соло и ночью.
    public class DayNightLighting : MonoBehaviour
    {
        [SerializeField] Light sun = null;
        [SerializeField] float nightSunIntensity = 0.05f;
        // Множитель цвета Flat-амбиента ночью (ambientIntensity во Flat не работает).
        [SerializeField] float nightAmbientMultiplier = 0.35f;
        [SerializeField] float nightFogMultiplier = 1.4f;
        // Цвет тумана и фона камер (они совпадают): ночью небо темнеет вместе с землёй.
        [SerializeField] float nightSkyMultiplier = 0.3f;
        [SerializeField] float fadeSeconds = 6f;

        float _daySun, _dayFog;
        Color _dayAmbient, _daySky;
        float _blend; // 0 = день, 1 = ночь
        GameLoopRunner _runner;

        void Start()
        {
            _runner = FindFirstObjectByType<GameLoopRunner>();
            if (sun == null) sun = RenderSettings.sun;
            RememberDay();
        }

        void RememberDay()
        {
            if (sun != null) _daySun = sun.intensity;
            _dayAmbient = RenderSettings.ambientLight;
            _dayFog = RenderSettings.fogDensity;
            _daySky = RenderSettings.fogColor;
        }

        void Update()
        {
            if (_runner == null || sun == null) return;
            float target = _runner.Phase == GamePhase.Night ? 1f : 0f;

            if (_blend <= 0f && target <= 0f)
            {
                RememberDay(); // день: значения сцены и SessionObjectsGate — главные
                return;
            }

            _blend = Mathf.MoveTowards(_blend, target, Time.deltaTime / fadeSeconds);
            sun.intensity = Mathf.Lerp(_daySun, nightSunIntensity, _blend);
            var amb = Color.Lerp(_dayAmbient, _dayAmbient * nightAmbientMultiplier, _blend);
            amb.a = _dayAmbient.a;
            RenderSettings.ambientLight = amb;
            RenderSettings.fogDensity = Mathf.Lerp(_dayFog, _dayFog * nightFogMultiplier, _blend);
            var sky = Color.Lerp(_daySky, _daySky * nightSkyMultiplier, _blend);
            sky.a = 1f;
            RenderSettings.fogColor = sky;
            foreach (var cam in Camera.allCameras)
                if (cam.clearFlags == CameraClearFlags.SolidColor) cam.backgroundColor = sky;
        }
    }
}
