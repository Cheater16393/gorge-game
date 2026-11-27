using UnityEngine;

namespace Gorge.Net
{
    // Включает/выключает объекты по типу сессии. Для тумана ущелья:
    // coopOnly = стена тумана (нужна, когда живых сторон две),
    // soloOnly — наоборот (если что-то надо прятать в коопе).
    // Применяет текущее состояние при старте и слушает SessionTypeKnown.
    public class SessionObjectsGate : MonoBehaviour
    {
        [SerializeField] GameObject[] coopOnly = null;
        [SerializeField] GameObject[] soloOnly = null;
        // Туман: в соло сторона B прячется плотным туманом, в коопе её
        // видно — плотность меньше. 0/0 = не трогаем RenderSettings.
        [SerializeField] float fogDensitySolo = 0f;
        [SerializeField] float fogDensityCoop = 0f;

        void Start() => Apply(NetworkBootstrap.IsCoopSession);
        void OnEnable() => NetworkBootstrap.SessionTypeKnown += Apply;
        void OnDisable() => NetworkBootstrap.SessionTypeKnown -= Apply;

        void Apply(bool coop)
        {
            if (coopOnly != null)
                foreach (var go in coopOnly)
                    if (go != null) go.SetActive(coop);
            if (soloOnly != null)
                foreach (var go in soloOnly)
                    if (go != null) go.SetActive(!coop);
            float density = coop ? fogDensityCoop : fogDensitySolo;
            if (density > 0f) RenderSettings.fogDensity = density;
        }
    }
}
