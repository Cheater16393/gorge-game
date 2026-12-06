using UnityEngine;
using Unity.Netcode;
using Gorge.Combat;
using Gorge.Core;

namespace Gorge.Traps
{
    // Mine: arms after placement, triggers once per trigger event,
    // hits all IDamageable in radius. One-shotness lives in the pure TrapCore.
    public class Trap : MonoBehaviour
    {
        [SerializeField] float damage = 80f;
        [SerializeField] float radius = 3f;
        [SerializeField] float armDelay = 1f;
        // Whom the mine hits: the creature layer in the prefab (default — everything).
        [SerializeField] LayerMask hitMask = ~0;
        [SerializeField] SphereCollider triggerZone = null;

        readonly TrapCore _core = new();

        void Awake()
        {
            if (triggerZone == null) triggerZone = GetComponent<SphereCollider>();
        }

        void Start() => Invoke(nameof(Arm), armDelay);

        public void Arm()
        {
            if (!NetGuard.HostLike) return;
            _core.Arm();
            // A creature may already stand inside the trigger before arming — OnTriggerEnter will not repeat.
            // The check radius comes from the trigger collider (0.8 m), not the blast radius.
            float r = triggerZone != null ? triggerZone.radius : radius;
            foreach (var col in Physics.OverlapSphere(transform.position, r, hitMask))
                if (col.TryGetComponent<IDamageable>(out _)) { Detonate(); return; }
        }

        void OnTriggerEnter(Collider other)
        {
            if (!NetGuard.HostLike) return;
            if (((1 << other.gameObject.layer) & hitMask.value) == 0) return;
            if (!other.TryGetComponent<IDamageable>(out _)) return;
            Detonate();
        }

        void Detonate()
        {
            if (!_core.TryTrigger()) return;

            foreach (var col in Physics.OverlapSphere(transform.position, radius, hitMask))
                if (col.TryGetComponent<IDamageable>(out var d))
                    d.Damage(damage);

            // A spawned mine — Despawn, so the client is not left an orphan.
            var netObj = GetComponent<NetworkObject>();
            if (netObj != null && netObj.IsSpawned) netObj.Despawn();
            else Destroy(gameObject);
        }
    }
}
