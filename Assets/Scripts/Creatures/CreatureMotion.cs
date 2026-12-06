using UnityEngine;

namespace Gorge.Creatures
{
    // Film-style creature motion: bursts, zigzag, swarm. Pure functions —
    // covered by tests; the Unity glue lives in Creature.cs.
    public static class CreatureMotion
    {
        // A1. Burst pacing: a run-freeze cycle. Each creature has its own phase,
        // the swarm does not march in step. During the pause it does not stand still
        // but barely crawls (pauseFactor small but non-zero — a frozen creature reads as broken).
        public static float PaceMultiplier(float t, float phase,
            float burstTime, float pauseTime, float pauseFactor)
        {
            float cycle = burstTime + pauseTime;
            if (cycle <= 0f) return 1f;
            float local = Mathf.Repeat(t + phase, cycle);
            return local < burstTime ? 1f : pauseFactor;
        }

        // A2. Zigzag: lateral offset of the destination, decaying near the target —
        // point blank the creature does not weave, it hits. fadeStart/fadeEnd are distances;
        // between them the amplitude decays linearly to zero.
        public static float LateralOffset(float t, float phase,
            float frequency, float amplitude, float dist, float fadeStart, float fadeEnd)
        {
            if (amplitude <= 0f || frequency <= 0f) return 0f;
            float fade = Mathf.InverseLerp(fadeEnd, fadeStart, dist);
            if (fade <= 0f) return 0f;
            return Mathf.Sin((t + phase) * frequency * Mathf.PI * 2f) * amplitude * fade;
        }

        // A3. Pull toward neighbours: offset toward the centroid of those within radius.
        // The wave rolls in dense packs instead of an even chain.
        // Separation is the navmesh agent's own job — here only attraction, no repulsion.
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

        // A4. Lunge decision: distance within the corridor (lungeMin..lungeMax),
        // clear line, cooldown elapsed. Closer than lungeMin the plain hit already applies —
        // no point leaping point blank.
        public static bool ShouldLunge(float dist, float lungeMin, float lungeMax,
            bool clearShot, float now, float cooldownEnd)
        {
            return clearShot && dist > lungeMin && dist <= lungeMax && now >= cooldownEnd;
        }

        // A5. Stuck watchdog: creature not hitting and not displaced over the window —
        // time to force a re-path. The window itself is accumulated by the caller:
        // a per-frame threshold depends on fps, a displacement-over-seconds threshold does not.
        public static bool Stuck(float idleTime, bool engaged, float timeout)
        {
            if (engaged) return false;
            return idleTime >= timeout;
        }
    }
}
