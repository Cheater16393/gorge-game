using UnityEngine;
using Gorge.Combat;

namespace Gorge.Traps
{
    // Ящик припасов: PlayerInteractor берёт его и грузит патроны в оружие.
    public class SupplyPickup : MonoBehaviour
    {
        [SerializeField] int ammoAmount = 10;

        public int TakeAmmo() => ammoAmount;
    }
}
