# "Fortress", stage 2: the house (draft). Implementation plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.
>
> Implementers: tasks **1-5 — Devin** (code and tests), tasks **6 and 8 —
> Claude** (scene), **7 and 9 — user and Claude**. Communication through
> the journal.

**Goal:** the draft tower can be entered; part of the wave breaks the door,
smashes the fortress heart and hunts the player.

**Architecture:** the new `Fortress` (on `Post`) and `FortDoor` (a child)
define "inside / outside" and the passage. Creature target selection is the
pure function `CreatureTactics.Choose`. Without a `Fortress` component the
code behaves as now, so it merges before the scene changes. The draft tower
is a separate prefab of simple shapes.

**Tech Stack:** Unity 6000.3.10f1, URP, C#, AI Navigation (`NavMeshSurface`,
`NavMeshObstacle`), Netcode for GameObjects, Unity Test Framework.

**Spec:** `docs/superpowers/specs/2026-11-28-fortress-stage2-house-design.md`

## Global Constraints

- Unity **6000.3.10f1**, version unchanged.
- Fortress **300**, door **200**. Heart hit from inside **x2**
  (20 per second). Death of player or fortress = end of run.
- Roles in each wave five: **2nd — to the heart, 4th — hunter**,
  the rest hit walls.
- While the doorway is closed: **no damage and no pursuit through walls**.
- `Post` and `PostB` not recreated and not moved. No new `NetworkObject`s:
  the door is a child object of the post. Door state decided by the host.
- Objects with `HealthBehaviour` (post, door) **without a collider on the
  object itself**: mine and weapon look for the target on the collider's object.
- Hit zones: triggers on layer `Ignore Raycast` (2).
- Shared working folder: commit only own files by name, no
  `git add -A`, `stash`, `checkout`, `reset`. Claude commits and pushes
  only at the user's request.

## Review Focus

1. Player closes the door while a creature stands in the doorway: the door
   stays open. Task 2 (`CanToggle`) and task 6, step 6.
2. Player stands in the open doorway, creature on the threshold: the creature
   enters and hits instead of freezing. Task 6, step 6.
3. A "walls" creature at the rear side: hits from outside and does not walk
   inside along the navmesh. Task 4, step 2; task 6, step 6.
4. New day after a broken door: the door is intact, closed and blocks again.
   Task 1 (`Restore`) and task 6, step 6.
5. Co-op: the client opens the door through the host, sees the same state and
   sees no swings through the wall. Live check only, task 9.

## Files

| File | What it does | Who |
|---|---|---|
| `Scripts/Combat/HitZones.cs`, `Health.cs`, `HealthBehaviour.cs` | foreign zones not taken; restore | Devin |
| `Scripts/Combat/Fortress.cs`, `FortDoor.cs` (new) | inside/outside; door | Devin |
| `Scripts/Creatures/CreatureTactics.cs` (new) | roles and target selection | Devin |
| `Scripts/Creatures/Creature.cs`, `CreatureAnimator.cs`, `WaveRunner.cs` | behaviour | Devin |
| `Scripts/Player/PlayerInteractor.cs`, `Scripts/UI/HudBinder.cs` | E key, door label | Devin |
| `Tests/EditMode/FortressTests.cs`, `CreatureTacticsTests.cs` (new), `HitZonesTests.cs`, `CombatTests.cs` | tests | Devin |
| `Prefabs/Env/FortDraft.prefab` (new), `Slice.unity`, two `NavMesh-*.asset` | draft tower | Claude |

---

### Task 1 [Devin]: foreign zones and integrity restore

**Files:** Modify `Combat/HitZones.cs`, `Health.cs`, `HealthBehaviour.cs`;
tests `HitZonesTests.cs`, `CombatTests.cs`

**Interfaces — Produces:**
- `HitZones` takes only its own triggers: a collider whose nearest
  `HitZones` up the hierarchy is a different one does not count.
- `public void Health.Restore()` — `Current = Max`, `Dead = false`.
- `public void HealthBehaviour.Restore()` — host only; updates the
  network values too.

- [ ] **Step 1: tests**

```csharp
// HitZonesTests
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
}

// CombatTests
[Test]
public void Restore_AfterDeath_AliveFullAndCanDieAgain()
{
    var h = new Health(200); var deaths = 0; h.Died += () => deaths++;
    h.Damage(500);
    h.Restore();
    Assert.AreEqual(200f, h.Current); Assert.IsFalse(h.Dead);
    h.Damage(500);
    Assert.AreEqual(2, deaths);
}
```

- [ ] **Step 2:** EditMode — does not compile (no `Restore`).
- [ ] **Step 3:** implement per Interfaces.
- [ ] **Step 4:** EditMode: all pass (38 old + 2).
- [ ] **Step 5:** commit own files.

### Task 2 [Devin]: `Fortress` and `FortDoor`

**Files:** Create `Combat/Fortress.cs`, `Combat/FortDoor.cs`,
`Tests/EditMode/FortressTests.cs`

**Interfaces — Consumes:** `HealthBehaviour.Restore()`.
**Produces** (assembly `Gorge.Combat`):

`public sealed class Fortress : MonoBehaviour` (on `Post`)
- fields: `FortDoor door`, `Transform heart`, `float wallRadius = 8.85f`,
  `float upperHeight = 5.2f`, `float upperRadius = 10.5f`
- `FortDoor Door`, `Transform Heart`, `bool Passable` (no door -> `true`)
- `static bool IsInsideOffset(Vector3 offset, float wallRadius, float upperHeight, float upperRadius)`
  — horizontal radius smaller than `wallRadius`, or `offset.y > upperHeight`
  and radius smaller than `upperRadius` (balcony)
- `bool IsInside(Vector3 world)`
- `static bool Separated(bool aInside, bool bInside, bool passable)` —
  `!passable && aInside != bInside`
- `static bool Blocks(Vector3 a, Vector3 b)` — `Separated` for at least one
  enabled fortress (list maintained in `OnEnable`/`OnDisable`)

`[RequireComponent(typeof(HealthBehaviour))] public sealed class FortDoor : NetworkBehaviour`
- fields: `Transform leaf`, `Vector3 openLocalPosition`, `Vector3 openLocalEuler`,
  `NavMeshObstacle obstacle`, `Vector3 doorwayCenter`, `Vector3 doorwaySize`
  (local), `Transform outsidePoint`
- `HealthBehaviour Health`, `Transform OutsidePoint`, `bool IsOpen`
  (synchronized), `bool IsBroken` (= `Health.Dead`), `bool Passable`
  (open or broken)
- `void Interact()` — toggles on the host, the client sends an RPC to the host
- `static bool CanToggle(bool broken, bool open, bool occupied)` — a broken
  one cannot; an open one with an occupied doorway cannot close
- doorway occupied: `Physics.OverlapBox` (ignoring triggers) finds a
  `CharacterController` or `NavMeshAgent` (including in parents)
- `void ResetForNewDay()` — on the host at phase `Prep`: `Health.Restore()`,
  open only if the doorway is occupied
- look on both machines: the leaf (`leaf`, with its solid collider) hidden
  if broken; open — in the `open...` pose, closed — in the original;
  `obstacle.enabled = !Passable`
- `static string Label(bool broken, bool open, float current, float max)`

- [ ] **Step 1: tests**

```csharp
[TestCase(0, 0, 8f, true)]      // at the wall inside
[TestCase(0, 0, 9.3f, false)]   // flush outside
[TestCase(0, 20.9f, 9.8f, true)]  // balcony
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
[TestCase(false, false, true, true)]   // opening an occupied one is fine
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
```

- [ ] **Step 2:** EditMode — does not compile.
- [ ] **Step 3:** implement per Interfaces.
- [ ] **Step 4:** EditMode: all pass.
- [ ] **Step 5:** commit.

### Task 3 [Devin]: roles and target selection

**Files:** Create `Creatures/CreatureTactics.cs`,
`Tests/EditMode/CreatureTacticsTests.cs`

**Interfaces — Produces** (`Gorge.Creatures`; `Targeting` is not removed):

```csharp
public enum CreatureRole { Wall, Heart, Hunter }
public enum CreatureGoal { Walls, Door, Heart, Player }
public struct Situation
{
    public bool creatureInside, passable, hasPlayer, playerInside;
    public float toWalls, toDoor, toHeart, toPlayer;
}
public static class CreatureTactics
{
    public static CreatureRole RoleFor(int spawnIndex);   // zero-based: 1 -> Heart, 3 -> Hunter, cycling over 5
    public static CreatureGoal Choose(CreatureRole role, Situation s);
}
```

Rules of `Choose`. The player is reachable if he exists and (is on the same
side as the creature, or the passage is open). Inside: hunter -> reachable
player, else the heart; the rest -> the player if reachable and nearer than
the heart, else the heart. Outside: own goal — walls (`Wall`), else the door,
or the heart when the passage is open; the player replaces it only if
reachable and nearer.

- [ ] **Step 1: tests**

```csharp
static Situation S(bool inside, bool passable, bool playerInside,
    float walls = 5, float door = 6, float heart = 12, float player = 30)
    => new Situation { creatureInside = inside, passable = passable, hasPlayer = true,
        playerInside = playerInside, toWalls = walls, toDoor = door, toHeart = heart, toPlayer = player };

[Test] public void Roles_SecondAndFourthOfFive()
{
    var got = string.Join(",", Enumerable.Range(0, 7).Select(CreatureTactics.RoleFor));
    Assert.AreEqual("Wall,Heart,Wall,Hunter,Wall,Wall,Heart", got);
}
[Test] public void ClosedDoor_PlayerInside_IsIgnoredFromOutside()
{
    var s = S(false, false, true, player: 1);
    Assert.AreEqual(CreatureGoal.Walls, CreatureTactics.Choose(CreatureRole.Wall, s));
    Assert.AreEqual(CreatureGoal.Door, CreatureTactics.Choose(CreatureRole.Heart, s));
    Assert.AreEqual(CreatureGoal.Door, CreatureTactics.Choose(CreatureRole.Hunter, s));
}
[Test] public void OpenPassage_DoorRolesGoForHeart_WallsKeepWalls()
{
    var s = S(false, true, true);
    Assert.AreEqual(CreatureGoal.Heart, CreatureTactics.Choose(CreatureRole.Hunter, s));
    Assert.AreEqual(CreatureGoal.Walls, CreatureTactics.Choose(CreatureRole.Wall, s));
}
[Test] public void NearerPlayer_IsChased()
{
    Assert.AreEqual(CreatureGoal.Player, CreatureTactics.Choose(CreatureRole.Wall, S(false, false, false, player: 3)));
    Assert.AreEqual(CreatureGoal.Player, CreatureTactics.Choose(CreatureRole.Heart, S(false, false, false, player: 4)));
}
[Test] public void Hunter_Inside_ChasesFarPlayer()
    => Assert.AreEqual(CreatureGoal.Player, CreatureTactics.Choose(CreatureRole.Hunter, S(true, false, true, heart: 3, player: 21)));
[Test] public void Hunter_Inside_PlayerBehindClosedDoor_HitsHeart()
    => Assert.AreEqual(CreatureGoal.Heart, CreatureTactics.Choose(CreatureRole.Hunter, S(true, false, false, player: 2)));
[Test] public void Others_Inside_PickNearer()
{
    Assert.AreEqual(CreatureGoal.Heart, CreatureTactics.Choose(CreatureRole.Wall, S(true, true, true, heart: 3, player: 21)));
    Assert.AreEqual(CreatureGoal.Player, CreatureTactics.Choose(CreatureRole.Heart, S(true, true, true, heart: 8, player: 3)));
}
[Test] public void NoPlayer_KeepsOwnGoal()
{
    var s = S(true, true, true, player: 0); s.hasPlayer = false;
    Assert.AreEqual(CreatureGoal.Heart, CreatureTactics.Choose(CreatureRole.Hunter, s));
}
```

- [ ] **Step 2:** EditMode — does not compile.
- [ ] **Step 3:** implement.
- [ ] **Step 4:** EditMode: all pass.
- [ ] **Step 5:** commit.

### Task 4 [Devin]: creature behaviour

**Files:** Modify `Creature.cs`, `WaveRunner.cs`, `CreatureAnimator.cs`

**Interfaces — Consumes:** `Fortress`, `FortDoor`, `CreatureTactics`,
`HitZones.DistanceTo`.
**Produces:** `Creature.Init(..., CreatureRole role = CreatureRole.Wall)`.

- [ ] **Step 1:** if the post has no `Fortress`, `Update` works as now.
- [ ] **Step 2:** with `Fortress`: distances — to the post zones (`toWalls`),
  door and heart through `HitZones.DistanceTo`, to the player directly. Go:
  walls — the aim point pushed **0.6 m outward** from the post axis (otherwise
  the nearest navmesh may be inside); door — `OutsidePoint`; heart — the heart
  aim point; player — his position. No door — passage open.
- [ ] **Step 3:** hit within `attackRange`: walls -> the post; heart -> the
  post with multiplier `heartDamageMultiplier = 2`; door -> `door.Health`;
  player -> only if creature and player are on the same side, otherwise keep
  walking.
- [ ] **Step 4:** `WaveRunner` counts spawns from zero at each night's start
  and passes `CreatureTactics.RoleFor(n)`.
- [ ] **Step 5:** `CreatureAnimator`: a target without `HitZones` (the player)
  does not count if `Fortress.Blocks`; for the post with `Fortress`, a creature
  inside measures distance to the heart.
- [ ] **Step 6:** all EditMode, PlayMode **3/3** on the current scene.
- [ ] **Step 7:** commit.

### Task 5 [Devin]: the E key and the door label

**Files:** Modify `Player/PlayerInteractor.cs`, `UI/HudBinder.cs`

**Interfaces — Consumes:** `FortDoor.Interact()`, `FortDoor.Label`,
`Fortress.Door`.

- [ ] **Step 1:** E: if the ray (range `interactRange`) hit an object with a
  `FortDoor` in its parents — `Interact()`. Otherwise crate pickup as now.
  The door works even with a full magazine.
- [ ] **Step 2:** `HudBinder`: field `[SerializeField] TMP_Text doorHpText`;
  the door is taken from `postHealth` through `Fortress`; no door — empty
  string.
- [ ] **Step 3:** all EditMode, PlayMode 3/3.
- [ ] **Step 4:** commit; in the journal: "tasks 1-5 ready" plus the test
  outcome. If the editor was busy and tests did not run, write as much.

### Task 6 [Claude]: draft, first floor

**Files:** Create `Prefabs/Env/FortDraft.prefab`; modify `Slice.unity`, both
`NavMesh-*.asset`

**Interfaces — Consumes:** tasks 1-5.

Dimensions: ring wall with outer radius **9.0**, thickness **0.3**, height
**5.2**; doorway at the back **2.0 x 3.0**; firing slits **0.8** wide (narrower
than the creature body 0.9), bottom 1.2, top 1.9: **two at the door at +/-14 deg**
and the rest around, at least **14** total; heart — a solid cylinder radius
0.8, height 1.6 in the centre, with its own light; light inside. Above 5.2 —
only the silhouette of trunk and cabin, no passage.

Where the numbers come from (calculation, not measurement): from eye height
1.6 at 0.35 m from the wall a creature 0.6 m outside is visible through such a
slit about +/-2 m sideways, while at width 0.6 and wall 0.5 — only +/-1 m.
The circumference at that distance is about 60 m. Visibility is verified by
rays at step 5; if insufficient — add slits or a small window in the door.

- [ ] **Step 1:** tests green, tasks 1-5 verified by me. Write a target-state
  scene check and watch it fail.
- [ ] **Step 2:** the prefab; instances under `Level` and `LevelB` at local
  point (0, 0, -5); `StoneTower` disabled, not deleted.
- [ ] **Step 3:** on `Post` and `PostB`: `Fortress`; child `Door` at local
  point (0, 0, -8.85): `HealthBehaviour` 200, `FortDoor`, `HitZones` with a
  zone, leaf with collider, carving `NavMeshObstacle`,
  `OutsidePoint` 1.5 m outward; child `Heart`: `HitZones` with a zone of
  radius 0.9. `HitZoneBase` radius 9.0, `HitZoneEntrance` deleted.
  The posts' `GlobalObjectIdHash` unchanged in the diff.
- [ ] **Step 4:** player spawn A (0, 0.1, -1.5) yaw 180, B (0, 0.1, 91.5)
  yaw 0. HUD: `DoorHpText` above `PostHpText`, wired in `HudBinder`;
  hint "E — crate / door".
- [ ] **Step 5:** a re-bake without changes yields the saved map; then bake
  both navmeshes (with the open doorway). By rays: a creature 0.6 m off the
  wall every 15 deg (and at the door) visible through at least one slit from
  eye height 1.6. Player capsule: enters the open door, circles the heart,
  cannot pass a closed one.
- [ ] **Step 6:** in Play (navmesh carving works only in game).
  Door closed: the path from creature spawns to `OutsidePoint` complete, to
  the heart absent; open: complete to the heart. Then both sides by creature
  hits: the wave arrives and splits by roles; the door breaks, door creatures
  enter; the heart loses 20 per second from one; the hunter goes after the
  player inside; the "wall" ones hit from outside including the rear side; no
  creature stands aimless longer than 5 s; no damage through wall and closed
  door; E opens and closes; does not close with a creature in the doorway; a
  player in the open doorway takes hits; own shot and own mine blast do not
  subtract door and fortress integrity; on day two the broken door is intact,
  closed and blocks; at zero fortress "Game over".
- [ ] **Step 7:** all EditMode, PlayMode 3/3, no console errors,
  `Time.timeScale` = 1. Outcome into the journal.

### Task 7 [user and Claude]: first checkpoint

- [ ] **Step 1:** the user plays and reports crampedness, slits, door
  and difficulty.
- [ ] **Step 2:** fix one thing at a time and play again. Moving to task 8 —
  at the user's word.

### Task 8 [Claude]: draft, staircase and top

**Files:** Modify `FortDraft.prefab`, both `NavMesh-*.asset`

Staircase: ramp spiral between radii **2.8 and 4.8**, **11 m of rise per
turn** (32 deg at the inner edge), steps visual only; a low 1.1 m wall at
the inner edge; opening in the ceiling; top floor at **20.9**; room
with window openings; balcony toward the gorge with railing, no farther than
radius **10** from the axis.

- [ ] **Step 1:** build; re-bake.
- [ ] **Step 2:** the capsule climbs and descends without falling out past
  the walls; the navmesh path from creature spawns to the balcony complete
  with the door open.
- [ ] **Step 3:** in Play the hunter after the break-in reaches the player on
  the balcony and hits him; the other intruders at balcony distance hit the
  heart.
- [ ] **Step 4:** measure the player's time balcony -> slit and back, and the
  creature's time to the balcony (calculation was about 10 and 17 s).
- [ ] **Step 5:** tests, console, journal.

### Task 9 [user and Claude]: second checkpoint and two-player game

- [ ] **Step 1:** the user plays; tune one thing at a time (wave, door
  integrity, heart multiplier, creature speed). He picks numbers by feel.
- [ ] **Step 2:** live two-player check (Review Focus, item 5). Until done,
  write as much.
- [ ] **Step 3:** verified sizes recorded in the journal for the pretty model.
