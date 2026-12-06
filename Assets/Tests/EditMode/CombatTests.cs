using NUnit.Framework;
using Gorge.Combat;

namespace Gorge.Tests {

    public class HealthTests
    {
        [Test]
        public void Damage_ReducesCurrent()
        {
            var h = new Health(100f);
            h.Damage(30f);
            Assert.That(h.Current, Is.EqualTo(70f));
            Assert.That(h.Dead, Is.False);
        }

        [Test]
        public void Damage_AtZero_FiresDied_Once()
        {
            var h = new Health(10f);
            int died = 0;
            h.Died += () => died++;
            h.Damage(10f);
            h.Damage(50f); // already dead — not counted
            Assert.That(h.Dead, Is.True);
            Assert.That(h.Current, Is.EqualTo(0f));
            Assert.That(died, Is.EqualTo(1));
        }

        [Test]
        public void Damage_NegativeOrZero_Ignored()
        {
            var h = new Health(100f);
            h.Damage(0f);
            h.Damage(-10f);
            Assert.That(h.Current, Is.EqualTo(100f));
        }
    }

    public class HitscanWeaponTests
    {
        [Test]
        public void TryFire_WithoutAmmo_ReturnsFalse()
        {
            var w = new HitscanWeapon(damage: 25f, magazine: 5);
            Assert.That(w.TryFire(), Is.False);
            Assert.That(w.Ammo, Is.EqualTo(0));
        }

        [Test]
        public void TryFire_ConsumesAmmo()
        {
            var w = new HitscanWeapon(damage: 25f, magazine: 5);
            w.Reload(5);
            Assert.That(w.TryFire(), Is.True);
            Assert.That(w.Ammo, Is.EqualTo(4));
        }

        [Test]
        public void Reload_ClampsToMagazine()
        {
            var w = new HitscanWeapon(damage: 25f, magazine: 5);
            int taken = w.Reload(100);
            Assert.That(w.Ammo, Is.EqualTo(5));
            Assert.That(taken, Is.EqualTo(5));
        }

        [Test]
        public void Reload_ReturnsOnlyWhatFits()
        {
            var w = new HitscanWeapon(damage: 25f, magazine: 5);
            w.Reload(4);
            int taken = w.Reload(3);
            Assert.That(taken, Is.EqualTo(1));
            Assert.That(w.Ammo, Is.EqualTo(5));
        }

        [Test]
        public void Restore_AfterDeath_AliveFullAndCanDieAgain()
        {
            var h = new Health(200); var deaths = 0; h.Died += () => deaths++;
            h.Damage(500);
            h.Restore();
            Assert.AreEqual(200f, h.Current); Assert.IsFalse(h.Dead);
            h.Damage(500);
            Assert.AreEqual(2, deaths);
        }
    }
}
