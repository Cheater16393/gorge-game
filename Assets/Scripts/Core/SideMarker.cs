using UnityEngine;

namespace Gorge.Core
{
    public enum SideRole { Spawn, Post, Supply }

    // Маркер «объект принадлежит стороне N» (0 = A/хост, 1 = B/клиент).
    // Вешается на точки спавна и на посты — по нему код решает,
    // что принадлежит чьей стороне, когда префаб общий.
    public class SideMarker : MonoBehaviour
    {
        [SerializeField] int side = 0;
        [SerializeField] SideRole role = SideRole.Spawn;
        public int Side => side;
        public SideRole Role => role;
    }
}
