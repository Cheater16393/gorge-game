using UnityEngine;
using Gorge.Combat;

namespace Gorge.Creatures
{
    // Одевает зомби-риг на тварь: Speed из дельты позиции (работает и у клиента
    // — NetworkTransform реплицирует позицию), Attack по дистанции до цели,
    // Death/Scream из локальных событий. Сетевого кода нет — не нужен.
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

        // Цели хост знает из Init; клиенту они не нужны для walk/run —
        // только для attack-п proximity, находим лениво по тегам/имени.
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

            // Рёв один раз, когда тварь впервые пошла.
            if (!_screamed && _speed > 0.5f)
            {
                _screamed = true;
                animator.SetTrigger(Scream);
            }

            // Атака: тварь стоит и кто-то в радиусе — повторяем замах по интервалу.
            if (_speed < 0.3f && Time.time >= _nextAttackAnim && AnyTargetInRange())
            {
                _nextAttackAnim = Time.time + attackInterval;
                animator.SetTrigger(Attack);
            }
        }

        // Цели — игроки и посты: у обоих HealthBehaviour. Тварей исключаем
        // (у них он тоже есть) — иначе толпа махала бы лапами беспричинно.
        // Типы игрока/поста из других сборок недоступны — HealthBehaviour в Combat, общий для всех.
        float _scanAt;
        bool _scanResult;

        bool AnyTargetInRange()
        {
            // Кэш: скан раз в 0.3 с, не каждый кадр у каждой твари.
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
                    // Крепость: тварь внутри мерит до сердца, снаружи — до стен.
                    bool inside = fort.IsInside(transform.position);
                    var m = inside && fort.Heart != null ? fort.Heart : h.transform;
                    d = HitZones.DistanceTo(m, transform.position, out _);
                }
                else
                {
                    // Игрок по другую сторону стен — не цель. Дверь (цель с
                    // зонами) сама и есть стена: это правило её не касается.
                    if (h.GetComponent<HitZones>() == null
                        && AcrossWalls(h.transform.position)) continue;
                    d = HitZones.DistanceTo(h.transform, transform.position, out _);
                }
                if (d <= attackRange + 0.5f) return true;
            }
            return false;
        }

        // По разные стороны стен какой-либо крепости. Открытый проём не в
        // счёт — то же правило, что для урона в Creature.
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
            // Флаг — Update перестаёт шевелить параметрами: труп не «атакует»
            // от близости игрока и не рёвом отзывается на толчки толпы.
            _dead = true;
            if (animator != null) animator.SetTrigger(Death);
        }
    }
}
