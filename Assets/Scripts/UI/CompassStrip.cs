using UnityEngine;

namespace Gorge.UI
{
    // Компас-лента: двигает RectTransform со шкалой по горизонтали против
    // поворота камеры. Шкала — длинная текстура/тексты 0..360 внутри маски;
    // stripWidth — ширина шкалы в пикселях на полные 360°.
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
            // Нормированное смещение: 0° = шкала по центру.
            float x = -(yaw / 360f) * stripWidthFor360;
            strip.anchoredPosition = new Vector2(x, strip.anchoredPosition.y);
        }
    }
}
