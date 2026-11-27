using UnityEngine;
using Gorge.Core;
using Gorge.Combat;

namespace Gorge.Base
{
    // Пост: IDamageable с Integrity; смерть поста = провал забега.
    // Оборачивает HealthBehaviour — логика покрыта HealthTests/GameLoopTests.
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
