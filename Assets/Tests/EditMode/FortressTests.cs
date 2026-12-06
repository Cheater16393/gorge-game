using NUnit.Framework;
using UnityEngine;
using Gorge.Combat;

namespace Gorge.Tests {

    public class FortressTests
    {
        [TestCase(3.7f, 0f, 3.7f, true)]      // room corner
        [TestCase(-3.7f, 0f, -3.7f, true)]
        [TestCase(4.3f, 0f, 0f, false)]       // outside at mid-wall
        [TestCase(4.1f, 0f, 4.1f, false)]     // outside at the corner
        [TestCase(-3f, 6f, 0f, true)]         // on the stairs
        [TestCase(6.5f, 12f, 6.5f, true)]     // balcony corner
        [TestCase(0f, 12f, -5.5f, false)]     // behind the hall's rear wall
        [TestCase(6f, 0f, 6f, false)]         // on the ground under the balcony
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
        [TestCase(false, false, true, true)]   // opening an occupied doorway is allowed
        [TestCase(false, true, true, false)]   // closing an occupied one is not
        [TestCase(true, false, false, false)]
        public void DoorToggle(bool broken, bool open, bool occupied, bool can)
            => Assert.AreEqual(can, FortDoor.CanToggle(broken, open, occupied));

        [Test]
        public void DoorLabels()
        {
            Assert.AreEqual("Door 150/200", FortDoor.Label(false, false, 150, 200));
            Assert.AreEqual("Door open 200/200", FortDoor.Label(false, true, 200, 200));
            Assert.AreEqual("Door broken", FortDoor.Label(true, false, 0, 200));
        }
    }
}
