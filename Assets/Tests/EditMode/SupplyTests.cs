using NUnit.Framework;
using Gorge.Traps;

namespace Gorge.Tests {

    public class SupplyTests
    {
        [Test]
        public void TestDayStartRestock_AmmoGrant()
        {
            var pile = new SupplyPile(ammoPerDay: 30);
            pile.Take(30); // emptied yesterday
            pile.Restock(); // morning of a new day
            Assert.That(pile.Take(1), Is.GreaterThan(0));
        }

        [Test]
        public void TestTake_RespectsPile()
        {
            var pile = new SupplyPile(ammoPerDay: 10);
            Assert.That(pile.Take(15), Is.EqualTo(10));
            Assert.That(pile.Take(1), Is.EqualTo(0));
        }

        [Test]
        public void TestAmmoPerDay_NeverZero()
        {
            var pile = new SupplyPile(ammoPerDay: 0); // config must not soft-lock
            Assert.That(pile.Take(1), Is.EqualTo(1));
        }
    }
}
