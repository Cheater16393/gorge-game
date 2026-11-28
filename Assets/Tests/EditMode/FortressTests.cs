using NUnit.Framework;
using UnityEngine;
using Gorge.Combat;

namespace Gorge.Tests {

    public class FortressTests
    {
        [TestCase(3.7f, 0f, 3.7f, true)]      // угол комнаты
        [TestCase(-3.7f, 0f, -3.7f, true)]
        [TestCase(4.3f, 0f, 0f, false)]       // снаружи у середины стены
        [TestCase(4.1f, 0f, 4.1f, false)]     // снаружи у угла
        [TestCase(-3f, 6f, 0f, true)]         // на лестнице
        [TestCase(6.5f, 12f, 6.5f, true)]     // угол балкона
        [TestCase(0f, 12f, -5.5f, false)]     // за задней стеной зала
        [TestCase(6f, 0f, 6f, false)]         // на земле под балконом
        public void InsideByOffset(float x, float y, float z, bool inside)
            => Assert.AreEqual(inside, Fortress.IsInsideOffset(new Vector3(x, y, z),
                new Vector2(3.85f, 3.85f), 3.5f, new Rect(-6.8f, -5f, 13.6f, 11.8f)));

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
