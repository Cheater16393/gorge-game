using UnityEngine;
using UnityEngine.AI;
using Unity.Netcode;
using Gorge.Core;
using Gorge.Combat;

namespace Gorge.Creatures
{
    // Creature: walks the NavMesh to the nearest target (post or player), hits within radius.
    // Target selection logic is the pure Targeting class, covered by tests.
    [RequireComponent(typeof(NavMeshAgent))]
    public class Creature : MonoBehaviour
    {
        [SerializeField] float attackRange = 2f;
        // Damage to structures (walls/door/heart). Player damage is a separate field:
        // Claude lowered it for door balance; the player must not suffer from that.
        [SerializeField] float attackDamage = 10f;
        [SerializeField] float attackDamagePlayer = 12f;
        [SerializeField] float attackInterval = 1f;

        [Header("Film-style motion: bursts, zigzag, swarm, lunge")]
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

        // Registry of living creatures for the swarm. Simulation runs only on the host — statics suffice.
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
        // Up to what height above the heart base a creature can still reach it:
        // slightly above the heart zone top, well below any upper floor.
        const float HeartReachHeight = 2.5f;
        // How far from the target to look for navmesh: noticeably less than a floor height.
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

        // Positions of living neighbours for the swarm — into a reused buffer, no allocations.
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
            // Creature simulation runs only on the host; the client sees the NetworkTransform.
            if (!NetGuard.HostLike) return;
            if (_health.Dead || _director == null) return;

            var fort = _postT.GetComponent<Gorge.Combat.Fortress>();
            if (fort != null) { UpdateFortress(fort); return; }

            float dp = HitZones.DistanceTo(_postT, transform.position, out var postAim);
            // There may be no player (his side empty/disconnected) — head for the post.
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
                // Post: the target is the nearest fortress perimeter point (the centre sits in a navmesh hole).
                _agent.SetDestination(atPlayer ? targetT.position : postAim);
            }
        }

        // Fortress branch: roles decide — walls, door, heart or hunt.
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
                // Zones are measured horizontally, so we add the height ourselves:
                // the heart cannot be reached from upper floors; the creature must walk
                // to its floor, not to a point above it.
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
            // Both targets inside — compare walking distances. Straight-line paths
            // (through floors and partitions) can lead opposite ways: a step toward the
            // 'nearer' one makes the other nearer, and the creature dithers.
            // sit — used only for selection; strike distances stay straight-line.
            if (inside && playerInside && _role != CreatureRole.Hunter && fort.Heart != null)
            {
                var heartPoint = fort.HeartApproach != null ? fort.HeartApproach.position : heartAim;
                // The player can be lifted off the floor for a moment (shoved by the crowd) —
                // then we measure the path to where he last stood.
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
                    // Aim point pushed outward from the post axis: the nearest navmesh
                    // may lie inside the wall.
                    var outDir = (wallsAim - _postT.position);
                    outDir.y = 0f;
                    dest = wallsAim + (outDir.sqrMagnitude > 0.001f ? outDir.normalized * 0.6f : Vector3.zero);
                    break;
                case CreatureGoal.Door:
                    targetD = door != null ? (IDamageable)door.Health : _postD;
                    goalDist = toDoor; dest = doorOut;
                    break;
                case CreatureGoal.Heart:
                    // The heart is hit only from inside: from outside keep walking,
                    // even if the zone is close behind the wall. The target is the approach point;
                    // without it — the former aim point at heart height.
                    if (inside) targetD = _postD;
                    goalDist = toHeart;
                    dest = fort.HeartApproach != null ? fort.HeartApproach.position : heartAim;
                    mult = heartDamageMultiplier;
                    break;
                default: // Player
                    // Strike only from one side of walls. An open doorway affects
                    // only target selection: the creature walks in through it first,
                    // and while it is on the other side — keeps walking.
                    if (inside == playerInside) { targetD = _playerD; }
                    goalDist = toPlayer; dest = hasPlayer ? _playerT.position : pos;
                    break;
            }

            // Strike-distance hysteresis: start hitting at attackRange, stop only
            // after being pushed +0.4 beyond it. Otherwise the crowd pushes the creature
            // in and out of range — it dithers run/freeze without landing hits.
            // Stopping requires a clear line to the player: without it the creature stood
            // at a solid wall forever — cannot hit, cannot walk.
            bool clear = targetD != _playerD || ClearShot(_playerT);
            _engaged = CreatureTactics.Engaged(_engaged, goalDist, attackRange, targetD != null, clear);

            float now = Time.time;
            // Stuck watchdog: accumulate displacement over the window instead of measuring
            // per frame — otherwise at high fps a walking creature 'gets stuck' (frame step below threshold).
            // Reset threshold — half a metre of any movement: living motion.
            _accumMove += Vector3.Distance(pos, _lastPos);
            _idleTime += Time.deltaTime;
            if (_accumMove > 0.5f) { _accumMove = 0f; _idleTime = 0f; }
            _lastPos = pos;

            // Lunge: a brief freeze (crouch) then a leaping acceleration. Only at the
            // player and only with a clear line — like the strike. In the film the creature
            // does not flail while standing — it slams with its whole body.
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
                    // The player is hit only with a clear line: tower partitions count as
                    // 'inside', but no damage may pass through them.
                    if (targetD == _playerD && !ClearShot(_playerT)) { /* blocked — wait */ }
                    else
                    {
                        _nextAttack = Time.time + attackInterval;
                        targetD.Damage((targetD == _playerD ? attackDamagePlayer : attackDamage) * mult);
                    }
                }
            }
            else if (_lunge == LungePhase.Windup)
            {
                // The freeze before the leap — visually a crouch. Standing, but briefly.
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
                // Normal movement: burst pacing, zigzag toward the target, swarm pull.
                // Point blank (decay) the creature neither weaves nor pulls to neighbours — it hits.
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

                // Watchdog: not moving and not hitting — shift the target sideways; a straight
                // re-path hits the same wall. The shift lives for a second and a half,
                // not one frame — otherwise the next frame restores the old target
                // and the wall wins again.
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

        // Clear line to the player for the strike: ray from the creature's chest
        // to the player's centre. The first hit must be the player himself.
        bool ClearShot(Transform player)
        {
            if (player == null) return false;
            Vector3 from = transform.position + Vector3.up * 1.2f;
            Vector3 to = player.position + Vector3.up * 0.9f;
            if (Physics.Linecast(from, to, out var hit, Physics.AllLayers, QueryTriggerInteraction.Ignore))
                return hit.collider.transform.IsChildOf(player)
                    || hit.collider.transform == player;
            return true; // nothing hit — the path is clear
        }

        bool TryOnNavMesh(Vector3 point, out Vector3 spot)
        {
            bool found = NavMesh.SamplePosition(point, out var hit, PathSnap, _agent.areaMask);
            spot = hit.position;
            return found;
        }

        // Navmesh path length to a point on it. false — no full path
        // (target cut off): then compare both targets straight-line.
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
            // The corpse is part of the ground: colliders off (shots do not stop
            // at dead flesh), agent off (no obstacle for the living).
            foreach (var col in GetComponentsInChildren<Collider>())
                col.enabled = false;
            if (_agent.isOnNavMesh) _agent.isStopped = true;
            _agent.enabled = false;
            // A spawned NetworkObject must not be Destroyed — the client would get an orphan.
            // Despawn removes the object everywhere (visual corpse — phase 5 TODO).
            var netObj = GetComponent<NetworkObject>();
            // The delay lets the death animation finish before despawn.
            if (netObj != null && netObj.IsSpawned && NetGuard.HostLike)
                Invoke(nameof(DespawnNow), 2.5f);
            else if (NetworkManager.Singleton == null)
                Destroy(gameObject, 5f);
        }
    }
}
