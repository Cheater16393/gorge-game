using UnityEngine;

namespace Gorge.Combat
{
    // Компонент-обёртка над чистым Health: даёт IDamageable на коллайдерах.
    public class HealthBehaviour : MonoBehaviour, IDamageable
    {
        [SerializeField] float maxHealth = 100f;

        public Health Inner { get; private set; } = null;
        public bool Dead => Inner.Dead;
        public event System.Action Died;
        // Для эффектов: аргумент — величина урона (0 не вызывает).
        public event System.Action<float> Damaged;

        void Awake()
        {
            Inner = new Health(maxHealth);
            Inner.Died += () => Died?.Invoke();
        }

        public void Damage(float amount)
        {
            if (Dead || amount <= 0f) return;
            Inner.Damage(amount);
            Damaged?.Invoke(amount);
        }
    }
}
