# "Fortress", stage 1: implementation plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.
>
> Implementers in this project: tasks **1-3 — Devin** (code and tests), tasks
> **4-5 — Claude** (scene and verification). Communication through the journal.

**Goal:** the round tower in the centre of the plateau becomes the post: creatures hit
its walls from any side, both sides rebuilt around it.

**Architecture:** the `Post` object remains the carrier of integrity and networking, while
the fortress outline is defined by trigger "hit zones" on its child objects. All
distances "to the post" are computed by one function `HitZones.DistanceTo`; without
zones it behaves as before, so the code merges before the scene changes.

**Tech Stack:** Unity 6000.3.10f1, URP, C#, AI Navigation
(`NavMeshSurface`), Netcode for GameObjects, Unity Test Framework.

**Spec:** `docs/superpowers/specs/2026-11-28-fortress-design.md`

## Global Constraints

- Unity **6000.3.10f1**, version unchanged.
- Fortress integrity = post integrity, **300**. The rule "death of player
  or post = end of run" is unchanged.
- Mine no closer than **2 m from the wall**.
- HUD: **`Fortress N/300`**.
- Objects `Post` and `PostB` not recreated and not moved: they carry the
  scene network object (`NetworkObject`).
- Hit zones: triggers, layer **`Ignore Raycast`** (2), on **child**
  objects of the post without their own `HealthBehaviour`.
- **Shared working folder.** It holds uncommitted scene,
  prefab, material and navmesh changes (Claude). Devin adds only
  his own files to commits by name: no `git add -A`, `git stash`, `git checkout`
  or `git reset`.
- Claude commits and pushes only at the user's request.

## Review Focus

1. Creature approaches from behind, at the entrance protrusion and the wall
   in front of the steps: attack expected, not standing at the wall. Check: task 4, step 9.
2. Creature hits the fortress standing **inside** the zone, player shoots it: the shot
   hits the creature, the zone does not stop it. Task 4, step 10.
3. A post without zones (old scene): behaviour unchanged. Task 1, two tests.
4. Player stands at the wall slightly farther from the creature than the wall itself: the creature hits
   what is closer, not choosing by the tower centre. Task 1, last test.
5. Co-op: on the client the swing animation is computed by the same zones, while the mine
   is checked by the host. Only a live two-player check, task 5.

## Files

| File | What it does | Who |
|---|---|---|
| `Assets/Scripts/Combat/HitZones.cs` (new) | distance and hit point by zones | Devin |
| `Assets/Tests/EditMode/HitZonesTests.cs` (new) | calculation tests | Devin |
| `Assets/Scripts/Creatures/Creature.cs`, `CreatureAnimator.cs` | target and swing by zones | Devin |
| `Assets/Scripts/Player/PlayerInteractor.cs`, `Assets/Scripts/UI/HudBinder.cs` | mine from wall, label | Devin |
| `Slice.unity`, `Env/EnvSide.prefab`, `PlayerRig.prefab`, two `NavMesh-*.asset` | plateau rebuild | Claude |

---

### Task 1 [Devin]: hit zones

**Files:** Create `Assets/Scripts/Combat/HitZones.cs`,
`Assets/Tests/EditMode/HitZonesTests.cs`

**Interfaces — Produces:** in assembly `Gorge.Combat`:

```csharp
public sealed class HitZones : MonoBehaviour
{
    public static float DistanceTo(Transform target, Vector3 from, out Vector3 aimPoint);
}
```

- Zones are enabled **trigger** colliders on child objects (Box,
  Sphere, Capsule, convex Mesh). Colliders on the `target` itself and solid
  children do not count as zones. Collected lazily at first call
  (`Awake` is not called in EditMode).
- If `target` has `HitZones` and at least one zone: for each take
  `ClosestPoint` from `(from.x, zone.bounds.center.y, from.z)`; the result is
  the smallest **horizontal** distance; `aimPoint` — that point with
  `y = from.y`.
- Otherwise: `aimPoint = target.position`,
  result `Vector3.Distance(from, target.position)`.

- [ ] **Step 1: tests**

```csharp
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
        public void WallCloserThanPlayer_FortressIsChosen()
        {
            Fortress();
            var wall = Distance(new Vector3(0, 0, 12), out _); // 2.4 m to the wall, 12 m to the axis
            Assert.That(Targeting.Nearest(wall, 4f), Is.EqualTo(CreatureTarget.Post));
        }
    }
}
```

- [ ] **Step 2:** run EditMode — the new tests do not compile
  (`HitZones` does not exist).
- [ ] **Step 3:** implement per Interfaces.
- [ ] **Step 4:** EditMode — **38/38**.
- [ ] **Step 5:** commit only these two files with their `.meta`.

### Task 2 [Devin]: creature attacks the fortress

**Files:** Modify `Assets/Scripts/Creatures/Creature.cs` (method `Update`),
`CreatureAnimator.cs` (method `ScanTargets`)

**Interfaces — Consumes:** `HitZones.DistanceTo` from task 1.

- [ ] **Step 1:** in `Creature.Update` take the distance to the post (`dp`) from
  `HitZones.DistanceTo(_postT, transform.position, out var postAim)`; it
  also feeds `Targeting.Nearest` and the `attackRange` check (2 m).
- [ ] **Step 2:** when the target is the post, `SetDestination(postAim)`, not
  `_postT.position`: the fortress centre lies in a navmesh hole. Player unchanged.
- [ ] **Step 3:** in `ScanTargets` replace `Vector3.Distance(...)` with
  `HitZones.DistanceTo(h.transform, transform.position, out _)`; the
  `attackRange + 0.5f` threshold unchanged.
- [ ] **Step 4:** EditMode 38/38, PlayMode **3/3** on the current scene
  (no zones on the post yet, behaviour unchanged).
- [ ] **Step 5:** commit these two files.

### Task 3 [Devin]: mines and the HUD label

**Files:** Modify `Assets/Scripts/Player/PlayerInteractor.cs`
(`TryPlaceAt`), `Assets/Scripts/UI/HudBinder.cs` (the `postHpText` line)

**Interfaces — Consumes:** `HitZones.DistanceTo`.

- [ ] **Step 1:** `distToPost = HitZones.DistanceTo(post, point, out _)`.
  Set `minPostDist` in code to 2; Claude changes it in `PlayerRig.prefab`
  in task 4 (currently 5 in the prefab).
- [ ] **Step 2:** HUD text:
  `$"Fortress {postHealth.Current:0}/{postHealth.Max:0}"`.
- [ ] **Step 3:** EditMode 38/38, PlayMode 3/3.
- [ ] **Step 4:** commit these two files. Write in the journal
  that tasks 1-3 are ready.

### Task 4 [Claude]: rebuild the plateau

**Files:** Modify `Assets/Scenes/Slice.unity`,
`Assets/Prefabs/Env/EnvSide.prefab`, `Assets/Prefabs/PlayerRig.prefab`,
`Assets/Scenes/Slice/NavMesh-Slice.asset`, `NavMesh-SliceB.asset`

**Interfaces — Consumes:** the `HitZones` component from task 1.

Before starting: tasks 1-3 in the repo, tests green. The current
uncommitted work (spruces, corner tower) must be committed as a
rollback point — that needs the user's request.

- [ ] **Step 1:** re-baking without changes yields the previous map (currently 243
  triangles, 1994 m2 per side). Otherwise stop and investigate.
- [ ] **Step 2:** `StoneTower` under `Level` and `LevelB`: local (0, 0, -5),
  yaw -90 (as now).
- [ ] **Step 3:** delete `Level/Watchtower` and `LevelB/Watchtower`.
- [ ] **Step 4:** markers, world coordinates:

| Marker | Side A | Side B |
|---|---|---|
| player spawn | (0, 0.1, 7), yaw 0 | (0, 0.1, 83), yaw 180 |
| crate 0 | (13, 0, -3) | (-13, 0, 93) |
| crate 1 | (-13, 0, -3) | (13, 0, 93) |
| crate 5 | (0, 0, -21.5) | (0, 0, 111.5) |

- [ ] **Step 5:** on `Post` and `PostB`: remove their `CapsuleCollider`,
  disable `Generator`, `Mast`, `Beacon`; move `DamageFlash` locally
  to (0, 3.5, 10.5) so the damage flash is visible in front of the wall.
- [ ] **Step 6:** on `Post` and `PostB` add `HitZones` and two child
  triggers on layer 2, locally: `HitZoneBase` — Capsule, radius 9.6,
  height 30, center (0, 1, 0); `HitZoneEntrance` — Box, center
  (0, 1, -11.15), size (8, 6, 4.3). Verify the posts' `GlobalObjectIdHash`
  in the scene diff has not changed.
- [ ] **Step 7:** move `PostLight` (exists only on side A) to the door
  at (0, 3.3, -14.8); remove the lantern at (-2.4, 0, -3.6) from
  `EnvSide`. `minPostDist` in `PlayerRig.prefab`: 5 -> 2. `PostHpText`:
  "Fortress 300/300" fits and does not overlap neighbouring labels.
- [ ] **Step 8:** re-bake both navmeshes into the same assets.
- [ ] **Step 9:** on both sides paths from all 4 spawns to points
  in front, at the sides, behind and at the entrance are complete. In Play
  move creatures into each of these points: fortress integrity decreases
  from each. At zero integrity "Game over" appears.
- [ ] **Step 10:** in Play the camera ray into the wall does not change
  integrity; the ray into a creature at the wall hits the creature. A mine
  at 1.5 m from the wall does not place, at 3 m it does.
- [ ] **Step 11:** the player capsule circles the fortress fully; spawn not
  inside a collider; all 6 crate points reachable.
- [ ] **Step 12:** EditMode 38/38, PlayMode 3/3, no console errors,
  `Time.timeScale` = 1. Outcome into the journal.

### Task 5 [Claude and user]: first night difficulty

- [ ] **Step 1:** measure for each spawn the time from creature appearance to
  the first hit on the fortress. Before the rearrangement it was calculated at 6-8 s.
- [ ] **Step 2:** the user plays the first night solo and says whether it is hard.
- [ ] **Step 3:** if hard, change one thing at a time and play again:
  creature speed (`Creature.prefab`, currently 3), wave (currently 5 creatures,
  6 s interval), fortress integrity (currently 300). Numbers chosen
  by the user by feel.
- [ ] **Step 4:** live two-player check: creature swings at the client, mines,
  fortress damage on both sides. Until done, write as much in the journal.
