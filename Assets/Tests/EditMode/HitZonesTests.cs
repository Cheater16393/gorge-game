using NUnit.Framework;
using UnityEngine;
using Gorge.Combat;
using Gorge.Creatures;

namespace Gorge.Tests {

    public class HitZonesTests
    {
        GameObject _post;

        [SetUp] public void SetUp() => _post = new GameObject("post");
        [TearDown] public void TearDown() => Object.DestroyImmediate(_post);

        T Child<T>(string name) where T : Collider
        {
            var go = new GameObject(name);
            go.transform.SetParent(_post.transform, false);
            var c = go.AddComponent<T>();
            c.isTrigger = true;
            return c;
        }

        void Fortress()
        {
            _post.AddComponent<HitZones>();
            var round = Child<CapsuleCollider>("HitZoneBase");
            round.radius = 9.6f; round.height = 30f; round.center = new Vector3(0, 1, 0);
            var door = Child<BoxCollider>("HitZoneEntrance");
            door.center = new Vector3(0, 1, -11.15f); door.size = new Vector3(8, 6, 4.3f);
        }

        float Distance(Vector3 from, out Vector3 aim)
        {
            Physics.SyncTransforms();
            return HitZones.DistanceTo(_post.transform, from, out aim);
        }

        [Test]
        public void NoComponent_PlainDistanceToTransform()
        {
            Assert.That(Distance(new Vector3(3, 4, 0), out var aim), Is.EqualTo(5f).Within(.001f));
            Assert.That(aim, Is.EqualTo(Vector3.zero));
        }

        [Test]
        public void OwnAndSolidColliders_AreNotZones()
        {
            _post.AddComponent<HitZones>();
            _post.AddComponent<CapsuleCollider>().isTrigger = true;
            Child<BoxCollider>("solid").isTrigger = false;
            Assert.That(Distance(new Vector3(3, 4, 0), out _), Is.EqualTo(5f).Within(.001f));
        }

        [Test]
        public void OutsideZone_FlatDistanceToSurface()
        {
            Fortress();
            Assert.That(Distance(new Vector3(0, 0, 19), out var aim), Is.EqualTo(9.4f).Within(.01f));
            Assert.That(Vector3.Distance(aim, new Vector3(0, 0, 9.6f)), Is.LessThan(.02f));
        }

        [Test]
        public void Height_IsIgnored()
        {
            Fortress();
            Assert.That(Distance(new Vector3(0, 5, 19), out _), Is.EqualTo(9.4f).Within(.01f));
        }

        [Test]
        public void InsideZone_IsZero()
        {
            Fortress();
            Assert.That(Distance(new Vector3(0, 0, 5), out _), Is.EqualTo(0f).Within(.001f));
        }

        [Test]
        public void NearestZoneWins_BehindTheEntrance()
        {
            Fortress();
            Assert.That(Distance(new Vector3(0, 0, -15), out _), Is.EqualTo(1.7f).Within(.01f));
        }

        [Test]
        public void NestedOwnerZones_AreNotMine()
        {
            Fortress();
            var door = new GameObject("door");
            door.transform.SetParent(_post.transform, false);
            door.transform.localPosition = new Vector3(0, 0, -30);
            door.AddComponent<HitZones>();
            var z = new GameObject("z");
            z.transform.SetParent(door.transform, false);
            z.AddComponent<BoxCollider>().isTrigger = true;
            Assert.That(Distance(new Vector3(0, 0, -29), out _), Is.GreaterThan(14f));
            Object.DestroyImmediate(door);
        }

        [Test]
        public void WallCloserThanPlayer_FortressIsChosen()
        {
            Fortress();
            var wall = Distance(new Vector3(0, 0, 12), out _); // 2.4 m to the wall, 12 m to the axis
            Assert.That(Targeting.Nearest(wall, 4f), Is.EqualTo(CreatureTarget.Post));
        }
    }
}
