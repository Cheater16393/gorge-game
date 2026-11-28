using UnityEngine;

namespace Gorge.Combat
{
    // Контур крепости для «расстояния до поста»: триггер-коллайдеры на
    // дочерних объектах. Без зон ведёт себя как прежнее расстояние до центра.
    public sealed class HitZones : MonoBehaviour
    {
        Collider[] _zones;

        void Collect(Transform root)
        {
            var all = root.GetComponentsInChildren<Collider>(false);
            var list = new System.Collections.Generic.List<Collider>();
            foreach (var c in all)
            {
                if (!c.isTrigger) continue;
                if (c.transform == root) continue; // коллайдер на самом target — не зона
                // чужая зона: ближайший HitZones вверх по иерархии — не этот объект
                var owner = c.GetComponentInParent<HitZones>();
                if (owner != null && owner.transform != root) continue;
                list.Add(c);
            }
            _zones = list.ToArray();
        }

        public static float DistanceTo(Transform target, Vector3 from, out Vector3 aimPoint)
        {
            var hz = target.GetComponent<HitZones>();
            if (hz != null)
            {
                if (hz._zones == null) hz.Collect(target);
                if (hz._zones.Length > 0)
                {
                    float best = float.MaxValue;
                    Vector3 bestPt = target.position;
                    foreach (var z in hz._zones)
                    {
                        // горизонтальное расстояние: запрос на высоте зоны
                        var probe = new Vector3(from.x, z.bounds.center.y, from.z);
                        Vector3 cp = z.ClosestPoint(probe);
                        float dx = cp.x - from.x, dz = cp.z - from.z;
                        float d = Mathf.Sqrt(dx * dx + dz * dz);
                        if (d < best) { best = d; bestPt = cp; }
                    }
                    aimPoint = new Vector3(bestPt.x, from.y, bestPt.z);
                    return best;
                }
            }
            aimPoint = target.position;
            return Vector3.Distance(from, target.position);
        }
    }
}
