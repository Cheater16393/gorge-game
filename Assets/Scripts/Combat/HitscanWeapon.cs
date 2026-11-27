using System;
namespace Gorge.Combat {

    public class HitscanWeapon
    {
        readonly int _magazine;

        public HitscanWeapon(float damage, int magazine)
        {
            Damage = damage;
            _magazine = magazine;
        }

        public float Damage { get; }
        public int Ammo { get; private set; }
        public int FreeSpace => _magazine - Ammo;

        // Рейкаст и нанесение Damage — на стороне Unity (WeaponShooter).
        // Здесь только расход: true = выстрел состоялся, патрон списан.
        public bool TryFire()
        {
            if (Ammo <= 0) return false;
            Ammo--;
            return true;
        }

        // Возвращает, сколько патронов реально вошло (для списания со склада).
        public int Reload(int amount)
        {
            int taken = Math.Min(amount, _magazine - Ammo);
            Ammo += Math.Max(0, taken);
            return Math.Max(0, taken);
        }
    }
}
