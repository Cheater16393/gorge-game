using UnityEngine;

namespace Gorge.UI
{
    // Damage direction arc: rotates an Image arc around the crosshair
    // toward the source and fades within fadeTime. Called from damage code.
    public class DamageDirectionIndicator : MonoBehaviour
    {
        [SerializeField] RectTransform arc = null;
        [SerializeField] CanvasGroup arcGroup = null;
        [SerializeField] float fadeTime = 0.9f;

        float _shownAt = -10f;
        Transform _cam;

        // worldDir — direction FROM the player TOWARD the damage source (world space).
        public void ShowFrom(Vector3 worldDir)
        {
            if (_cam == null)
            {
                var c = Camera.main;
                if (c == null) return;
                _cam = c.transform;
            }
            // Source angle relative to view in the horizontal plane.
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
