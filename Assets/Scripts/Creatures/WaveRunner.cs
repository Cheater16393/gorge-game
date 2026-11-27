using UnityEngine;
using Gorge.Core;
using Gorge.Combat;

namespace Gorge.Creatures
{
    // Гонит волну во время фазы Night: спавнит по расписанию WaveDirector,
    // сообщает GameLoop о cleared. Спавн-точки и префаб — в инспекторе.
    public class WaveRunner : MonoBehaviour
    {
        [SerializeField] WaveDef wave = null!;
        [SerializeField] Creature creaturePrefab = null!;
        [SerializeField] Transform[] spawnPoints = new Transform[0];
        [SerializeField] float failsafeSeconds = 300f;
        [SerializeField] Transform postTarget = null!;
        [SerializeField] Transform playerTarget = null!;
        [SerializeField] GameLoopRunner runner = null!;

        WaveDirector _director = null!;
        float _time = float.MaxValue;
        HealthBehaviour _postHp = null!;
        HealthBehaviour _playerHp = null!;

        void Awake()
        {
            _postHp = postTarget.GetComponent<HealthBehaviour>();
            _playerHp = playerTarget.GetComponent<HealthBehaviour>();
            if (runner == null) runner = FindAnyObjectByType<GameLoopRunner>();
        }

        // Start, не OnEnable: runner.Events создаётся в GameLoopRunner.Awake,
        // а порядок Awake между объектами не гарантирован — к Start все Awake
        // уже отработали.
        void Start() => runner.Events.PhaseChanged += OnPhase;
        void OnDisable()
        {
            if (runner != null) runner.Events.PhaseChanged -= OnPhase;
        }

        void OnPhase(GamePhase phase)
        {
            if (phase == GamePhase.Night)
            {
                _director = new WaveDirector(wave.Entries, failsafeSeconds);
                _time = 0f;
            }
        }

        void Update()
        {
            _time += Time.deltaTime;
            if (runner.Loop.Phase != GamePhase.Night) return;

            while (_director.SpawnDue(_time))
            {
                var p = spawnPoints[Random.Range(0, spawnPoints.Length)];
                var c = Instantiate(creaturePrefab, p.position, p.rotation);
                c.Init(_director, postTarget, playerTarget, _postHp, _playerHp);
                _director.NotifySpawned();
            }

            _director.Tick(_time);
            if (_director.Cleared)
                runner.Loop.NotifyWaveCleared();
        }
    }
}
