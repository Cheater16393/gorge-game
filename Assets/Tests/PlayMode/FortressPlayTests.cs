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
    // Крепость в живой игре: то, что не видно тестам чистых функций.
    // Сцена не нужна: дверь, крепость и кусок навмеша создаются здесь же,
    // далеко от начала координат.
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

        // Поля двери задаются до Awake: объект включается после настройки.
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
            Set(fort, "wallRadius", wallRadius);
            Set(fort, "door", door);
            return fort;
        }

        [UnityTest]
        public IEnumerator BrokenDoor_OpensForReal_AndNewDayClosesIt()
        {
            var door = Door(Origin, out var leaf, out var obstacle);
            yield return null;
            Assert.IsTrue(leaf.activeSelf && obstacle.enabled, "целая закрытая дверь должна стоять");

            door.Health.Damage(100000f);
            yield return null;
            Assert.IsTrue(door.Passable);
            Assert.IsFalse(leaf.activeSelf, "створка выломанной двери осталась на месте");
            Assert.IsFalse(obstacle.enabled, "выломанная дверь всё ещё режет навмеш");

            door.ResetForNewDay();
            yield return null;
            Assert.IsFalse(door.Passable);
            Assert.IsTrue(leaf.activeSelf, "новый день: створка не вернулась");
            Assert.IsTrue(obstacle.enabled, "новый день: проход не перекрыт");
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

        // Проход открыт, но между тварью и игроком стена: снаружи бить нельзя,
        // тварь должна идти дальше и ударить только оказавшись внутри.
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

            var fort = FortressAt(Origin, 3f, null); // без двери проход открыт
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

            Assert.AreEqual(0, victim.fromOutside, "тварь снаружи ударила игрока сквозь стену");
            Assert.Greater(victim.fromInside, 0, "тварь не зашла внутрь и не ударила");
        }

        // Замах: дверь — сама преграда и цель, а игрок за стеной не цель.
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

            Assert.IsTrue((bool)scan.Invoke(animator, null), "у закрытой двери тварь не замахивается");

            // дверь выломана и больше не цель; игрок внутри, тварь снаружи
            door.Health.Damage(100000f);
            var player = Make("player", Origin + new Vector3(8.2f, 0f, 0f));
            player.AddComponent<HealthBehaviour>();
            yield return null;
            Assert.IsTrue(fort.Passable);
            Assert.IsFalse((bool)scan.Invoke(animator, null), "замах по игроку сквозь стену");
        }
    }
}
