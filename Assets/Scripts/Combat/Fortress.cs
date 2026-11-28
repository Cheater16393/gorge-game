using UnityEngine;

namespace Gorge.Combat
{
    // Крепость на посту: задаёт «внутри/снаружи» и держит ссылки на дверь и сердце.
    // Без этого компонента вся логика ведёт себя как раньше.
    public sealed class Fortress : MonoBehaviour
    {
        [SerializeField] FortDoor door = null;
        [SerializeField] Transform heart = null;
        [SerializeField] float wallRadius = 8.85f;
        [SerializeField] float upperHeight = 5.2f;
        [SerializeField] float upperRadius = 10.5f;

        public FortDoor Door => door;
        public Transform Heart => heart;
        public bool Passable => door == null || door.Passable;

        // Внутри: горизонтальный радиус меньше стены, либо выше верхнего
        // этажа и в радиусе балкона.
        public static bool IsInsideOffset(Vector3 offset, float wallRadius, float upperHeight, float upperRadius)
        {
            float r = Mathf.Sqrt(offset.x * offset.x + offset.z * offset.z);
            if (r < wallRadius) return true;
            return offset.y > upperHeight && r < upperRadius;
        }

        public bool IsInside(Vector3 world)
            => IsInsideOffset(transform.InverseTransformPoint(world), wallRadius, upperHeight, upperRadius);

        // Разделены стеной: по разные стороны при закрытом проходе.
        public static bool Separated(bool aInside, bool bInside, bool passable)
            => !passable && aInside != bInside;
    }
}
