using UnityEngine;

namespace Gorge.Net
{
    // Enables/disables objects by session type. For the gorge fog:
    // coopOnly = the fog wall (needed when two sides are live),
    // soloOnly — the opposite (if something must hide in co-op).
    // Applies current state at start and listens to SessionTypeKnown.
    public class SessionObjectsGate : MonoBehaviour
    {
        [SerializeField] GameObject[] coopOnly = null;
        [SerializeField] GameObject[] soloOnly = null;
        // Fog: in solo side B hides behind dense fog; in co-op it is
        // visible — lower density. 0/0 = leave RenderSettings untouched.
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
