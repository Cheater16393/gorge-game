using UnityEngine;
using Gorge.Core;
using Gorge.Combat;

namespace Gorge.Base
{
    // Post: IDamageable with Integrity; post death = run failed.
    // Wraps HealthBehaviour — logic covered by HealthTests/GameLoopTests.
    [RequireComponent(typeof(HealthBehaviour))]
    public class PostObjective : MonoBehaviour
    {
        [SerializeField] GameLoopRunner runner = null;

        HealthBehaviour _hp = null;

        public float Integrity => _hp.Inner.Current;

        void Awake()
        {
            _hp = GetComponent<HealthBehaviour>();
            _hp.Died += () =>
            {
                if (NetGuard.HostLike) runner.NotifyPostDestroyed();
            };
        }
    }
}
