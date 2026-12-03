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
        // Урон по структурам (стены/дверь/сердце). По игроку — отдельное поле:
        // Claude ослабил ради баланса двери, игрок не должен был пострадать.
        [SerializeField] float attackDamage = 10f;
        [SerializeField] float attackDamagePlayer = 12f;
        [SerializeField] float attackInterval = 1f;

        [Header("Подвижка по фильму: рывки, зигзаг, рой, бросок")]
        [SerializeField] float paceBurstTime = 1.6f;
        [SerializeField] float pacePauseTime = 0.5f;
        [SerializeField] float pacePauseFactor = 0.15f;
        [SerializeField] float zigzagAmplitude = 1.4f;
        [SerializeField] float zigzagFrequency = 0.45f;
        [SerializeField] float zigzagFadeStart = 18f;
        [SerializeField] float zigzagFadeEnd = 4f;
        [SerializeField] float cohesionRadius = 12f;
        [SerializeField] float cohesionStrength = 0.35f;
        [SerializeField] float cohesionCap = 1.5f;
        [SerializeField] float lungeMin = 2.5f;
        [SerializeField] float lungeMax = 6f;
        [SerializeField] float lungeCooldown = 3f;
        [SerializeField] float lungeSpeedMult = 3f;
        [SerializeField] float lungeWindup = 0.2f;
        [SerializeField] float lungeLeapTime = 0.45f;
        [SerializeField] float stuckTimeout = 2.5f;

        // Реестр живых тварей для роя. Симуляция только на хосте — статики хватает.
        static readonly System.Collections.Generic.List<Creature> _swarm = new();

        float _phase;
        float _baseSpeed;
        readonly Vector3[] _neighborBuf = new Vector3[32];
        enum LungePhase { None, Windup, Leap }
        LungePhase _lunge;
        float _lungeUntil, _lungeCdEnd;
        Vector3 _lastPos;
        float _idleTime;
        float _accumMove;
        Vector3 _sidestep;
        float _sidestepUntil;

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
            _phase = UnityEngine.Random.value * 20f;
            _baseSpeed = _agent.speed > 0.01f ? _agent.speed : 3.5f;
            _lastPos = transform.position;
        }

        void OnEnable() => _swarm.Add(this);
        void OnDisable() => _swarm.Remove(this);

        // Позиции живых соседей для роя — в переиспользуемый буфер, без аллокаций.
        int GatherNeighbors()
        {
            int n = 0;
            for (int i = 0; i < _swarm.Count && n < _neighborBuf.Length; i++)
            {
                var c = _swarm[i];
                if (c == null || c == this || c._health.Dead) continue;
                _neighborBuf[n++] = c.transform.position;
            }
            return n;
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
                    targetD.Damage(targetD == _playerD ? attackDamagePlayer : attackDamage);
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

            float now = Time.time;
            // Сторож застревания: копим сдвиг за окно, а не меряем кадр — иначе
            // на высоком fps идущая тварь «застревает» (шаг кадра меньше порога).
            // Порог сброса — полметра любого перемещения: живое движение.
            _accumMove += Vector3.Distance(pos, _lastPos);
            _idleTime += Time.deltaTime;
            if (_accumMove > 0.5f) { _accumMove = 0f; _idleTime = 0f; }
            _lastPos = pos;

            // Бросок: короткий замер (приседание) и прыжок-ускорение. Только по
            // игроку и только при чистой прямой — как удар. В фильме тварь не
            // машет лапами стоя, а наваливается всем телом.
            if (_lunge == LungePhase.None && !_engaged && targetD == _playerD
                && CreatureMotion.ShouldLunge(goalDist, lungeMin, lungeMax, clear, now, _lungeCdEnd))
            {
                _lunge = LungePhase.Windup;
                _lungeUntil = now + lungeWindup;
                _lungeCdEnd = now + lungeCooldown;
            }

            if (_engaged && targetD != null)
            {
                _lunge = LungePhase.None;
                _agent.isStopped = true;
                if (Time.time >= _nextAttack)
                {
                    // Игрока бьём только при чистой прямой: перегородки башни
                    // считаются «внутри», но урона сквозь них быть не должно.
                    if (targetD == _playerD && !ClearShot(_playerT)) { /* преграда — ждём */ }
                    else
                    {
                        _nextAttack = Time.time + attackInterval;
                        targetD.Damage((targetD == _playerD ? attackDamagePlayer : attackDamage) * mult);
                    }
                }
            }
            else if (_lunge == LungePhase.Windup)
            {
                // Замер перед прыжком — визуально приседание. Стоим, но недолго.
                _agent.isStopped = true;
                if (now >= _lungeUntil)
                {
                    _lunge = LungePhase.Leap;
                    _lungeUntil = now + lungeLeapTime;
                }
            }
            else if (_lunge == LungePhase.Leap)
            {
                _agent.isStopped = false;
                _agent.speed = _baseSpeed * lungeSpeedMult;
                _agent.SetDestination(dest);
                if (now >= _lungeUntil)
                {
                    _lunge = LungePhase.None;
                    _agent.speed = _baseSpeed;
                }
            }
            else
            {
                // Обычное движение: темп рывками, зигзаг к цели, стягивание в рой.
                // В упоре (затухание) тварь не виляет и не тянется к соседям — бьёт.
                _agent.isStopped = false;
                Vector3 finalDest = dest;
                Vector3 flat = dest - pos;
                flat.y = 0f;
                if (flat.sqrMagnitude > 0.01f)
                {
                    var perp = Vector3.Cross(Vector3.up, flat.normalized);
                    float lat = CreatureMotion.LateralOffset(now, _phase,
                        zigzagFrequency, zigzagAmplitude, goalDist, zigzagFadeStart, zigzagFadeEnd);
                    finalDest += perp * lat;
                }
                float nearFade = Mathf.InverseLerp(zigzagFadeEnd, zigzagFadeStart, goalDist);
                int nn = GatherNeighbors();
                finalDest += CreatureMotion.CohesionOffset(pos, _neighborBuf, nn,
                    cohesionRadius, cohesionStrength, cohesionCap) * nearFade;

                // Сторож: не двигается и не бьёт — сдвигаем цель вбок, прямая
                // повторная прокладка упирается в ту же стену. Сдвиг живёт
                // полторы секунды, а не один кадр — иначе следующий кадр
                // возвращает прежнюю цель и стена снова побеждает.
                if (CreatureMotion.Stuck(_idleTime, false, stuckTimeout))
                {
                    _idleTime = 0f;
                    var fwd = flat.sqrMagnitude > 0.01f ? flat.normalized : transform.forward;
                    var side = Vector3.Cross(Vector3.up, fwd);
                    _sidestep = pos + side * (Mathf.Repeat(_phase * 7f, 2f) < 1f ? 2.2f : -2.2f);
                    _sidestepUntil = now + 1.5f;
                }
                if (now < _sidestepUntil) finalDest = _sidestep;

                float pace = CreatureMotion.PaceMultiplier(now, _phase,
                    paceBurstTime, pacePauseTime, pacePauseFactor);
                _agent.speed = _baseSpeed * pace;
                _agent.SetDestination(finalDest);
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
            // Труп — часть земли: коллайдеры выключаем (выстрелы не упираются
            // в мёртвое тело), агент выключаем (не преграда для живых).
            foreach (var col in GetComponentsInChildren<Collider>())
                col.enabled = false;
            if (_agent.isOnNavMesh) _agent.isStopped = true;
            _agent.enabled = false;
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
