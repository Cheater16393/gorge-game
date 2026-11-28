using UnityEngine;
using Unity.Netcode;
using Gorge.Core;
using Gorge.Combat;

namespace Gorge.Creatures
{
    // Гонит волну во время фазы Night: спавнит по расписанию WaveDirector,
    // сообщает GameLoop о cleared. Спавн-точки и префаб — в инспекторе.
    // Сеть: симуляция только на хосте; твари — NetworkObject.
    // Игрок стороны решается лениво по playerSide (в соло связан
    // в инспекторе); сторона без игрока волну не получает.
    public class WaveRunner : MonoBehaviour
    {
        [SerializeField] WaveDef wave = null;
        [SerializeField] Creature creaturePrefab = null;
        [SerializeField] Transform[] spawnPoints = new Transform[0];
        [SerializeField] float failsafeSeconds = 300f;
        [SerializeField] Transform postTarget = null;
        // Соло: игрок связан в инспекторе. Кооп: оставить пустым —
        // найдётся по playerSide (clientId хоста=0, клиента=1).
        [SerializeField] Transform playerTarget = null;
        [SerializeField] int playerSide = 0;
        [SerializeField] GameLoopRunner runner = null;

        WaveDirector _director = null;
        float _time = float.MaxValue;
        int _spawnCount;
        HealthBehaviour _postHp = null;
        HealthBehaviour _playerHp = null;

        void Awake()
        {
            _postHp = postTarget.GetComponent<HealthBehaviour>();
            if (playerTarget != null)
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
            if (phase == GamePhase.Night && NetGuard.HostLike)
            {
                _director = new WaveDirector(wave.Entries, failsafeSeconds);
                _time = 0f;
                _spawnCount = 0;
                ResolvePlayer();
                // Сторона без игрока не участвует в ночи и не блокирует её конец.
                runner.ExpectWaveSide(playerSide, playerTarget != null);
            }
        }

        void Update()
        {
            if (!NetGuard.HostLike) return;
            _time += Time.deltaTime;
            if (runner.Phase != GamePhase.Night) return;

            ResolvePlayer();
            if (playerTarget == null) return; // сторона без игрока — волны нет

            while (_director.SpawnDue(_time))
            {
                var p = spawnPoints[Random.Range(0, spawnPoints.Length)];
                var c = Instantiate(creaturePrefab, p.position, p.rotation);
                var netObj = c.GetComponent<NetworkObject>();
                if (netObj != null && NetworkManager.Singleton != null) netObj.Spawn();
                c.Init(_director, postTarget, playerTarget, _postHp, _playerHp,
                       CreatureTactics.RoleFor(_spawnCount++));
                _director.NotifySpawned();
            }

            _director.Tick(_time);
            if (_director.Cleared)
                runner.NotifyWaveCleared(playerSide);
        }

        void ResolvePlayer()
        {
            if (playerTarget != null || NetworkManager.Singleton == null) return;
            foreach (var no in FindObjectsByType<NetworkObject>(FindObjectsSortMode.None))
            {
                if (no.IsPlayerObject && no.OwnerClientId == (ulong)playerSide)
                {
                    playerTarget = no.transform;
                    _playerHp = no.GetComponentInChildren<HealthBehaviour>();
                    return;
                }
            }
        }
    }
}
