using System.Collections.Generic;
using UnityEngine;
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

        void Awake()
        {
            if (runner == null) runner = FindAnyObjectByType<GameLoopRunner>();
        }

        void Start()
        {
            runner.Events.PhaseChanged += OnPhase;
            if (runner.Loop.Phase == GamePhase.Prep) Restock();
        }

        void OnDisable()
        {
            if (runner != null) runner.Events.PhaseChanged -= OnPhase;
        }

        void OnPhase(GamePhase phase)
        {
            if (phase == GamePhase.Prep) Restock();
        }

        void Restock()
        {
            foreach (var c in _crates)
                if (c != null) Destroy(c);
            _crates.Clear();
            foreach (var pt in supplyPoints)
                _crates.Add(Instantiate(cratePrefab.gameObject, pt.position, pt.rotation));
        }
    }
}
