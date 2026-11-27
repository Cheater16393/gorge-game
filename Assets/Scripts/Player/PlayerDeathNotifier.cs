using UnityEngine;
using Gorge.Core;
using Gorge.Combat;

namespace Gorge.Player
{
    // Связка для PlayerRig: смерть здоровья игрока = провал забега.
    // На существах HealthBehaviour без этого компонента — они не кончают забег.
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
