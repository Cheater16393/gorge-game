using System;
namespace Gorge.Traps {

    // Supply stockpile for the day: restocks every morning, guaranteed >0
    // (soft-lock protection when ammo and supplies run out).
    public class SupplyPile
    {
        readonly int _perDay;

        public SupplyPile(int ammoPerDay)
        {
            _perDay = Math.Max(1, ammoPerDay);
            Restock();
        }

        public int Available { get; private set; }

        public void Restock() => Available = _perDay;

        // Take up to amount; returns how much was actually given.
        public int Take(int amount)
        {
            int taken = Math.Min(amount, Available);
            Available -= taken;
            return taken;
        }
    }
}
