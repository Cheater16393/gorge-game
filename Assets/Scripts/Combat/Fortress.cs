using UnityEngine;

namespace Gorge.Combat
{
    // Крепость на посту: задаёт «внутри/снаружи» и держит ссылки на дверь и сердце.
    // Низ — прямоугольник groundHalf, верх (зал и балкон) — прямоугольник upper
    // выше upperHeight. Без этого компонента вся логика ведёт себя как раньше.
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

        // Внутри: в прямоугольнике нижнего этажа, либо выше upperHeight
        // и в прямоугольнике верха (зал с балконом).
        public static bool IsInsideOffset(Vector3 offset, Vector2 groundHalf, float upperHeight, Rect upper)
        {
            if (Mathf.Abs(offset.x) < groundHalf.x && Mathf.Abs(offset.z) < groundHalf.y) return true;
            return offset.y > upperHeight && upper.Contains(new Vector2(offset.x, offset.z));
        }

        public bool IsInside(Vector3 world)
            => IsInsideOffset(transform.InverseTransformPoint(world), groundHalf, upperHeight, upper);

        // Разделены стеной: по разные стороны при закрытом проходе.
        public static bool Separated(bool aInside, bool bInside, bool passable)
            => !passable && aInside != bInside;
    }
}
