using UnityEngine;

namespace Gorge.Creatures
{
    // Подвижка твари по фильму: рывками, зигзагом, роем. Чистые функции —
    // покрыты тестами, Unity-клей в Creature.cs.
    public static class CreatureMotion
    {
        // A1. Темп рывками: цикл «бег — замер». У каждой твари своя фаза,
        // стая не идёт в ногу. В паузе не стоит, а еле тащится (pauseFactor
        // маленький, но не ноль — застывшая тварь читается сломанной).
        public static float PaceMultiplier(float t, float phase,
            float burstTime, float pauseTime, float pauseFactor)
        {
            float cycle = burstTime + pauseTime;
            if (cycle <= 0f) return 1f;
            float local = Mathf.Repeat(t + phase, cycle);
            return local < burstTime ? 1f : pauseFactor;
        }

        // A2. Зигзаг: боковое смещение точки назначения, затухающее у цели —
        // в упоре тварь не виляет, а бьёт. fadeStart/fadeEnd — дистанции,
        // между ними амплитуда гасится линейно до нуля.
        public static float LateralOffset(float t, float phase,
            float frequency, float amplitude, float dist, float fadeStart, float fadeEnd)
        {
            if (amplitude <= 0f || frequency <= 0f) return 0f;
            float fade = Mathf.InverseLerp(fadeEnd, fadeStart, dist);
            if (fade <= 0f) return 0f;
            return Mathf.Sin((t + phase) * frequency * Mathf.PI * 2f) * amplitude * fade;
        }

        // A3. Стягивание к соседям: смещение к центроиду тех, кто в радиусе.
        // Волна накатывает плотными группами, а не равномерной цепочкой.
        // Раздвижку делает сам навмеш-агент — тут только тяга, без отталкивания.
        public static Vector3 CohesionOffset(Vector3 self, Vector3[] neighbors, int count,
            float radius, float strength, float cap)
        {
            if (neighbors == null || count <= 0) return Vector3.zero;
            var sum = Vector3.zero;
            int near = 0;
            float r2 = radius * radius;
            for (int i = 0; i < count && i < neighbors.Length; i++)
            {
                var d = neighbors[i] - self;
                d.y = 0f;
                if (d.sqrMagnitude > 0.0001f && d.sqrMagnitude <= r2)
                {
                    sum += neighbors[i];
                    near++;
                }
            }
            if (near == 0) return Vector3.zero;
            var pull = sum / near - self;
            pull.y = 0f;
            pull *= strength;
            return Vector3.ClampMagnitude(pull, cap);
        }

        // A4. Решение о броске: дистанция в коридоре (lungeMin..lungeMax),
        // чистая прямая, кулдаун прошёл. Ближе lungeMin уже обычный удар —
        // прыгать в упор незачем.
        public static bool ShouldLunge(float dist, float lungeMin, float lungeMax,
            bool clearShot, float now, float cooldownEnd)
        {
            return clearShot && dist > lungeMin && dist <= lungeMax && now >= cooldownEnd;
        }

        // A5. Сторож застревания: тварь не бьёт и не сдвинулась за окно —
        // пора принудительно перепрокладывать путь. Само окно копит вызывающий:
        // порог в кадре зависит от fps, порог смещения за секунды — нет.
        public static bool Stuck(float idleTime, bool engaged, float timeout)
        {
            if (engaged) return false;
            return idleTime >= timeout;
        }
    }
}
