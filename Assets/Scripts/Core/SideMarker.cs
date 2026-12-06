using UnityEngine;

namespace Gorge.Core
{
    public enum SideRole { Spawn, Post, Supply }

    // Marker 'object belongs to side N' (0 = A/host, 1 = B/client).
    // Placed on spawn points and posts — the code uses it to decide
    // what belongs to whose side when the prefab is shared.
    public class SideMarker : MonoBehaviour
    {
        [SerializeField] int side = 0;
        [SerializeField] SideRole role = SideRole.Spawn;
        public int Side => side;
        public SideRole Role => role;
    }
}
