using UnityEngine;
using Unity.Netcode;
using Gorge.Core;
using Gorge.Combat;

namespace Gorge.Creatures
{
    // Runs the wave during the Night phase: spawns on the WaveDirector schedule,
    // reports cleared to the GameLoop. Spawn points and prefab — in the inspector.
    // Net: simulation only on the host; creatures are NetworkObjects.
    // The side's player resolves lazily by playerSide (in solo bound
    // in the inspector); a side without a player gets no wave.
    public class WaveRunner : MonoBehaviour
    {
        [SerializeField] WaveDef wave = null;
        [SerializeField] Creature creaturePrefab = null;
        [SerializeField] Transform[] spawnPoints = new Transform[0];
        [SerializeField] float failsafeSeconds = 300f;
        [SerializeField] Transform postTarget = null;
        // Solo: player bound in the inspector. Co-op: leave empty —
        // it is found by playerSide (host clientId=0, client=1).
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

        // Start, not OnEnable: runner.Events is created in GameLoopRunner.Awake,
        // and Awake order between objects is not guaranteed — by Start all Awakes
        // have already run.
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
                // A side without a player neither joins the night nor blocks its end.
                runner.ExpectWaveSide(playerSide, playerTarget != null);
            }
        }

        void Update()
        {
            if (!NetGuard.HostLike) return;
            _time += Time.deltaTime;
            if (runner.Phase != GamePhase.Night) return;

            ResolvePlayer();
            if (playerTarget == null) return; // no player on the side — no wave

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
