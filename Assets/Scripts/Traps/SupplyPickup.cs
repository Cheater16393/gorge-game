using UnityEngine;
using Gorge.Combat;

namespace Gorge.Traps
{
    // Ящик припасов: PlayerInteractor берёт патроны в оружие.
    // Ящик хранит остаток: частично взятый ящик остаётся в мире.
    public class SupplyPickup : MonoBehaviour
    {
        [SerializeField] int ammoAmount = 10;

        public int AmmoLeft => ammoAmount;

        // Забирает до `want` патронов, возвращает сколько отдал.
        public int TakeAmmo(int want)
        {
            int taken = Mathf.Min(want, ammoAmount);
            ammoAmount -= taken;
            return taken;
        }
    }
}
