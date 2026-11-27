namespace Gorge.Combat {

    public interface IDamageable
    {
        void Damage(float amount);
        bool Dead { get; }
    }
}
