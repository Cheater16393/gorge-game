using UnityEngine;

namespace Gorge.UI
{
    // Compass strip: moves the RectTransform with the scale horizontally against
    // camera rotation. The scale is a long texture/0..360 texts inside a mask;
    // stripWidth — scale width in pixels per full 360 degrees.
    public class CompassStrip : MonoBehaviour
    {
        [SerializeField] RectTransform strip = null;
        [SerializeField] float stripWidthFor360 = 960f;
        [SerializeField] Transform cameraTransform = null;

        void Update()
        {
            if (strip == null) return;
            if (cameraTransform == null)
            {
                var cam = Camera.main;
                if (cam == null) return;
                cameraTransform = cam.transform;
            }
            float yaw = cameraTransform.eulerAngles.y;
            // Normalized offset: 0 degrees = scale centred.
            float x = -(yaw / 360f) * stripWidthFor360;
            strip.anchoredPosition = new Vector2(x, strip.anchoredPosition.y);
        }
    }
}
