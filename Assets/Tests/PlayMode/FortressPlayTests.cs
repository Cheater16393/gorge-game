using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;
using Gorge.Combat;
using Gorge.Creatures;

namespace Gorge.Tests
{
    // The fortress in a live game: what pure-function tests cannot see.
    // No scene needed: door, fortress and a piece of navmesh are created right
    // here, far from the origin.
    public class FortressPlayTests
    {
        static readonly Vector3 Origin = new Vector3(1000f, 0f, 1000f);

        readonly List<GameObject> _made = new List<GameObject>();
        NavMeshDataInstance _navmesh;

        [TearDown]
        public void TearDown()
        {
            foreach (var go in _made)
                if (go != null) Object.DestroyImmediate(go);
            _made.Clear();
            if (_navmesh.valid) _navmesh.Remove();
        }

        GameObject Make(string name, Vector3 at)
        {
            var go = new GameObject(name);
            go.transform.position = at;
            _made.Add(go);
            return go;
        }

        static void Set(object target, string field, object value)
            => target.GetType()
                .GetField(field, BindingFlags.NonPublic | BindingFlags.Instance)
                .SetValue(target, value);

        // Door fields are set before Awake: the object is enabled after setup.
        FortDoor Door(Vector3 at, out GameObject leaf, out NavMeshObstacle obstacle)
        {
            var go = Make("door", at);
            go.SetActive(false);
            var door = go.AddComponent<FortDoor>();
            leaf = new GameObject("leaf");
            leaf.transform.SetParent(go.transform, false);
            leaf.AddComponent<BoxCollider>();
            var ob = new GameObject("obstacle");
            ob.transform.SetParent(go.transform, false);
            obstacle = ob.AddComponent<NavMeshObstacle>();
            Set(door, "leaf", leaf.transform);
            Set(door, "obstacle", obstacle);
            go.SetActive(true);
            return door;
        }

        Fortress FortressAt(Vector3 at, float wallRadius, FortDoor door)
        {
            var fort = Make("fortress", at).AddComponent<Fortress>();
            Set(fort, "groundHalf", new Vector2(wallRadius, wallRadius));
            Set(fort, "door", door);
            return fort;
        }

        [UnityTest]
        public IEnumerator BrokenDoor_OpensForReal_AndNewDayClosesIt()
        {
            var door = Door(Origin, out var leaf, out var obstacle);
            yield return null;
            Assert.IsTrue(leaf.activeSelf && obstacle.enabled, "an intact closed door must stand");

            door.Health.Damage(100000f);
            yield return null;
            Assert.IsTrue(door.Passable);
            Assert.IsFalse(leaf.activeSelf, "the broken door leaf stayed in place");
            Assert.IsFalse(obstacle.enabled, "the broken door still carves the navmesh");

            door.ResetForNewDay();
            yield return null;
            Assert.IsFalse(door.Passable);
            Assert.IsTrue(leaf.activeSelf, "new day: the leaf did not return");
            Assert.IsTrue(obstacle.enabled, "new day: the passage is not blocked");
        }

        class Victim : IDamageable
        {
            public System.Func<bool> AttackerOutside;
            public int fromOutside, fromInside;
            public bool Dead => false;
            public void Damage(float amount)
            {
                if (AttackerOutside()) fromOutside++;
                else fromInside++;
            }
        }

        // Passage open, but a wall between creature and player: no hitting from
        // outside; the creature must walk in and hit only once inside.
        [UnityTest]
        public IEnumerator OpenPassage_CreatureHitsOnlyFromTheSameSide()
        {
            var floor = new NavMeshBuildSource
            {
                shape = NavMeshBuildSourceShape.Box,
                size = new Vector3(40f, 0.1f, 40f),
                transform = Matrix4x4.TRS(Origin + Vector3.down * 0.05f, Quaternion.identity, Vector3.one)
            };
            var data = NavMeshBuilder.BuildNavMeshData(NavMesh.GetSettingsByID(0),
                new List<NavMeshBuildSource> { floor },
                new Bounds(Origin, new Vector3(50f, 10f, 50f)), Vector3.zero, Quaternion.identity);
            _navmesh = NavMesh.AddNavMeshData(data);

            var fort = FortressAt(Origin, 3f, null); // no door — passage open
            var player = Make("player", Origin + new Vector3(2.5f, 0f, 0f));

            var body = Make("creature", Origin + new Vector3(4f, 0f, 0f));
            body.AddComponent<NavMeshAgent>().speed = 1f;
            body.AddComponent<HealthBehaviour>();
            var creature = body.AddComponent<Creature>();
            var victim = new Victim { AttackerOutside = () => !fort.IsInside(body.transform.position) };
            creature.Init(new WaveDirector(new WaveEntry[0], 999f), fort.transform,
                player.transform, new Victim { AttackerOutside = () => false }, victim,
                CreatureRole.Heart);

            float until = Time.time + 6f;
            while (Time.time < until && victim.fromInside == 0) yield return null;

            Assert.AreEqual(0, victim.fromOutside, "creature hit the player through the wall from outside");
            Assert.Greater(victim.fromInside, 0, "creature did not enter and hit");
        }

        class Heart : IDamageable
        {
            public System.Func<float> AttackerHeight;
            public int fromAbove, fromFloor;
            public bool Dead => false;
            public void Damage(float amount)
            {
                if (AttackerHeight() > 2.5f) fromAbove++;
                else fromFloor++;
            }
        }

        static NavMeshBuildSource Slab(Vector3 centre, Vector3 size, float tilt = 0f)
            => new NavMeshBuildSource
            {
                shape = NavMeshBuildSourceShape.Box,
                size = size,
                transform = Matrix4x4.TRS(Origin + centre, Quaternion.Euler(0f, 0f, tilt), Vector3.one)
            };

        // Heart at the origin. Above it at 8 m a platform that ends edge metres
        // short of the axis; on its other side a descent to the floor.
        // The creature is placed on the platform with the goal 'heart'.
        IEnumerator HeartFromUpstairs(float edge, Heart heart)
        {
            var sources = new List<NavMeshBuildSource>
            {
                Slab(new Vector3(0f, -0.05f, 0f), new Vector3(60f, 0.1f, 20f)),
                Slab(new Vector3((edge + 8f) / 2f, 7.95f, 0f), new Vector3(8f - edge, 0.1f, 4f)),
                Slab(new Vector3(16f, 3.95f, 0f), new Vector3(17.89f, 0.1f, 4f), -26.57f)
            };
            var data = NavMeshBuilder.BuildNavMeshData(NavMesh.GetSettingsByID(0), sources,
                new Bounds(Origin, new Vector3(70f, 30f, 30f)), Vector3.zero, Quaternion.identity);
            _navmesh = NavMesh.AddNavMeshData(data);

            var fort = FortressAt(Origin, 40f, null);
            var core = Make("heart", Origin);
            core.AddComponent<HitZones>();
            var zone = new GameObject("zone");
            zone.transform.SetParent(core.transform, false);
            var capsule = zone.AddComponent<CapsuleCollider>();
            capsule.isTrigger = true;
            capsule.radius = 0.9f;
            capsule.height = 3f;
            capsule.center = new Vector3(0f, 0.9f, 0f);
            Set(fort, "heart", core.transform);

            var body = Make("creature", Origin + new Vector3(6f, 8f, 0f));
            var agent = body.AddComponent<NavMeshAgent>();
            agent.speed = 10f;
            agent.acceleration = 60f;
            agent.angularSpeed = 720f;
            body.AddComponent<HealthBehaviour>();
            var creature = body.AddComponent<Creature>();
            heart.AttackerHeight = () => body.transform.position.y - Origin.y;
            Physics.SyncTransforms();
            yield return null;
            Assert.Greater(body.transform.position.y - Origin.y, 7f, "creature must start upstairs");
            creature.Init(new WaveDirector(new WaveEntry[0], 999f), fort.transform,
                null, heart, null, CreatureRole.Heart);

            float until = Time.time + 15f;
            while (Time.time < until && heart.fromFloor == 0) yield return null;
        }

        // The platform stops short of the heart by a strike's width: the creature
        // must not freeze at the edge but descend and hit from the floor.
        [UnityTest]
        public IEnumerator UpstairsCreature_GoesDownToTheHeart()
        {
            var heart = new Heart();
            yield return HeartFromUpstairs(3f, heart);
            Assert.Greater(heart.fromFloor, 0, "creature stayed upstairs and never reached the heart");
        }

        // The platform overhangs the heart: no hitting through the floor.
        [UnityTest]
        public IEnumerator UpstairsCreature_DoesNotHitTheHeartThroughTheFloor()
        {
            var heart = new Heart();
            yield return HeartFromUpstairs(1.5f, heart);
            Assert.AreEqual(0, heart.fromAbove, "creature hit the heart from the upper floor");
            Assert.Greater(heart.fromFloor, 0, "creature did not descend to the heart");
        }

        // Hunter inside, player far outside, heart closer than the player. Once
        // out of the doorway the hunter must not reconsider and turn back.
        [UnityTest]
        public IEnumerator Hunter_FollowsThePlayerOutOfTheDoorway()
        {
            var data = NavMeshBuilder.BuildNavMeshData(NavMesh.GetSettingsByID(0),
                new List<NavMeshBuildSource> { Slab(new Vector3(0f, -0.05f, 0f), new Vector3(60f, 0.1f, 60f)) },
                new Bounds(Origin, new Vector3(70f, 10f, 70f)), Vector3.zero, Quaternion.identity);
            _navmesh = NavMesh.AddNavMeshData(data);

            var fort = FortressAt(Origin, 5f, null); // no door — passage open
            Set(fort, "heart", Make("heart", Origin).transform);
            var player = Make("player", Origin + new Vector3(20f, 0f, 0f));

            var body = Make("creature", Origin + new Vector3(3.5f, 0f, 0f));
            var agent = body.AddComponent<NavMeshAgent>();
            agent.speed = 10f;
            agent.acceleration = 60f;
            body.AddComponent<HealthBehaviour>();
            var creature = body.AddComponent<Creature>();
            var victim = new Victim { AttackerOutside = () => !fort.IsInside(body.transform.position) };
            var heart = new Victim { AttackerOutside = () => false };
            creature.Init(new WaveDirector(new WaveEntry[0], 999f), fort.transform,
                player.transform, heart, victim, CreatureRole.Hunter);

            float until = Time.time + 8f;
            while (Time.time < until && victim.fromOutside == 0) yield return null;

            Assert.Greater(victim.fromOutside, 0, "hunter did not chase the player beyond the walls: "
                + $"stayed at {Vector3.Distance(body.transform.position, Origin):0.0} m from the axis");
        }

        // A corridor and two dead-end passages above it: the player in the lower,
        // the heart in the upper. Straight-line both are close, but the entrance to
        // the player is at the corridor's right end (x = right), to the heart — at
        // the left (x = -left). lift — how high the player is lifted off the floor
        // after the creature has already seen him: this is how the crowd shoves him.
        IEnumerator TwoWaysInside(float right, float left, Victim player, Victim heart, float lift = 0f)
        {
            var sources = new List<NavMeshBuildSource>
            {
                Slab(new Vector3((right - left) / 2f, -0.05f, 0f), new Vector3(right + left + 2f, 0.1f, 2f)),
                Slab(new Vector3(right, -0.05f, 1.25f), new Vector3(2f, 0.1f, 4.5f)),
                Slab(new Vector3((right - 2f) / 2f, -0.05f, 2.5f), new Vector3(right + 4f, 0.1f, 2f)),
                Slab(new Vector3(-left, -0.05f, 3f), new Vector3(2f, 0.1f, 8f)),
                Slab(new Vector3((2f - left) / 2f, -0.05f, 6f), new Vector3(left + 4f, 0.1f, 2f))
            };
            var data = NavMeshBuilder.BuildNavMeshData(NavMesh.GetSettingsByID(0), sources,
                new Bounds(Origin, new Vector3(60f, 10f, 30f)), Vector3.zero, Quaternion.identity);
            _navmesh = NavMesh.AddNavMeshData(data);

            var fort = FortressAt(Origin, 30f, null);
            var core = Make("heart", Origin + new Vector3(2f, 0f, 6f));
            Set(fort, "heart", core.transform);
            var target = Make("player", Origin + new Vector3(-2f, 0f, 2.8f));

            var body = Make("creature", Origin);
            var agent = body.AddComponent<NavMeshAgent>();
            agent.speed = 10f;
            agent.acceleration = 60f;
            agent.angularSpeed = 720f;
            body.AddComponent<HealthBehaviour>();
            var creature = body.AddComponent<Creature>();
            player.AttackerOutside = heart.AttackerOutside = () => false;
            yield return null;
            creature.Init(new WaveDirector(new WaveEntry[0], 999f), fort.transform,
                target.transform, heart, player, CreatureRole.Wall);
            if (lift > 0f)
            {
                yield return null;
                target.transform.position += Vector3.up * lift;
            }

            float until = Time.time + 10f;
            while (Time.time < until && player.fromInside + heart.fromInside == 0) yield return null;

            var at = body.transform.position - Origin;
            TestContext.WriteLine($"creature at x={at.x:0.0} z={at.z:0.0}");
            Assert.Greater(player.fromInside + heart.fromInside, 0,
                $"creature dithers and hits nobody: stuck at x={at.x:0.0} z={at.z:0.0}");
        }

        // The walk to the player is shorter than to the heart: the creature must
        // reach the player instead of changing its mind every step.
        [UnityTest]
        public IEnumerator InsideCreature_WalksToThePlayer_WithoutDithering()
        {
            var player = new Victim();
            var heart = new Victim();
            yield return TwoWaysInside(8f, 8f, player, heart);
            Assert.Greater(player.fromInside, 0, "creature did not reach the player");
            Assert.AreEqual(0, heart.fromInside);
        }

        // The player got lifted off the floor and is off the navmesh: the creature
        // walks to where it saw him on the floor instead of dithering anew.
        [UnityTest]
        public IEnumerator InsideCreature_DoesNotDither_WhenThePlayerLeavesTheFloor()
        {
            var player = new Victim();
            var heart = new Victim();
            yield return TwoWaysInside(8f, 8f, player, heart, 1.5f);
            Assert.Greater(player.fromInside, 0, "creature did not reach the player");
            Assert.AreEqual(0, heart.fromInside);
        }

        // Straight-line the player is closer, but the walk to him is twice as long: target is the heart.
        [UnityTest]
        public IEnumerator InsideCreature_TakesTheShorterWalk_NotTheShorterLine()
        {
            var player = new Victim();
            var heart = new Victim();
            yield return TwoWaysInside(14f, 5f, player, heart);
            Assert.Greater(heart.fromInside, 0, "creature did not go for the heart though the walk is shorter");
            Assert.AreEqual(0, player.fromInside);
        }

        // Swing test: the door is both barrier and target, a player behind a wall is not a target.
        [UnityTest]
        public IEnumerator Swing_SeesTheDoor_ButNotThePlayerBehindTheWall()
        {
            var door = Door(Origin + new Vector3(8.5f, 0f, 0f), out _, out _);
            door.gameObject.AddComponent<HitZones>();
            var zone = new GameObject("zone");
            zone.transform.SetParent(door.transform, false);
            var box = zone.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(0.3f, 3f, 2f);
            var fort = FortressAt(Origin, 8.85f, door);

            var body = Make("creature", Origin + new Vector3(10f, 0f, 0f));
            body.AddComponent<HealthBehaviour>();
            var animator = body.AddComponent<CreatureAnimator>();
            var scan = typeof(CreatureAnimator).GetMethod("ScanTargets",
                BindingFlags.NonPublic | BindingFlags.Instance);
            yield return null;
            Physics.SyncTransforms();

            Assert.IsTrue((bool)scan.Invoke(animator, null), "at the closed door the creature does not swing");

            // door broken and no longer a target; player inside, creature outside
            door.Health.Damage(100000f);
            var player = Make("player", Origin + new Vector3(8.2f, 0f, 0f));
            player.AddComponent<HealthBehaviour>();
            yield return null;
            Assert.IsTrue(fort.Passable);
            Assert.IsFalse((bool)scan.Invoke(animator, null), "swing at the player through the wall");
        }
        // Heart right at the wall: no hitting from outside, even point blank. The
        // strip is impassable for navmesh (but not physically), the passage beyond z = 3.
        [UnityTest]
        public IEnumerator HeartByTheWall_IsHitOnlyFromInside()
        {
            var floor = new NavMeshBuildSource
            {
                shape = NavMeshBuildSourceShape.Box,
                size = new Vector3(20f, 0.1f, 20f),
                transform = Matrix4x4.TRS(Origin + Vector3.down * 0.05f, Quaternion.identity, Vector3.one)
            };
            var strip = new NavMeshBuildSource
            {
                shape = NavMeshBuildSourceShape.ModifierBox,
                size = new Vector3(0.3f, 4f, 13f),
                transform = Matrix4x4.TRS(Origin + new Vector3(3.85f, 2f, -3.5f), Quaternion.identity, Vector3.one),
                area = 1 // impassable
            };
            var data = NavMeshBuilder.BuildNavMeshData(NavMesh.GetSettingsByID(0),
                new List<NavMeshBuildSource> { floor, strip },
                new Bounds(Origin, new Vector3(30f, 10f, 30f)), Vector3.zero, Quaternion.identity);
            _navmesh = NavMesh.AddNavMeshData(data);

            var fort = FortressAt(Origin, 3.85f, null); // no door — passage open
            var core = Make("heart", Origin + new Vector3(3.4f, 0f, 0f));
            core.AddComponent<HitZones>();
            var zone = new GameObject("zone");
            zone.transform.SetParent(core.transform, false);
            var box = zone.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(0.6f, 3f, 2f);
            box.center = new Vector3(0f, 1.5f, 0f);
            Set(fort, "heart", core.transform);
            Set(fort, "heartApproach", Make("approach", Origin + new Vector3(2.2f, 0f, 0f)).transform);

            var body = Make("creature", Origin + new Vector3(4.5f, 0f, 0f));
            var agent = body.AddComponent<NavMeshAgent>();
            agent.speed = 10f;
            agent.acceleration = 60f;
            agent.angularSpeed = 720f;
            body.AddComponent<HealthBehaviour>();
            var creature = body.AddComponent<Creature>();
            var victim = new Victim { AttackerOutside = () => !fort.IsInside(body.transform.position) };
            Physics.SyncTransforms();
            yield return null;
            creature.Init(new WaveDirector(new WaveEntry[0], 999f), fort.transform,
                null, victim, null, CreatureRole.Heart);

            float until = Time.time + 10f;
            while (Time.time < until && victim.fromInside == 0) yield return null;

            Assert.AreEqual(0, victim.fromOutside, "creature hit the heart from outside, through the wall");
            Assert.Greater(victim.fromInside, 0, "creature did not enter and hit the heart");
        }
    }
}
