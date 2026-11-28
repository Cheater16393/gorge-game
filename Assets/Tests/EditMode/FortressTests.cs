using NUnit.Framework;
using UnityEngine;
using Gorge.Combat;

namespace Gorge.Tests {

    public class FortressTests
    {
        [TestCase(0, 0, 8f, true)]      // у стены внутри
        [TestCase(0, 0, 9.3f, false)]   // снаружи вплотную
        [TestCase(0, 20.9f, 9.8f, true)]  // балкон
        [TestCase(0, 20.9f, 11f, false)]
        public void InsideByOffset(float x, float y, float z, bool inside)
            => Assert.AreEqual(inside, Fortress.IsInsideOffset(new Vector3(x, y, z), 8.85f, 5.2f, 10.5f));

        [TestCase(true, false, false, true)]
        [TestCase(false, true, false, true)]
        [TestCase(true, false, true, false)]
        [TestCase(true, true, false, false)]
        public void WallsSeparate(bool a, bool b, bool passable, bool separated)
            => Assert.AreEqual(separated, Fortress.Separated(a, b, passable));

        [TestCase(false, false, false, true)]
        [TestCase(false, false, true, true)]   // открыть занятый можно
        [TestCase(false, true, true, false)]   // закрыть занятый нельзя
        [TestCase(true, false, false, false)]
        public void DoorToggle(bool broken, bool open, bool occupied, bool can)
            => Assert.AreEqual(can, FortDoor.CanToggle(broken, open, occupied));

        [Test]
        public void DoorLabels()
        {
            Assert.AreEqual("Дверь 150/200", FortDoor.Label(false, false, 150, 200));
            Assert.AreEqual("Дверь открыта 200/200", FortDoor.Label(false, true, 200, 200));
            Assert.AreEqual("Дверь выломана", FortDoor.Label(true, false, 0, 200));
        }
    }
}
