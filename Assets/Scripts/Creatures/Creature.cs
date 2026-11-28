using UnityEngine;
using UnityEngine.AI;
using Unity.Netcode;
using Gorge.Core;
using Gorge.Combat;

namespace Gorge.Creatures
{
    // Тварь: идёт по NavMesh к ближайшей цели (пост или игрок), бьёт в радиусе.
    // Логика выбора цели — чистый Targeting, покрыт тестами.
    [RequireComponent(typeof(NavMeshAgent))]
    public class Creature : MonoBehaviour
    {
        [SerializeField] float attackRange = 2f;
        [SerializeField] float attackDamage = 10f;
        [SerializeField] float attackInterval = 1f;

        NavMeshAgent _agent = null;
        HealthBehaviour _health = null;
        Transform _postT = null;
        Transform _playerT = null;
        IDamageable _postD = null;
        IDamageable _playerD = null;
        WaveDirector _director = null;
        float _nextAttack;

        public void Init(WaveDirector director, Transform post, Transform player,
                         IDamageable postD, IDamageable playerD)
        {
            _director = director;
            _postT = post;
            _playerT = player;
            _postD = postD;
            _playerD = playerD;
        }

        void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _health = GetComponent<HealthBehaviour>();
            _health.Died += OnDied;
        }

        void Update()
        {
            // Симуляция твари — только на хосте; клиент видит NetworkTransform.
            if (!NetGuard.HostLike) return;
            if (_health.Dead || _director == null) return;

            float dp = HitZones.DistanceTo(_postT, transform.position, out var postAim);
            // Игрока может не быть (его сторона пуста/отключился) — идём к посту.
            float dl = _playerT != null
                ? Vector3.Distance(transform.position, _playerT.position)
                : float.MaxValue;
            bool atPlayer = Targeting.Nearest(dp, dl) == CreatureTarget.Player;
            var targetT = atPlayer ? _playerT : _postT;
            var targetD = atPlayer ? _playerD : _postD;

            float dist = Mathf.Min(dp, dl);
            if (dist <= attackRange)
            {
                _agent.isStopped = true;
                if (Time.time >= _nextAttack)
                {
                    _nextAttack = Time.time + attackInterval;
                    targetD.Damage(attackDamage);
                }
            }
            else
            {
                _agent.isStopped = false;
                // Пост: цель — ближайшая точка контура крепости (центр в дыре навмеша).
                _agent.SetDestination(atPlayer ? targetT.position : postAim);
            }
        }

        void DespawnNow()
        {
            var netObj = GetComponent<NetworkObject>();
            if (netObj != null && netObj.IsSpawned) netObj.Despawn();
        }

        void OnDied()
        {
            _director?.NotifyCreatureDied();
            _agent.isStopped = true;
            // Спавненный NetworkObject нельзя Destroy — клиент получит сироту.
            // Despawn убирает объект у всех (визуальный труп — TODO фазы 5).
            var netObj = GetComponent<NetworkObject>();
            // Задержка — чтобы анимация смерти успела проиграться до исчезновения.
            if (netObj != null && netObj.IsSpawned && NetGuard.HostLike)
                Invoke(nameof(DespawnNow), 2.5f);
            else if (NetworkManager.Singleton == null)
                Destroy(gameObject, 5f);
        }
    }
}
