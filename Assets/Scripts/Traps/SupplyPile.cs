using System;
namespace Gorge.Traps {

    // Склад припасов на день: ресток каждое утро, гарантированно >0
    // (защита от soft-lock, когда патроны и припасы кончились).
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

        // Забрать до amount; возвращает сколько реально выдано.
        public int Take(int amount)
        {
            int taken = Math.Min(amount, Available);
            Available -= taken;
            return taken;
        }
    }
}
