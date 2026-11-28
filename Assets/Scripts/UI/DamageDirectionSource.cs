using UnityEngine;
using Gorge.Combat;
using Gorge.Creatures;

namespace Gorge.UI
{
    // Направление урона без изменения сетевого пайплайна: твари бьют в melee,
    // поэтому при уроне локальному игроку источник — ближайшая живая тварь.
    // Висит рядом с DamageDirectionIndicator на HUD или на игроке.
    public class DamageDirectionSource : MonoBehaviour
    {
        [SerializeField] DamageDirectionIndicator indicator = null;
        [SerializeField] HealthBehaviour localPlayerHealth = null;
        [SerializeField] float maxAttackerDist = 6f;

        void Start()
        {
            if (localPlayerHealth != null)
                localPlayerHealth.Damaged += OnDamaged;
        }

        void OnDamaged(float amount)
        {
            if (indicator == null || localPlayerHealth == null) return;
            Vector3 pos = localPlayerHealth.transform.position;
            Creature best = null;
            float bestD = maxAttackerDist;
            foreach (var c in FindObjectsByType<Creature>(FindObjectsSortMode.None))
            {
                var hb = c.GetComponent<HealthBehaviour>();
                if (hb != null && hb.Dead) continue;
                float d = Vector3.Distance(pos, c.transform.position);
                if (d < bestD) { bestD = d; best = c; }
            }
            if (best != null)
                indicator.ShowFrom(best.transform.position - pos);
        }

        void OnDestroy()
        {
            if (localPlayerHealth != null)
                localPlayerHealth.Damaged -= OnDamaged;
        }
    }
}
