using UnityEngine;
using Gorge.Core;
using Gorge.Combat;

namespace Gorge.Player
{
    // Wiring for PlayerRig: player health death = run failed.
    // Creatures have HealthBehaviour without this component — they do not end the run.
    [RequireComponent(typeof(HealthBehaviour))]
    public class PlayerDeathNotifier : MonoBehaviour
    {
        [SerializeField] GameLoopRunner runner = null;

        void Awake()
        {
            if (runner == null) runner = FindAnyObjectByType<GameLoopRunner>();
            GetComponent<HealthBehaviour>().Died += () =>
            {
                if (NetGuard.HostLike) runner.NotifyPlayerDied();
            };
        }
    }
}
