# "Fortress", stage 3: the West tower (draft). Implementation plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.
>
> Implementers: tasks **1-2 — code** (Devin by default; Claude if the user
> assigns), tasks **3-6 — Claude** (scene), **7-8 — user and Claude**.
> Communication through the journal.

**Goal:** the round draft tower is replaced by the square West one: straight
flights, one hall, balcony, and the shooter has time to shoot.

**Architecture:** `Fortress` moves from a circle to two rectangles (lower and
upper). The scene is built as the new `FortWest` prefab; posts shift 7 m away
from the cliff together with their child objects. Creature roles and the door
are unchanged.

**Tech Stack:** Unity 6000.3.10f1, URP, C#, AI Navigation, Netcode for
GameObjects, Unity Test Framework.

**Spec:** `docs/superpowers/specs/2026-11-29-west-tower-design.md`

## Global Constraints

- Unity **6000.3.10f1**, version unchanged.
- **All coordinates** local to the tower axis, +z toward the cliff. "Left" is -x,
  "right" is +x (as seen by one who entered the door).
- Fortress **300**, door **200**, heart hit **x2**. The wave unchanged.
- No damage through wall, floor and closed door.
- `Post` and `PostB` not recreated; their `GlobalObjectIdHash` unchanged.
  They may be moved: axis A z = **-12**, B z = **102**.
- No new `NetworkObject`s. Door state decided by the host.
- Objects with `HealthBehaviour` have no collider on the object itself. Hit
  zones — triggers on layer 2.
- No more than 4 additional light sources per object.
- Commit only own files by name; no `git add -A`, `stash`,
  `checkout`, `reset`. Claude commits and pushes only at the user's
  request. `TowerReferefnc/` is not committed.
- **After task 1 and until the end of task 3** the old round tower in the scene
  computes "inside" incorrectly. This is expected; the user does not play then.

## Expansion after task 4 (user: "the whole tower")

Trunk +/-5.0, hall +/-6.0, balcony rails +/-7.75, slab +/-7.5; `groundHalf` 4.85,
`upper` Rect(-7.8, -6, 15.6, 13.8); door (1.0, 0, -4.85); shields x 4.1...4.7,
heart (4.4, 0, 0.5), `HeartApproach` (3.2, 0, 0.5); wedges x -5...-0.4 and
3.4...5.0 down to z = -8; staircase shifted to the rear-left corner (x -4.7...-1.5,
z -4.7...2.8). Below in tasks 3-6 the numbers refer to the narrow version.

## Review Focus

1. Door open, creature outside at the right wall, 0.8 m from the shields: does not hit
   through the wall nor stand under it, but walks through the door. Task 1.
2. Square corner: a player in the room corner counts as "inside", a creature past the
   corner "outside", no damage. Task 1 (tests) and task 6.
3. Creature at the staircase turn (1.6 m landing) gets stuck: it must pass.
   Task 4 and task 6.
4. Creature approaches from behind and aims at the wall behind the buttress: it must hit
   the buttress, not stand idle. Task 3.
5. Mine from the balcony (edge farther than 2 m from the wall): does not place. Task 2 and task 6.

## Files

| File | What it does | Task |
|---|---|---|
| `Scripts/Combat/Fortress.cs` | rectangles, heart approach point | 1 |
| `Scripts/Creatures/Creature.cs` | the heart is hit only from inside | 1 |
| `Scripts/Traps/TrapPlacer.cs`, `Scripts/Player/PlayerInteractor.cs` | mine ban inside | 2 |
| `Tests/EditMode/FortressTests.cs`, `TrapTests.cs`, `Tests/PlayMode/FortressPlayTests.cs` | tests | 1-2 |
| `Prefabs/Env/FortWest.prefab` (new), `Prefabs/Env/Meshes/FortWest_Meshes.asset` | the tower | 3-5 |
| `Scenes/Slice.unity`, `Scenes/Slice/NavMesh-*.asset`, `Prefabs/Env/EnvSide.prefab` | move, navmesh | 3 |

---

### Task 1 [code]: square fortress and the heart only from inside

**Files:** Modify `Combat/Fortress.cs`, `Creatures/Creature.cs`; tests
`FortressTests.cs`, `FortressPlayTests.cs`

**Interfaces — Produces** (fields `wallRadius` and `upperRadius` are removed):
- fields `Vector2 groundHalf = (3.85, 3.85)` (x, z), `float upperHeight = 3.5f`,
  `Rect upper = new Rect(-6.8f, -5f, 13.6f, 11.8f)` (x, z),
  `Transform heartApproach` (may be empty)
- `Transform HeartApproach`
- `static bool IsInsideOffset(Vector3 offset, Vector2 groundHalf, float upperHeight, Rect upper)`
  — `|x| < groundHalf.x && |z| < groundHalf.y`, or `y > upperHeight` and
  `(x, z)` inside `upper`
- `Creature`: the "heart" target takes damage only from a creature **inside** (outside —
  it keeps walking); it walks to `HeartApproach`, or if empty — to the former
  aim point at heart height

- [ ] **Step 1: EditMode tests** — replacing the current `InsideByOffset` cases:

```csharp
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
```

- [ ] **Step 2: PlayMode test** `HeartByTheWall_IsHitOnlyFromInside`.
  Navmesh: a 20 x 20 floor and an impassable strip (`NavMeshBuildSourceShape.ModifierBox`,
  `area = 1`) 0.3 thick at x = 3.85 for z from -10 to 3; passage at z > 3.
  `groundHalf` (3.85, 3.85), no door; heart at (3.4, 0, 0): `HitZones` and
  a child `BoxCollider` trigger `size` (0.6, 3, 2), `center` (0, 1.5, 0);
  `heartApproach` at (2.2, 0, 0).
  Creature of role `Heart`, no player, start (4.5, 0, 0), speed 10, wait up to
  10 s. Checks:
  `Assert.AreEqual(0, heart.fromOutside)` and
  `Assert.Greater(heart.fromInside, 0)`.
- [ ] **Step 3:** in the former PlayMode tests `FortressAt` sets `groundHalf`
  (the former radius on both axes) instead of `wallRadius`.
- [ ] **Step 4:** change only `Fortress`; the new PlayMode test fails with
  `fromOutside > 0`.
- [ ] **Step 5:** change `Creature` per Interfaces.
- [ ] **Step 6:** EditMode **69/69**, PlayMode **10/10** three times.
- [ ] **Step 7:** commit own files.

### Task 2 [code]: no mines inside the fortress

**Files:** Modify `Traps/TrapPlacer.cs`, `Player/PlayerInteractor.cs`; test
`TrapTests.cs`

**Interfaces — Consumes:** `Fortress.IsInside(Vector3)`.
**Produces:**
`static bool TrapPlacer.TryPlace(float distToPost, bool hasGround, float minPostDist, bool insideFortress = false)`

- [ ] **Step 1: test**

```csharp
[Test]
public void InsideFortress_NoMine()
    => Assert.That(TrapPlacer.TryPlace(distToPost: 20f, hasGround: true,
        minPostDist: 2f, insideFortress: true), Is.False);
```

- [ ] **Step 2:** does not compile. Add the parameter without honouring it in the body —
  the test fails.
- [ ] **Step 3:** honour the parameter; in `PlayerInteractor.TryPlaceAt` (the host
  path, which the RPC also takes) pass `IsInside(point)` of own post's
  fortress if present.
- [ ] **Step 4:** EditMode **70/70**, PlayMode **10/10**.
- [ ] **Step 5:** commit; journal "tasks 1-2 ready" plus test outcome.

### Task 3 [Claude]: ground floor and moving the posts

**Files:** Create `FortWest.prefab`, `FortWest_Meshes.asset`; modify
`Slice.unity`, both navmeshes, `EnvSide.prefab` if needed

**Interfaces — Consumes:** tasks 1-2.

Prefab dimensions:
- trunk: square +/-4.0, wall 0.3, height 0-11.7;
- doorway in the rear wall: x 0.0...2.0, height 3.0;
- firing slits 0.8 x 0.7, bottom 1.2: initially 2 front, 2 right and one in the
  rear wall right of the door (x 2.3...3.1); no slits on the left, nor left of
  the door (the filled staircase bottom is there);
- buttress: two solid wedges behind the rear wall, x -4...-0.4 and 3.4...4.0,
  reaching z = -7 at the ground, converging to the wall by height 9;
- shields (heart): solid block x 3.1...3.7, z -0.5...1.5, height 1.8,
  `NotWalkable`.

- [ ] **Step 1:** tasks 1-2 verified by me, tests green. Write a check
  and watch it fail. It verifies: walls admit neither rays nor the player
  capsule anywhere except the doorway; from the ground around (every 0.5 m
  along the whole perimeter including the buttress) the wall zones are no
  farther than 1.5 m horizontally; a creature 0.6 m outside in front, right
  and at the door is visible from a slit; inside at the shields one can walk
  around them on three sides (passage >= 1.4 m).
- [ ] **Step 2:** the prefab; `FortWest` instances under `Level` and `LevelB`
  at local point (0, 0, -12), `FortDraft` removed from the scene, `StoneTower`
  stays disabled.
- [ ] **Step 3:** `Post` to z = -12, `PostB` to z = 102. `Door` at local
  point (1.0, 0, -3.85) with the former opening pose; `OutsidePoint` 1.5 m
  outward. `Heart` (3.4, 0, 0.5) with a box zone per the shields; `HeartApproach`
  (2.2, 0, 0.5). `Fortress` per task 1 values. Wall zones: a box for
  the trunk and a box per wedge (`HitZoneBase` becomes a box instead of a capsule).
- [ ] **Step 4:** `PlayerSpawnA` world (1.6, 0.1, -13) yaw 180, `PlayerSpawnB`
  (-1.6, 0.1, 103) yaw 0. Crate points — no closer than 2.5 m to the tower.
  Solid props closer than 1 m to the tower repositioned. Creature spawn
  points untouched.
- [ ] **Step 5:** a re-bake without changes matches the saved map;
  bake both navmeshes.
- [ ] **Step 6:** the check passes; no `GlobalObjectIdHash` in the diff; in Play
  the door opens on E (pose verified by the hinge axis), the wave arrives and
  splits by roles, nobody stands longer than 5 s, rear creatures hit the walls.

### Task 4 [Claude]: staircase, hall, balcony

**Files:** Modify `FortWest.prefab`, `FortWest_Meshes.asset`, navmeshes

- strip A: x -3.7...-2.1; strip B: x -2.1...-0.5; railing between them;
- landings across both strips: rear z -3.7...-2.1, front z 2.1...3.7;
- flights along z -2.1...2.1, 2.4 m each: 1, 3, 5 on strip A front-to-back; 2
  and 4 on strip B back-to-front; landings at 2.4, 4.8, 7.2, 9.6; arrival at
  12.0 at the back;
- under the first flight, the rear 2.4 landing and everywhere with less than
  2.4 m under the decking is filled; 1.1 railings on all open edges;
- hall floor 11.7...12.0, inside +/-4.7; opening x -3.7...-0.5, z -2.1...3.7,
  railed everywhere except the exit from flight 5;
- hall: walls +/-5.0, thickness 0.3, height 3.0; windows front and sides
  (bottom 1.0, top 2.4) without glass colliders; balcony opening in the right
  wall z 0.6...2.6, height 2.6. A left door only if a passage remains past
  the staircase opening;
- balcony: rails along x +/-6.8 and z = 6.8, back to z = -5; slab 0.3 shorter
  than the rails; rails — a thin handrail on posts; roof without collider.

- [ ] **Step 1:** spec check (decking heights, headroom >= 2.4,
  slope <= 35 deg, railings, navmesh from the bottom to hall and balcony, no
  navmesh above 2.5 m anywhere except staircase, hall and balcony; all spawn
  points visible from the balcony; standing at the rails the ground visible
  from 12 m off the axis) — watch it fail.
- [ ] **Step 2:** build; re-bake.
- [ ] **Step 3:** player capsule walks from spawn to balcony and back;
  pushes at all edges without falls; **the same run with railings
  disabled must fail**.
- [ ] **Step 4:** task 3 checks still pass.

### Task 5 [Claude]: furniture and look

**Files:** Modify `FortWest.prefab`, navmeshes

- large furniture solid: bunk bed and cabinets at the back, kitchen and table,
  weapon rack and crates on the right, post at the front windows; small
  cabinets below;
- without colliders: mesh cage, machine guns, roof, spotlights, siren,
  antenna, facade ribs, small items;
- temporary lighting.

- [ ] **Step 1:** place; re-bake.
- [ ] **Step 2:** navmesh and capsule pass from the staircase exit to the
  balcony, the windows and the bed; passages >= 1.4 m; tasks 3-4 checks pass.
- [ ] **Step 3:** in-game screenshots: entrance, staircase, hall, balcony,
  tower from outside.

### Task 6 [Claude]: in-game verification

- [ ] **Step 1:** a real wave: **time from each creature's appearance to the
  first hit on the wall** (calculation 6-8 s).
- [ ] **Step 2:** a shot from the balcony with the real button at a creature
  near a spawn point lowers its health.
- [ ] **Step 3:** creatures from different spots of the staircase, hall and
  balcony (at least 24, with the player on the balcony, in the hall, on the
  staircase, below and outside): all arrive and hit; the hunter at the door
  does not dither; the player returned and closed the door — no damage
  through it.
- [ ] **Step 4:** no damage: player in each room corner with a creature past
  the corner; through the floor; creature under the balcony.
- [ ] **Step 5:** the Q key: on the balcony a mine does not place, at the
  cliff edge it does.
- [ ] **Step 6:** a broken door is intact in the morning; at zero fortress
  "Game over"; by rays: side A spawn points visible from balcony B; measure
  the climb time (calculation 10-12 s).
- [ ] **Step 7:** EditMode 70/70, PlayMode 10/10, 0 console errors,
  `Time.timeScale` = 1; outcome into the journal.

**Outcome of tasks 5-6 (2026-11-30):** complete; the strip left of the
staircase opening closed (see spec). Time from wall-creature appearance to
hit 6.2-6.9 s, climb 19.4 s.

### Task 7 [user and Claude]: checkpoint
- [x] **Step 1:** the user plays: time to shoot, crampedness below,
  staircase, balcony, the slitless left side.
- [x] **Step 2:** fix one thing at a time and play again.

**Outcome of task 7 (2026-11-30):** the user played after the creature damage
reduction (4 per 2 s), no remarks ("all precise"). No itemized feedback.

### Task 8 [user and Claude]: two-player game
- [ ] **Step 1:** live two-player check: the door at the client, shooting the
  partner's creatures. Until done, write as much.
- [ ] **Step 2:** verified sizes recorded for the Blender model.
