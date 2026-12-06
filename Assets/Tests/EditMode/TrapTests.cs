using NUnit.Framework;
using Gorge.Creatures;
using Gorge.Traps;

namespace Gorge.Tests {

    public class TrapTests
    {
        [Test]
        public void TryPlace_TooCloseToPost_Fails()
        {
            Assert.That(TrapPlacer.TryPlace(distToPost: 2f, hasGround: true, minPostDist: 5f), Is.False);
        }

        [Test]
        public void TryPlace_InAir_Fails()
        {
            Assert.That(TrapPlacer.TryPlace(distToPost: 20f, hasGround: false, minPostDist: 5f), Is.False);
        }

        [Test]
        public void InsideFortress_NoMine()
            => Assert.That(TrapPlacer.TryPlace(distToPost: 20f, hasGround: true,
                minPostDist: 2f, insideFortress: true), Is.False);

        [Test]
        public void TryPlace_OnGround_Succeeds()
        {
            Assert.That(TrapPlacer.TryPlace(distToPost: 20f, hasGround: true, minPostDist: 5f), Is.True);
        }

        [Test]
        public void Arm_ThenTrigger_DamagesOnce()
        {
            var trap = new TrapCore();
            Assert.That(trap.TryTrigger(), Is.False); // not armed — does not hit
            trap.Arm();
            Assert.That(trap.TryTrigger(), Is.True);  // triggered
            Assert.That(trap.TryTrigger(), Is.False); // second time — no
        }
    }

    public class TargetingTests
    {
        [Test]
        public void Nearest_PicksPlayer_WhenCloser()
            => Assert.That(Targeting.Nearest(distToPost: 30f, distToPlayer: 10f), Is.EqualTo(CreatureTarget.Player));

        [Test]
        public void Nearest_PicksPost_WhenCloserOrEqual()
            => Assert.That(Targeting.Nearest(distToPost: 10f, distToPlayer: 10f), Is.EqualTo(CreatureTarget.Post));
    }
}
