using UnityEngine;

namespace Gorge.Combat
{
    // Компонент-обёртка над чистым Health: даёт IDamageable на коллайдерах.
    public class HealthBehaviour : MonoBehaviour, IDamageable
    {
        [SerializeField] float maxHealth = 100f;

        public Health Inner { get; private set; } = null!;
        public bool Dead => Inner.Dead;
        public event System.Action? Died;

        void Awake()
        {
            Inner = new Health(maxHealth);
            Inner.Died += () => Died?.Invoke();
        }

        public void Damage(float amount) => Inner.Damage(amount);
    }
}
