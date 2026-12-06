using UnityEngine;
using Unity.Netcode;
using Gorge.Combat;
using Gorge.Creatures;

namespace Gorge.UI
{
    // Damage direction without changing the network pipeline: creatures hit in
    // melee, so when the local player is damaged the source is the nearest living creature.
    // Sits next to DamageDirectionIndicator on the HUD. The player rig spawns
    // after scene start, so we search for it at runtime until found.
    public class DamageDirectionSource : MonoBehaviour
    {
        [SerializeField] DamageDirectionIndicator indicator = null;
        [SerializeField] HealthBehaviour localPlayerHealth = null;
        [SerializeField] float maxAttackerDist = 6f;

        const float SearchInterval = 0.25f;

        HealthBehaviour _subscribed;
        float _nextSearch;

        void Update()
        {
            if (_subscribed != null || Time.unscaledTime < _nextSearch) return;
            _nextSearch = Time.unscaledTime + SearchInterval;

            if (localPlayerHealth == null) localPlayerHealth = FindLocalRigHealth();
            if (localPlayerHealth == null) return;
            _subscribed = localPlayerHealth;
            _subscribed.Damaged += OnDamaged;
        }

        // The same 'own player' test as in HudBinder.
        static HealthBehaviour FindLocalRigHealth()
        {
            foreach (var no in FindObjectsByType<NetworkObject>(FindObjectsSortMode.None))
                if (no.IsPlayerObject && no.IsOwner)
                    return no.GetComponentInChildren<HealthBehaviour>();
            return null;
        }

        void OnDamaged(float amount)
        {
            if (indicator == null || _subscribed == null) return;
            Vector3 pos = _subscribed.transform.position;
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
            if (_subscribed != null)
                _subscribed.Damaged -= OnDamaged;
        }
    }
}
