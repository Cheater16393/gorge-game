using UnityEngine;
using UnityEngine.Rendering;

namespace Gorge.Core
{
    // Smoothly fades sun/ambient/fog on the day<->night transition.
    // By day (_blend == 0) it writes nothing — only remembers current values:
    // the fog is set by SessionObjectsGate after scene start (solo/co-op),
    // and must not be overwritten by a snapshot from Start. Night values are
    // fractions of the day ones, so co-op stays clearer than solo at night too.
    public class DayNightLighting : MonoBehaviour
    {
        [SerializeField] Light sun = null;
        [SerializeField] float nightSunIntensity = 0.05f;
        // Flat ambient colour multiplier at night (ambientIntensity does not work in Flat).
        [SerializeField] float nightAmbientMultiplier = 0.35f;
        [SerializeField] float nightFogMultiplier = 1.4f;
        // Fog colour and camera background colour (they match): at night the sky darkens with the ground.
        [SerializeField] float nightSkyMultiplier = 0.3f;
        [SerializeField] float fadeSeconds = 6f;

        float _daySun, _dayFog;
        Color _dayAmbient, _daySky;
        float _blend; // 0 = day, 1 = night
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
                RememberDay(); // daytime: scene and SessionObjectsGate values rule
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
