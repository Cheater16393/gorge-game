using NUnit.Framework;
using System.Collections.Generic;
using Gorge.Creatures;

namespace Gorge.Tests {

    public class WaveDirectorTests
    {
        static WaveDirector Dir(float failsafe = 300f)
            => new(new List<WaveEntry> { new(2, 10f), new(1, 5f) }, failsafe);
        // schedule: t=0, t=10, t=15 — 3 creatures total

        [Test]
        public void SpawnDue_RespectsSchedule()
        {
            var d = Dir();
            Assert.That(d.SpawnDue(0f), Is.True);   // first at once
            d.NotifySpawned();
            Assert.That(d.SpawnDue(5f), Is.False);
            Assert.That(d.SpawnDue(10f), Is.True);
            d.NotifySpawned();
            Assert.That(d.SpawnDue(14f), Is.False);
            Assert.That(d.SpawnDue(15f), Is.True);
            d.NotifySpawned();
            Assert.That(d.SpawnDue(100f), Is.False); // all spawned
        }

        [Test]
        public void Cleared_WhenAllSpawnedAndDead()
        {
            var d = Dir();
            d.NotifySpawned();
            d.NotifySpawned();
            d.NotifySpawned(); // all three spawned
            Assert.That(d.Cleared, Is.False);
            d.NotifyCreatureDied();
            d.NotifyCreatureDied();
            Assert.That(d.Cleared, Is.False);
            d.NotifyCreatureDied();
            Assert.That(d.Cleared, Is.True);
            Assert.That(d.FailsafeTriggered, Is.False);
        }

        [Test]
        public void Failsafe_MarksCleared_AfterTimeout()
        {
            var d = Dir(failsafe: 60f);
            d.NotifySpawned(); // one of three, the rest stuck
            d.Tick(59f);
            Assert.That(d.Cleared, Is.False);
            d.Tick(61f);
            Assert.That(d.Cleared, Is.True);
            Assert.That(d.FailsafeTriggered, Is.True);
        }

        [Test]
        public void SpawnDue_False_AfterFailsafe()
        {
            var d = Dir(failsafe: 60f);
            d.Tick(61f);
            Assert.That(d.SpawnDue(62f), Is.False);
        }

        [Test]
        public void NotifyCreatureDied_CountsDown()
        {
            var d = Dir();
            d.NotifySpawned();
            d.NotifySpawned();
            Assert.That(d.Alive, Is.EqualTo(2));
            d.NotifyCreatureDied();
            Assert.That(d.Alive, Is.EqualTo(1));
        }
    }
}
