using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;
using Gorge.Core;

namespace Gorge.Traps
{
    // Дневной ресток припасов: каждое утро (фаза Prep) заново раскидывает
    // ящики по точкам — защита от soft-lock, когда патроны кончились.
    // Первый Prep не шлёт PhaseChanged (фаза ставится до подписки),
    // поэтому ресток делается и в Start, если уже Prep.
    public class SupplyRunner : MonoBehaviour
    {
        [SerializeField] SupplyPickup cratePrefab = null;
        [SerializeField] Transform[] supplyPoints = new Transform[0];
        [SerializeField] GameLoopRunner runner = null;

        readonly List<GameObject> _crates = new();
        System.Action _onServerStarted;

        void Awake()
        {
            if (runner == null) runner = FindAnyObjectByType<GameLoopRunner>();
        }

        void Start()
        {
            runner.Events.PhaseChanged += OnPhase;
            // Первый ресток: оффлайн — сразу; в сети — только когда
            // сессия поднялась, иначе ящики не станут сетевыми.
            var nm = NetworkManager.Singleton;
            if (nm == null)
            {
                if (runner.Loop.Phase == GamePhase.Prep) Restock();
            }
            else
            {
                _onServerStarted = () =>
                {
                    if (NetGuard.HostLike && runner.Phase == GamePhase.Prep) Restock();
                };
                nm.OnServerStarted += _onServerStarted;
            }
        }

        // NetworkManager переживает перезагрузку сцены — отписываемся,
        // иначе рестарт накопит дубли подписок.
        void OnDestroy()
        {
            var nm = NetworkManager.Singleton;
            if (nm != null && _onServerStarted != null)
                nm.OnServerStarted -= _onServerStarted;
        }

        void OnDisable()
        {
            if (runner != null) runner.Events.PhaseChanged -= OnPhase;
        }

        void OnPhase(GamePhase phase)
        {
            if (phase == GamePhase.Prep && NetGuard.HostLike) Restock();
        }

        void Restock()
        {
            foreach (var c in _crates)
            {
                if (c == null) continue;
                var old = c.GetComponent<NetworkObject>();
                if (old != null && old.IsSpawned) old.Despawn();
                else Destroy(c);
            }
            _crates.Clear();
            foreach (var pt in supplyPoints)
            {
                var crate = Instantiate(cratePrefab.gameObject, pt.position, pt.rotation);
                var netObj = crate.GetComponent<NetworkObject>();
                if (netObj != null && NetworkManager.Singleton != null) netObj.Spawn();
                _crates.Add(crate);
            }
        }
    }
}
