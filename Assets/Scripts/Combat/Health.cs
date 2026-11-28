using System;
namespace Gorge.Combat {

    public class Health : IDamageable
    {
        readonly float _max;

        public Health(float max)
        {
            _max = max;
            Current = max;
        }

        public float Max => _max;
        public float Current { get; private set; }
        public bool Dead { get; private set; }
        public event Action Died;

        public void Restore()
        {
            Current = _max;
            Dead = false;
        }

        public void Damage(float amount)
        {
            if (Dead || amount <= 0f) return;
            Current = Math.Max(0f, Current - amount);
            if (Current == 0f)
            {
                Dead = true;
                Died?.Invoke();
            }
        }
    }
}
