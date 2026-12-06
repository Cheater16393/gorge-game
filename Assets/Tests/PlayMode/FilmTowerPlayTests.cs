using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Gorge.Combat;
using Gorge.Core;
using Gorge.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif

namespace Gorge.Tests
{
    // The fortress tower in the real scene: walkable, bulletproof,
    // the door answers E. Coordinates are local to the post axis, +z toward the cliff.
    public class FilmTowerPlayTests
    {
        const string ScenePath = "Assets/Scenes/Slice.unity";
        const float Floor = 18.2f;
        static readonly Vector3 StairAxis = new Vector3(0f, 0f, -1.1f);

        // A running game is cleaned up after itself: a leftover scene reaches the
        // end of the run, time freezes, and later tests wait for it forever.
        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Cursor.lockState = CursorLockMode.None;
            var nm = Unity.Netcode.NetworkManager.Singleton;
            if (nm != null)
            {
                nm.Shutdown();
                Object.Destroy(nm.gameObject);
            }
            var slice = SceneManager.GetSceneByName("Slice");
            if (slice.isLoaded)
            {
                SceneManager.SetActiveScene(SceneManager.CreateScene("after-tower-test " + Time.frameCount));
                yield return SceneManager.UnloadSceneAsync(slice);
            }
            Time.timeScale = 1f;
        }

        static IEnumerator Load()
        {
#if UNITY_EDITOR
            EditorSceneManager.LoadSceneInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#else
            SceneManager.LoadScene(ScenePath);
#endif
            yield return null;
            yield return null;
            var runner = Object.FindAnyObjectByType<GameLoopRunner>();
            runner.GetComponent("NetworkBootstrap").SendMessage("Solo");
            float deadline = Time.realtimeSinceStartup + 10f;
            while (Object.FindAnyObjectByType<FirstPersonController>() == null)
            {
                Assert.Less(Time.realtimeSinceStartup, deadline, "player did not appear");
                yield return null;
            }
            // the player himself does not take part in these checks and must not interfere
            foreach (var player in Object.FindObjectsByType<FirstPersonController>(FindObjectsSortMode.None))
            {
                player.enabled = false; // otherwise he moves the disabled controller and spam errors
                player.GetComponent<CharacterController>().enabled = false;
            }
            Physics.SyncTransforms();
        }

        static Transform Find(string name) =>
            Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .First(t => t.name == name && !(t is RectTransform));

        static Transform Post(string side) => Find(side == "A" ? "Post" : "PostB");

        static Fortress Fort(string side) => Post(side).GetComponent<Fortress>();

        static IEnumerable<Vector3> Spawns(string side) => Enumerable.Range(0, 4)
            .Select(i => Find((side == "A" ? "Spawn" : "CreatureSpawnB") + i).position);

        static Vector3 OnMesh(Vector3 point, float reach = 1f)
        {
            Assert.IsTrue(NavMesh.SamplePosition(point, out var hit, reach, NavMesh.AllAreas),
                $"no navmesh at {point}");
            return hit.position;
        }

        static NavMeshPathStatus Status(Vector3 from, Vector3 to)
        {
            var path = new NavMeshPath();
            NavMesh.CalculatePath(from, to, NavMesh.AllAreas, path);
            return path.status;
        }

        static IEnumerator OpenDoor(string side)
        {
            Fort(side).Door.Health.Damage(100000f);
            yield return new WaitForSeconds(0.6f); // the navmesh rebuilds the carve
        }

        // ---------- passage ----------

        [UnityTest]
        public IEnumerator Creature_CanWalkFromSpawnsToTheGalleryAndTheHeart([Values("A", "B")] string side)
        {
            yield return Load();
            yield return OpenDoor(side);
            var post = Post(side);
            var gallery = OnMesh(post.TransformPoint(0f, Floor, 7.4f));
            var cabin = OnMesh(post.TransformPoint(0f, Floor, 3.5f));
            var heart = OnMesh(Fort(side).HeartApproach.position);
            Assert.Greater(gallery.y, Floor - 0.3f, "navmesh not on the gallery");

            foreach (var spawn in Spawns(side))
            {
                var from = OnMesh(spawn, 2f);
                Assert.AreEqual(NavMeshPathStatus.PathComplete, Status(from, gallery), $"{spawn}: no path to the gallery");
                Assert.AreEqual(NavMeshPathStatus.PathComplete, Status(from, cabin), $"{spawn}: no path to the cabin");
                Assert.AreEqual(NavMeshPathStatus.PathComplete, Status(from, heart), $"{spawn}: no path to the heart");
            }
        }

        [UnityTest]
        public IEnumerator ClosedDoor_KeepsCreaturesOut([Values("A", "B")] string side)
        {
            yield return Load();
            yield return new WaitForSeconds(0.6f);
            var heart = OnMesh(Fort(side).HeartApproach.position);
            foreach (var spawn in Spawns(side))
                Assert.AreNotEqual(NavMeshPathStatus.PathComplete, Status(OnMesh(spawn, 2f), heart),
                    $"{spawn}: creature walks past the closed door");
        }

        static CharacterController Walker(Vector3 at)
        {
            var go = new GameObject("walker");
            go.transform.position = at;
            var cc = go.AddComponent<CharacterController>(); // PlayerRig dimensions
            cc.radius = 0.35f;
            cc.height = 1.8f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.stepOffset = 0.3f;
            cc.slopeLimit = 45f;
            Physics.SyncTransforms();
            return cc;
        }

        static bool WalkTo(CharacterController cc, Vector3 target)
        {
            for (var i = 0; i < 600; i++)
            {
                var d = target - cc.transform.position;
                d.y = 0f;
                if (d.magnitude < 0.2f) return true;
                cc.Move(d.normalized * Mathf.Min(0.08f, d.magnitude) + Vector3.down * 0.15f);
            }
            return false;
        }

        [UnityTest]
        public IEnumerator Player_CanClimbFromSpawnToTheGallery()
        {
            yield return Load();
            var post = Post("A");
            var spawn = Find("PlayerSpawnA").position;
            var goal = OnMesh(post.TransformPoint(0f, Floor, 7.4f));
            var path = new NavMeshPath();
            NavMesh.CalculatePath(OnMesh(spawn), goal, NavMesh.AllAreas, path);
            Assert.AreEqual(NavMeshPathStatus.PathComplete, path.status, "no path from spawn to the gallery");

            var cc = Walker(spawn);
            foreach (var corner in path.corners)
                Assert.IsTrue(WalkTo(cc, corner),
                    $"player stuck at {post.InverseTransformPoint(cc.transform.position)} on the way to {post.InverseTransformPoint(corner)}");
            Assert.Greater(cc.transform.position.y, Floor - 0.3f, "player did not climb");

            // and back down the same way
            foreach (var corner in path.corners.Reverse())
                Assert.IsTrue(WalkTo(cc, corner),
                    $"on the descent the player stuck at {post.InverseTransformPoint(cc.transform.position)}");
            Assert.Less(cc.transform.position.y, 0.5f, "player did not descend");
            Object.Destroy(cc.gameObject);
        }

        [UnityTest]
        public IEnumerator Door_LetsThePlayerThroughOnlyWhenOpen([Values("A", "B")] string side)
        {
            yield return Load();
            var door = Fort(side).Door;
            var t = door.transform;
            var outside = t.TransformPoint(0f, 0.1f, -2.5f);
            var inside = t.TransformPoint(0f, 0.1f, 1.6f); // already in the room, still before the stairs

            Assert.IsTrue(Solid(outside + Vector3.up * 1.4f, inside + Vector3.up * 1.4f, out var shot), "shot passes through the closed door");
            Assert.AreSame(door, shot.collider.GetComponentInParent<FortDoor>());
            var cc = Walker(outside);
            Assert.IsFalse(WalkTo(cc, inside), "player walked through the closed door");
            Object.DestroyImmediate(cc.gameObject);

            door.Interact();
            Physics.SyncTransforms();
            Assert.IsTrue(door.IsOpen, "door did not open");
            cc = Walker(outside);
            Assert.IsTrue(WalkTo(cc, inside), $"cannot pass through the open door: stuck at {t.InverseTransformPoint(cc.transform.position)}");
            Assert.IsTrue(WalkTo(cc, outside), "cannot leave the tower");
            Object.Destroy(cc.gameObject);
        }

        [UnityTest]
        public IEnumerator Rails_KeepThePlayerIn()
        {
            yield return Load();
            var post = Post("A");

            // gallery edge: push outward on all sides
            for (var deg = 0; deg < 360; deg += 30)
            {
                var dir = Quaternion.Euler(0f, deg, 0f) * Vector3.forward;
                var cc = Walker(post.TransformPoint(dir * 7.4f + Vector3.up * (Floor + 0.05f)));
                WalkTo(cc, post.TransformPoint(dir * 11f));
                var at = post.InverseTransformPoint(cc.transform.position);
                Assert.Greater(at.y, Floor - 0.4f, $"{deg} deg: player fell off the gallery");
                Assert.Less(new Vector2(at.x, at.z).magnitude, 8.75f, $"{deg} deg: player passed through the rails");
                Object.Destroy(cc.gameObject);
            }

            // stairs: at various heights push outward from its axis
            foreach (var height in new[] { 1.5f, 4f, 7f, 10f, 13f, 16f })
            {
                var theta = 240f + (17.80f - height) * 360f / 4.6f; // the same spiral as the model
                var dir = Quaternion.Euler(0f, theta, 0f) * Vector3.forward;
                var cc = Walker(post.TransformPoint(StairAxis + dir * 0.9f + Vector3.up * (height + 0.15f)));
                for (var i = 0; i < 5; i++) cc.Move(Vector3.down * 0.1f);
                var before = post.InverseTransformPoint(cc.transform.position).y;
                WalkTo(cc, post.TransformPoint(StairAxis + dir * 3f));
                var at = post.InverseTransformPoint(cc.transform.position);
                Assert.Greater(at.y, before - 0.5f, $"height {height}: player fell off the stairs");
                Object.Destroy(cc.gameObject);
            }
        }

        // ---------- sightlines and barriers ----------

        [UnityTest]
        public IEnumerator Gallery_SeesEveryCreatureSpawn([Values("A", "B")] string side)
        {
            yield return Load();
            var post = Post(side);
            foreach (var spawn in Spawns(side))
            {
                var seen = false;
                for (var deg = -90; deg <= 90 && !seen; deg += 5)
                {
                    var eye = post.TransformPoint(Quaternion.Euler(0f, deg, 0f) * Vector3.forward * 8.2f
                        + Vector3.up * (Floor + 1.6f));
                    seen = !Physics.Linecast(eye, spawn + Vector3.up, Physics.AllLayers, QueryTriggerInteraction.Ignore);
                }
                Assert.IsTrue(seen, $"creature spawn {spawn} not visible from the gallery");
            }
        }

        [UnityTest]
        public IEnumerator Inside_IsTheTower_NotTheYard()
        {
            yield return Load();
            var post = Post("A");
            var fort = Fort("A");
            foreach (var p in new[] { new Vector3(0, 0.1f, 3f), new Vector3(0, 0.1f, -3.5f), new Vector3(0, 10f, -0.1f),
                         new Vector3(0, Floor, 3f), new Vector3(0, Floor, 7.5f), new Vector3(7.5f, Floor, 0) })
                Assert.IsTrue(fort.IsInside(post.TransformPoint(p)), $"{p} must count as inside");
            foreach (var p in new[] { new Vector3(0, 0.1f, 6.4f), new Vector3(0, 0.1f, -6.3f), new Vector3(6.4f, 0.1f, 0),
                         new Vector3(4.6f, 0.1f, 4.6f), new Vector3(0, 0.1f, 12f) })
                Assert.IsFalse(fort.IsInside(post.TransformPoint(p)), $"{p} must count as outside");
        }

        static bool Solid(Vector3 from, Vector3 to, out RaycastHit hit) =>
            Physics.Linecast(from, to, out hit, Physics.AllLayers, QueryTriggerInteraction.Ignore);

        [UnityTest]
        public IEnumerator Walls_And_Floors_StopRaysFromBothSides()
        {
            yield return Load();
            var post = Post("A");
            Vector3 W(Vector3 local) => post.TransformPoint(local);
            float Radius(Vector3 world)
            {
                var l = post.InverseTransformPoint(world);
                return new Vector2(l.x, l.z).magnitude;
            }

            for (var deg = 0; deg < 360; deg += 36)
            {
                if (deg == 180) continue; // the door
                var dir = Quaternion.Euler(0f, deg, 0f) * Vector3.forward;
                var up = Vector3.up * 1.4f;
                Assert.IsTrue(Solid(W(dir * 9f + up), W(up), out var outer), $"{deg} deg: no wall from outside");
                Assert.Greater(Radius(outer.point), 4.2f, $"{deg} deg: outside shot passes through the wall");
                Assert.IsTrue(Solid(W(dir * 3.4f + up), W(dir * 9f + up), out var inner), $"{deg} deg: no wall from inside");
                Assert.Less(Radius(inner.point), 5.8f, $"{deg} deg: inside shot passes through the wall");
            }

            // cabin floor
            Assert.IsTrue(Solid(W(new Vector3(3f, 17f, 3f)), W(new Vector3(3f, 19f, 3f)), out _), "from below through the floor");
            Assert.IsTrue(Solid(W(new Vector3(3f, 19f, 3f)), W(new Vector3(3f, 17f, 3f)), out _), "from above through the floor");

            // stairs
            var theta = 240f + (17.80f - 8f) * 360f / 4.6f;
            var step = StairAxis + Quaternion.Euler(0f, theta, 0f) * Vector3.forward * 0.9f + Vector3.up * 8f;
            Assert.IsTrue(Solid(W(step + Vector3.down), W(step + Vector3.up * 0.5f), out _), "from below through the stairs");
            Assert.IsTrue(Solid(W(step + Vector3.up * 0.5f), W(step + Vector3.down), out _), "from above through the stairs");
        }

        // ---------- door ----------

        // The same ray as the E key: hit-zone triggers count too.
        [UnityTest]
        public IEnumerator Door_AnswersTheUseRay_FromOutsideAndInside([Values("A", "B")] string side)
        {
            yield return Load();
            var door = Fort(side).Door;
            var t = door.transform;
            foreach (var z in new[] { -1.8f, 1.8f })
                foreach (var x in new[] { -0.4f, 0f, 0.4f })
                {
                    var eye = t.TransformPoint(x, 1.6f, z);
                    var aim = t.TransformPoint(x, 1.1f, 0f);
                    Assert.IsTrue(Physics.Raycast(eye, (aim - eye).normalized, out var hit, 3f),
                        $"x={x} z={z}: ray hit nothing");
                    Assert.AreSame(door, hit.collider.GetComponentInParent<FortDoor>(),
                        $"x={x} z={z}: E hits {hit.collider.name}, not the door");
                }
        }

        // Around the closed entrance door the street must not be visible. Only what
        // is drawn counts as a barrier: meshes, front faces.
        [UnityTest]
        public IEnumerator Entrance_HasNoSeeThroughGaps([Values("A", "B")] string side)
        {
            yield return Load();
            const int Visible = 31; // a spare layer used only for this check
            var post = Post(side);
            var tower = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)
                .Where(t => t.name == "FilmTower")
                .OrderBy(t => Vector3.Distance(t.position, post.position))
                .First();
            foreach (var mesh in tower.GetComponentsInChildren<MeshFilter>()
                         .Concat(Fort(side).Door.GetComponentsInChildren<MeshFilter>()))
            {
                var copy = new GameObject("seen") { layer = Visible };
                copy.transform.SetParent(mesh.transform, false);
                copy.AddComponent<MeshCollider>().sharedMesh = mesh.sharedMesh;
            }
            Physics.SyncTransforms();

            var backfaces = Physics.queriesHitBackfaces;
            Physics.queriesHitBackfaces = false;
            var leaks = new List<string>();
            foreach (var eye in new[] { new Vector3(0f, 1.6f, -2.9f), new Vector3(-1.6f, 1.6f, -3.3f), new Vector3(1.6f, 1.6f, -3.3f) })
                for (var x = -1.3f; x <= 1.31f; x += 0.05f)
                    for (var y = 0.3f; y <= 2.91f; y += 0.1f)
                    {
                        var dir = (new Vector3(x, y, -4.3f) - eye).normalized;
                        var far = (-6f - eye.z) / dir.z; // to a point beyond the outer wall
                        if (eye.y + dir.y * far < 0.05f) continue; // the ray dives into the ground
                        if (!Physics.Raycast(post.TransformPoint(eye), post.TransformDirection(dir), far, 1 << Visible))
                            leaks.Add($"({x:0.00};{y:0.0})");
                    }
            Physics.queriesHitBackfaces = backfaces;
            Assert.IsEmpty(leaks, $"street visible through the wall by the door, {leaks.Count} rays: {string.Join(" ", leaks.Take(12))}");
        }

        // Wherever the player can stand at the top of the stairs, the floor must be
        // visible there: otherwise he stands over a void.
        [UnityTest]
        public IEnumerator StairTop_PlayerStandsOnSomethingVisible()
        {
            yield return Load();
            const int Visible = 31;
            var post = Post("A");
            var tower = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)
                .Where(t => t.name == "FilmTower")
                .OrderBy(t => Vector3.Distance(t.position, post.position)).First();
            foreach (var mesh in tower.GetComponentsInChildren<MeshFilter>())
            {
                var copy = new GameObject("seen") { layer = Visible };
                copy.transform.SetParent(mesh.transform, false);
                copy.AddComponent<MeshCollider>().sharedMesh = mesh.sharedMesh;
            }
            Physics.SyncTransforms();

            var floating = new List<string>();
            var standing = 0;
            var backfaces = Physics.queriesHitBackfaces;
            Physics.queriesHitBackfaces = false;
            for (var x = -1.4f; x <= 0.45f; x += 0.1f)
                for (var z = -1.2f; z >= -2.85f; z -= 0.1f)
                {
                    var from = post.TransformPoint(x, 18.5f, z);
                    if (!Physics.Raycast(from, Vector3.down, out var support, 1f, ~((1 << Visible) | (1 << 2)),
                            QueryTriggerInteraction.Ignore)) continue; // no support: cannot stand here
                    // at the very outer edge of the slope the support protrudes past the steps by a couple of centimetres
                    var onAxis = post.InverseTransformPoint(support.point);
                    if (support.collider.name == "StairRamp" && new Vector2(onAxis.x, onAxis.z + 1.1f).magnitude > 1.55f) continue;
                    standing++;
                    var seen = Physics.Raycast(from, Vector3.down, out var surface, 2f, 1 << Visible);
                    if (!seen || support.point.y - surface.point.y > 0.3f)
                        floating.Add($"({x:0.0};{z:0.0})");
                }
            Physics.queriesHitBackfaces = backfaces;
            Assert.Greater(standing, 40, "almost nowhere to stand at the top of the stairs");
            Assert.IsEmpty(floating, $"player stands over emptiness, {floating.Count} of {standing} spots: {string.Join(" ", floating.Take(10))}");
        }

        // ---------- nowhere to hide ----------

        [UnityTest]
        public IEnumerator EveryStandableSpot_IsWithinCreatureReach()
        {
            yield return Load();
            yield return OpenDoor("A");
            var post = Post("A");
            var start = OnMesh(Fort("A").HeartApproach.position);
            var checkedSpots = 0;
            var lost = new List<string>();

            foreach (var (height, rMin, rMax) in new[] { (0.05f, 0f, 4.2f), (Floor, 0f, 5.85f), (Floor, 6.2f, 8.6f) })
                for (var x = -9f; x <= 9f; x += 0.5f)
                    for (var z = -9f; z <= 9f; z += 0.5f)
                    {
                        var r = new Vector2(x, z).magnitude;
                        if (r < rMin || r > rMax) continue;
                        var feet = post.TransformPoint(x, height, z);
                        if (!Physics.Raycast(feet + Vector3.up * 0.3f, Vector3.down, out var ground, 0.5f,
                                Physics.AllLayers, QueryTriggerInteraction.Ignore)) continue;
                        feet.y = ground.point.y;
                        if (Physics.CheckCapsule(feet + Vector3.up * 0.4f, feet + Vector3.up * 1.45f, 0.34f,
                                Physics.AllLayers, QueryTriggerInteraction.Ignore)) continue;
                        checkedSpots++;

                        // a creature hits from 2 m: standing within 1.6 m horizontally is enough for it
                        var near = NavMesh.SamplePosition(feet, out var hit, 1.6f, NavMesh.AllAreas)
                                   && Mathf.Abs(hit.position.y - feet.y) < 0.7f
                                   && Status(start, hit.position) == NavMeshPathStatus.PathComplete;
                        if (!near) lost.Add($"({x:0.0};{height:0.0};{z:0.0})");
                    }

            Assert.Greater(checkedSpots, 300, "almost nothing to check: no floor");
            Assert.IsEmpty(lost, $"creature cannot reach ({lost.Count} of {checkedSpots}): {string.Join(" ", lost.Take(25))}");
        }
    }
}
