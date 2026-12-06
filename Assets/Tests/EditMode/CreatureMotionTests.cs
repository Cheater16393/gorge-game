using NUnit.Framework;
using UnityEngine;
using Gorge.Creatures;

namespace Gorge.Tests {

    public class CreatureMotionTests
    {
        // --- A1: burst pacing ---
        [Test] public void Pace_InBurst_FullSpeed()
            => Assert.AreEqual(1f, CreatureMotion.PaceMultiplier(0.5f, 0f, 2f, 0.6f, 0.15f));
        [Test] public void Pace_InPause_SlowsToFactor()
            => Assert.AreEqual(0.15f, CreatureMotion.PaceMultiplier(2.2f, 0f, 2f, 0.6f, 0.15f));
        [Test] public void Pace_WrapsCycle()
            => Assert.AreEqual(1f, CreatureMotion.PaceMultiplier(2.7f, 0f, 2f, 0.6f, 0.15f));
        [Test] public void Pace_PhaseShiftsCycle()
        {
            // One creature in pause, another with a phase shift — running. The swarm is off-beat.
            float slow = CreatureMotion.PaceMultiplier(2.2f, 0f, 2f, 0.6f, 0.15f);
            float fast = CreatureMotion.PaceMultiplier(2.2f, 1.5f, 2f, 0.6f, 0.15f);
            Assert.AreEqual(0.15f, slow);
            Assert.AreEqual(1f, fast);
        }

        // --- A2: zigzag ---
        [Test] public void Zigzag_FarAway_FullAmplitude()
        {
            float peakT = 0f; // sin(0)=0 — take a quarter period for the peak
            float freq = 0.5f; // 2s period, quarter = 0.5s
            peakT = 0.5f;
            float v = CreatureMotion.LateralOffset(peakT, 0f, freq, 1.5f, 30f, 20f, 4f);
            Assert.AreEqual(1.5f, v, 0.001f);
        }
        [Test] public void Zigzag_AtTarget_FadesToZero()
        {
            float v = CreatureMotion.LateralOffset(0.5f, 0f, 0.5f, 1.5f, 3f, 20f, 4f);
            Assert.AreEqual(0f, v, 0.001f);
        }
        [Test] public void Zigzag_BetweenFades_Linear()
        {
            // dist=12 exactly midway of 20..4 — half amplitude at the sine peak.
            float v = CreatureMotion.LateralOffset(0.5f, 0f, 0.5f, 1.5f, 12f, 20f, 4f);
            Assert.AreEqual(0.75f, v, 0.001f);
        }
        [Test] public void Zigzag_ZeroParams_NoOffset()
            => Assert.AreEqual(0f, CreatureMotion.LateralOffset(1f, 0f, 0f, 1.5f, 30f, 20f, 4f));

        // --- A3: swarm ---
        [Test] public void Cohesion_OneNeighborInRadius_PullsToward()
        {
            var nb = new[] { new Vector3(6f, 0f, 0f) };
            var v = CreatureMotion.CohesionOffset(Vector3.zero, nb, 1, 10f, 0.5f, 2f);
            Assert.Greater(v.x, 0f);
            Assert.AreEqual(0f, v.y);
        }
        [Test] public void Cohesion_NeighborBeyondRadius_NoPull()
        {
            var nb = new[] { new Vector3(30f, 0f, 0f) };
            var v = CreatureMotion.CohesionOffset(Vector3.zero, nb, 1, 10f, 0.5f, 2f);
            Assert.AreEqual(Vector3.zero, v);
        }
        [Test] public void Cohesion_Capped()
        {
            var nb = new[] { new Vector3(9f, 0f, 0f) };
            var v = CreatureMotion.CohesionOffset(Vector3.zero, nb, 1, 10f, 1f, 2f);
            Assert.LessOrEqual(v.magnitude, 2.001f);
        }
        [Test] public void Cohesion_SelfIgnored()
        {
            // A neighbour exactly at our position — that is ourselves, gives no pull.
            var nb = new[] { Vector3.zero };
            var v = CreatureMotion.CohesionOffset(Vector3.zero, nb, 1, 10f, 0.5f, 2f);
            Assert.AreEqual(Vector3.zero, v);
        }

        // --- A4: lunge ---
        [Test] public void Lunge_InCorridorClearCooldowned_Fires()
            => Assert.IsTrue(CreatureMotion.ShouldLunge(4f, 2.2f, 6f, true, 10f, 5f));
        [Test] public void Lunge_TooClose_NoFire()
            => Assert.IsFalse(CreatureMotion.ShouldLunge(2f, 2.2f, 6f, true, 10f, 5f));
        [Test] public void Lunge_NoClearShot_NoFire()
            => Assert.IsFalse(CreatureMotion.ShouldLunge(4f, 2.2f, 6f, false, 10f, 5f));
        [Test] public void Lunge_OnCooldown_NoFire()
            => Assert.IsFalse(CreatureMotion.ShouldLunge(4f, 2.2f, 6f, true, 10f, 12f));
        [Test] public void Lunge_BeyondMax_NoFire()
            => Assert.IsFalse(CreatureMotion.ShouldLunge(7f, 2.2f, 6f, true, 10f, 5f));

        // --- A5: watchdog ---
        // The caller accumulates displacement over the window and resets idleTime
        // on living motion — the function only compares time. No fps dependence.
        [Test] public void Stuck_IdleBeyondTimeout_Detected()
            => Assert.IsTrue(CreatureMotion.Stuck(3f, false, 2f));
        [Test] public void Stuck_Engaged_NeverStuck()
            => Assert.IsFalse(CreatureMotion.Stuck(30f, true, 2f));
        [Test] public void Stuck_BrieflyIdle_Tolerated()
            => Assert.IsFalse(CreatureMotion.Stuck(1f, false, 2f));
    }
}
