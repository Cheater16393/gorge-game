using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;
using Gorge.Core;

namespace Gorge.Traps
{
    // Daytime supply restock: every morning (Prep phase) scatters crates
    // over the points again — protection against soft-lock when ammo runs out.
    // The first Prep does not fire PhaseChanged (the phase is set before subscription),
    // so restock also runs in Start if already Prep.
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
            // First restock: offline — at once; in network — only once the
            // session is up, otherwise the crates do not become networked.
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

        // NetworkManager survives scene reload — unsubscribe,
        // otherwise restarts accumulate duplicate subscriptions.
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
