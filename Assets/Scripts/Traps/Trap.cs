using UnityEngine;
using Unity.Netcode;
using Gorge.Combat;
using Gorge.Core;

namespace Gorge.Traps
{
    // Мина: взводится после установки, срабатывает один раз по триггеру,
    // бьёт всех IDamageable в радиусе. Одноразовость — в чистом TrapCore.
    public class Trap : MonoBehaviour
    {
        [SerializeField] float damage = 80f;
        [SerializeField] float radius = 3f;
        [SerializeField] float armDelay = 1f;
        // Кого мина бьёт: слой тварей в префабе (по умолчанию — всё).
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
            // Тварь могла уже стоять в триггере до взвода — OnTriggerEnter не повторится.
            // Радиус проверки — из триггер-коллайдера (0.8 м), не из радиуса взрыва.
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

            // Спавненная мина — Despawn, чтобы не оставить сироту у клиента.
            var netObj = GetComponent<NetworkObject>();
            if (netObj != null && netObj.IsSpawned) netObj.Despawn();
            else Destroy(gameObject);
        }
    }
}
