using UnityEngine;

namespace Gorge.Combat
{
    // Fortress at the post: defines inside/outside and holds references to door and heart.
    // The lower part is the groundHalf rectangle, the upper part (hall and balcony)
    // is the upper rectangle above upperHeight. Without this component all logic behaves as before.
    public sealed class Fortress : MonoBehaviour
    {
        [SerializeField] FortDoor door = null;
        [SerializeField] Transform heart = null;
        [SerializeField] Transform heartApproach = null;
        [SerializeField] Vector2 groundHalf = new Vector2(3.85f, 3.85f);
        [SerializeField] float upperHeight = 3.5f;
        [SerializeField] Rect upper = new Rect(-6.8f, -5f, 13.6f, 11.8f);

        public FortDoor Door => door;
        public Transform Heart => heart;
        public Transform HeartApproach => heartApproach;
        public bool Passable => door == null || door.Passable;

        // Inside: within the ground-floor rectangle, or above upperHeight
        // and within the upper rectangle (hall with balcony).
        public static bool IsInsideOffset(Vector3 offset, Vector2 groundHalf, float upperHeight, Rect upper)
        {
            if (Mathf.Abs(offset.x) < groundHalf.x && Mathf.Abs(offset.z) < groundHalf.y) return true;
            return offset.y > upperHeight && upper.Contains(new Vector2(offset.x, offset.z));
        }

        public bool IsInside(Vector3 world)
            => IsInsideOffset(transform.InverseTransformPoint(world), groundHalf, upperHeight, upper);

        // Separated by a wall: on opposite sides while the passage is closed.
        public static bool Separated(bool aInside, bool bInside, bool passable)
            => !passable && aInside != bInside;
    }
}
