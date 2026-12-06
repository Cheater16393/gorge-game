using UnityEngine;
using Gorge.Combat;

namespace Gorge.Traps
{
    // Supply crate: PlayerInteractor takes rounds into the weapon.
    // The crate stores its remainder: a partially taken crate stays in the world.
    public class SupplyPickup : MonoBehaviour
    {
        [SerializeField] int ammoAmount = 10;

        public int AmmoLeft => ammoAmount;

        // Takes up to `want` rounds, returns how many it gave.
        public int TakeAmmo(int want)
        {
            int taken = Mathf.Min(want, ammoAmount);
            ammoAmount -= taken;
            return taken;
        }
    }
}
