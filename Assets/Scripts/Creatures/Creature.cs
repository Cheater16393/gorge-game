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
        CreatureRole _role = CreatureRole.Wall;
        CreatureGoal _goal;
        bool _hadGoal, _engaged;
        bool _brokeIn;
        [SerializeField] float heartDamageMultiplier = 2f;
        // До какой высоты над основанием сердца тварь ещё достаёт его:
        // чуть выше верха зоны сердца, много ниже любого верхнего этажа.
        const float HeartReachHeight = 2.5f;
        // Насколько далеко от цели искать навмеш: заметно меньше высоты этажа.
        const float PathSnap = 1f;
        NavMeshPath _path;
        Vector3? _playerSpot;
        readonly Vector3[] _corners = new Vector3[64];

        public void Init(WaveDirector director, Transform post, Transform player,
                         IDamageable postD, IDamageable playerD, CreatureRole role = CreatureRole.Wall)
        {
            _director = director;
            _postT = post;
            _playerT = player;
            _postD = postD;
            _playerD = playerD;
            _role = role;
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

            var fort = _postT.GetComponent<Gorge.Combat.Fortress>();
            if (fort != null) { UpdateFortress(fort); return; }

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

        // Крепостная ветка: роли решают — стены, дверь, сердце или охота.
        void UpdateFortress(Gorge.Combat.Fortress fort)
        {
            Vector3 pos = transform.position;
            bool inside = fort.IsInside(pos);
            _brokeIn |= inside;
            bool passable = fort.Passable;

            float toWalls = HitZones.DistanceTo(_postT, pos, out var wallsAim);
            var door = fort.Door;
            float toDoor = float.MaxValue;
            Vector3 doorOut = pos;
            if (door != null)
            {
                toDoor = HitZones.DistanceTo(door.transform, pos, out _);
                if (door.OutsidePoint != null) doorOut = door.OutsidePoint.position;
            }
            float toHeart = float.MaxValue;
            Vector3 heartAim = pos;
            if (fort.Heart != null)
            {
                // Зоны меряются по горизонтали, поэтому высоту добавляем сами:
                // с верхних этажей сердце не достать, и идти надо на его этаж,
                // а не в точку над ним.
                float flat = HitZones.DistanceTo(fort.Heart, pos, out heartAim);
                float above = Mathf.Max(0f, pos.y - fort.Heart.position.y - HeartReachHeight);
                toHeart = Mathf.Sqrt(flat * flat + above * above);
                heartAim.y = fort.Heart.position.y;
            }

            bool hasPlayer = _playerT != null;
            float toPlayer = hasPlayer ? Vector3.Distance(pos, _playerT.position) : float.MaxValue;
            bool playerInside = hasPlayer && fort.IsInside(_playerT.position);

            var sit = new Situation
            {
                creatureInside = inside, passable = passable, brokeIn = _brokeIn,
                hasPlayer = hasPlayer, playerInside = playerInside,
                hadGoal = _hadGoal, goal = _goal,
                toWalls = toWalls, toDoor = toDoor, toHeart = toHeart, toPlayer = toPlayer
            };
            // Обе цели внутри — сравниваем, сколько до них идти. По прямой
            // (сквозь пол и перегородки) пути могут вести в разные стороны:
            // шаг к «ближней» делает ближней другую, и тварь мечется.
            // sit — только для выбора; дистанции удара остаются прямыми.
            if (inside && playerInside && _role != CreatureRole.Hunter && fort.Heart != null)
            {
                var heartPoint = fort.HeartApproach != null ? fort.HeartApproach.position : heartAim;
                // Игрока может на миг оторвать от пола (вытолкнула толпа) —
                // тогда меряем путь до места, где он стоял в последний раз.
                if (TryOnNavMesh(_playerT.position, out var onFloor)) _playerSpot = onFloor;
                if (_playerSpot.HasValue
                    && TryWalkDistance(_playerSpot.Value, out float walkToPlayer)
                    && TryOnNavMesh(heartPoint, out var heartSpot)
                    && TryWalkDistance(heartSpot, out float walkToHeart))
                {
                    sit.toPlayer = walkToPlayer;
                    sit.toHeart = walkToHeart;
                }
            }
            var goal = CreatureTactics.Choose(_role, sit);
            _goal = goal;
            _hadGoal = true;

            IDamageable targetD = null;
            float goalDist;
            Vector3 dest;
            float mult = 1f;
            switch (goal)
            {
                case CreatureGoal.Walls:
                    targetD = _postD; goalDist = toWalls;
                    // Точка прицела, отодвинутая наружу от оси поста: ближайший
                    // навмеш может лежать внутри стены.
                    var outDir = (wallsAim - _postT.position);
                    outDir.y = 0f;
                    dest = wallsAim + (outDir.sqrMagnitude > 0.001f ? outDir.normalized * 0.6f : Vector3.zero);
                    break;
                case CreatureGoal.Door:
                    targetD = door != null ? (IDamageable)door.Health : _postD;
                    goalDist = toDoor; dest = doorOut;
                    break;
                case CreatureGoal.Heart:
                    // Сердце бьют только изнутри: снаружи продолжаем идти,
                    // даже если зона близко за стеной. Цель — точка подхода,
                    // без неё — прежняя точка прицела на высоте сердца.
                    if (inside) targetD = _postD;
                    goalDist = toHeart;
                    dest = fort.HeartApproach != null ? fort.HeartApproach.position : heartAim;
                    mult = heartDamageMultiplier;
                    break;
                default: // Player
                    // Бить только по одну сторону стен. Открытый проём влияет
                    // лишь на выбор цели: через него тварь сначала заходит,
                    // а пока она по другую сторону — продолжает идти.
                    if (inside == playerInside) { targetD = _playerD; }
                    goalDist = toPlayer; dest = hasPlayer ? _playerT.position : pos;
                    break;
            }

            // Гистерезис дистанции удара: начинаем бить в attackRange, а
            // перестаём только отойдя на +0.4. Иначе толпа выталкивает тварь
            // из дистанции и обратно — она мечется беги/замри, не нанося ударов.
            // Остановка требует чистой прямой до игрока: без неё тварь вставала
            // у сплошной стены навсегда — бить не может, идти не может.
            bool clear = targetD != _playerD || ClearShot(_playerT);
            _engaged = CreatureTactics.Engaged(_engaged, goalDist, attackRange, targetD != null, clear);

            if (_engaged && targetD != null)
            {
                _agent.isStopped = true;
                if (Time.time >= _nextAttack)
                {
                    // Игрока бьём только при чистой прямой: перегородки башни
                    // считаются «внутри», но урона сквозь них быть не должно.
                    if (targetD == _playerD && !ClearShot(_playerT)) { /* преграда — ждём */ }
                    else
                    {
                        _nextAttack = Time.time + attackInterval;
                        targetD.Damage(attackDamage * mult);
                    }
                }
            }
            else
            {
                _agent.isStopped = false;
                _agent.SetDestination(dest);
            }
        }

        // Прямая видимость игрока для удара: луч от груди твари к центру
        // игрока. Первое попадание должно быть самим игроком.
        bool ClearShot(Transform player)
        {
            if (player == null) return false;
            Vector3 from = transform.position + Vector3.up * 1.2f;
            Vector3 to = player.position + Vector3.up * 0.9f;
            if (Physics.Linecast(from, to, out var hit, Physics.AllLayers, QueryTriggerInteraction.Ignore))
                return hit.collider.transform.IsChildOf(player)
                    || hit.collider.transform == player;
            return true; // ничего не встретило — путь чист
        }

        bool TryOnNavMesh(Vector3 point, out Vector3 spot)
        {
            bool found = NavMesh.SamplePosition(point, out var hit, PathSnap, _agent.areaMask);
            spot = hit.position;
            return found;
        }

        // Длина пути по навмешу до точки на нём. false — пути до конца нет
        // (цель отрезана): тогда сравнивать надо обе цели по прямой.
        bool TryWalkDistance(Vector3 spot, out float length)
        {
            length = 0f;
            if (!_agent.isOnNavMesh) return false;
            if (_path == null) _path = new NavMeshPath();
            if (!_agent.CalculatePath(spot, _path)
                || _path.status != NavMeshPathStatus.PathComplete)
                return false;
            int count = _path.GetCornersNonAlloc(_corners);
            for (int i = 1; i < count; i++)
                length += Vector3.Distance(_corners[i - 1], _corners[i]);
            return true;
        }

        void DespawnNow()
        {
            var netObj = GetComponent<NetworkObject>();
            if (netObj != null && netObj.IsSpawned) netObj.Despawn();
        }

        void OnDied()
        {
            Gorge.Core.RunStatsTracker.Current.NotifyCreatureDied();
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
