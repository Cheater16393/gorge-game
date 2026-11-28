using UnityEngine;

namespace Gorge.UI
{
    // Дуга направления урона: поворачивает Image-дугу вокруг прицела
    // в сторону источника и гасит за fadeTime. Вызывается из кода урона.
    public class DamageDirectionIndicator : MonoBehaviour
    {
        [SerializeField] RectTransform arc = null;
        [SerializeField] CanvasGroup arcGroup = null;
        [SerializeField] float fadeTime = 0.9f;

        float _shownAt = -10f;
        Transform _cam;

        // worldDir — направление ОТ игрока К источнику урона (мировое).
        public void ShowFrom(Vector3 worldDir)
        {
            if (_cam == null)
            {
                var c = Camera.main;
                if (c == null) return;
                _cam = c.transform;
            }
            // Угол источника относительно взгляда в горизонтальной плоскости.
            Vector3 flat = Vector3.ProjectOnPlane(worldDir, Vector3.up).normalized;
            Vector3 fwd = Vector3.ProjectOnPlane(_cam.forward, Vector3.up).normalized;
            float ang = Vector3.SignedAngle(fwd, flat, Vector3.up);
            arc.localEulerAngles = new Vector3(0, 0, -ang);
            _shownAt = Time.time;
        }

        void Update()
        {
            if (arcGroup == null) return;
            float t = (Time.time - _shownAt) / fadeTime;
            arcGroup.alpha = t >= 1f ? 0f : 1f - t;
        }
    }
}
