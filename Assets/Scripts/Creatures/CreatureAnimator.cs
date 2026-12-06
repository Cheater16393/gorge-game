using UnityEngine;
using Gorge.Combat;

namespace Gorge.Creatures
{
    // Dresses the zombie rig onto the creature: Speed from position delta (works for
    // the client too — NetworkTransform replicates position), Attack by distance to target,
    // Death/Scream from local events. No network code — none needed.
    public class CreatureAnimator : MonoBehaviour
    {
        [SerializeField] Animator animator = null;
        [SerializeField] float attackRange = 2f;
        [SerializeField] float attackInterval = 1f;

        Vector3 _lastPos;
        float _speed;
        bool _screamed;
        float _nextAttackAnim;
        Transform _playerT;
        Transform _postT;
        Creature _creature;

        static readonly int Speed = Animator.StringToHash("Speed");
        static readonly int Attack = Animator.StringToHash("Attack");
        static readonly int Death = Animator.StringToHash("Death");
        static readonly int Scream = Animator.StringToHash("Scream");

        void Awake()
        {
            _creature = GetComponent<Creature>();
            GetComponent<HealthBehaviour>().Died += OnDied;
            _lastPos = transform.position;
        }

        // The host knows targets from Init; the client needs them not for walk/run —
        // only for attack proximity, found lazily by tags/name.
        bool _dead;

        void Update()
        {
            if (animator == null || _dead) return;

            Vector3 pos = transform.position;
            float dt = Time.deltaTime;
            if (dt > 0f)
                _speed = Mathf.Lerp(_speed, Vector3.Distance(pos, _lastPos) / dt, 0.3f);
            _lastPos = pos;
            animator.SetFloat(Speed, _speed);

            // The scream fires once, when the creature first starts moving.
            if (!_screamed && _speed > 0.5f)
            {
                _screamed = true;
                animator.SetTrigger(Scream);
            }

            // Attack: creature standing and someone within radius — repeat the swing on interval.
            if (_speed < 0.3f && Time.time >= _nextAttackAnim && AnyTargetInRange())
            {
                _nextAttackAnim = Time.time + attackInterval;
                animator.SetTrigger(Attack);
            }
        }

        // Targets are players and posts: both have HealthBehaviour. Creatures are excluded
        // (they have it too) — otherwise the crowd would flail for no reason.
        // Player/post types from other assemblies are inaccessible — HealthBehaviour in Combat is shared by all.
        float _scanAt;
        bool _scanResult;

        bool AnyTargetInRange()
        {
            // Cache: scan once per 0.3 s, not every frame on every creature.
            if (Time.time < _scanAt) return _scanResult;
            _scanAt = Time.time + 0.3f;
            _scanResult = ScanTargets();
            return _scanResult;
        }

        bool ScanTargets()
        {
            foreach (var h in FindObjectsByType<HealthBehaviour>(FindObjectsSortMode.None))
            {
                if (h.gameObject == gameObject || h.Dead) continue;
                if (h.GetComponent<Creature>() != null) continue;
                var fort = h.GetComponent<Combat.Fortress>();
                float d;
                if (fort != null)
                {
                    // Fortress: a creature inside measures to the heart, outside — to the walls.
                    bool inside = fort.IsInside(transform.position);
                    var m = inside && fort.Heart != null ? fort.Heart : h.transform;
                    d = HitZones.DistanceTo(m, transform.position, out _);
                }
                else
                {
                    // A player on the other side of walls is not a target. The door (a zoned
                    // target) is itself a wall: this rule does not apply to it.
                    if (h.GetComponent<HitZones>() == null
                        && AcrossWalls(h.transform.position)) continue;
                    d = HitZones.DistanceTo(h.transform, transform.position, out _);
                }
                if (d <= attackRange + 0.5f) return true;
            }
            return false;
        }

        // Opposite sides of some fortress's walls. An open doorway does not
        // count — the same rule as for damage in Creature.
        bool AcrossWalls(Vector3 targetPos)
        {
            foreach (var f in FindObjectsByType<Combat.Fortress>(FindObjectsSortMode.None))
            {
                if (f.IsInside(transform.position) != f.IsInside(targetPos))
                    return true;
            }
            return false;
        }

        void OnDied()
        {
            // The flag stops Update from touching parameters: the corpse does not 'attack'
            // from player proximity nor answer crowd shoves with a scream.
            _dead = true;
            if (animator != null) animator.SetTrigger(Death);
        }
    }
}
