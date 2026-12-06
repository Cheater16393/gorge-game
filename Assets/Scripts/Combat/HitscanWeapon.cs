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

        // Raycast and Damage application — on the Unity side (WeaponShooter).
        // Here only the spend: true = the shot happened, round spent.
        public bool TryFire()
        {
            if (Ammo <= 0) return false;
            Ammo--;
            return true;
        }

        // Returns how many rounds actually fit (for deducting from the stockpile).
        public int Reload(int amount)
        {
            int taken = Math.Min(amount, _magazine - Ammo);
            Ammo += Math.Max(0, taken);
            return Math.Max(0, taken);
        }
    }
}
