# "Fortress": the tower as home and defence objective

Date: 2026-11-28. Status: **approved by the user (2026-11-28)**.
Code, models and scene have not yet been changed per this document.

## Why

The user's words: "the tower is a home, a fortress you must defend".
The tower stands in the centre of the plateau at the post's place. Inside, in his words:
in the middle a staircase and, "say", a storage; upstairs, where the glazing is,
the living zone, the firing zone (balcony) and the armoury. To the question whether
creatures could break inside, the answer: "both".

**How this is understood** (correct if wrong): creatures hit the fortress from outside
and, in addition, can break the door and burst inside.

```
TOP (glazing)    living zone · armoury · balcony (firing zone)
MIDDLE           staircase · storage (idea)
BOTTOM           entrance door (added by me)
```

## Stages

This is several independent pieces of work. The order proposed by me,
the user did not object. After each stage the game is playable.

| Stage | What appears | Design |
|---|---|---|
| 1. Fortress | the round tower in the centre is the post; creatures hit the walls | this document |
| 2. House | door with integrity, intrusion, staircase, floors, balcony, second tower | separately, after stage 1 |
| 3. Rooms | what the storage, armoury and living zone give | separately |

## Approaches

| Option | Pros | Cons |
|---|---|---|
| Fortress exterior only | least work | does not feel like a home |
| House with a lift to the balcony | no staircase or new interior needed | no rooms |
| **A real house** | most like a home | the biggest job, model rework |

I advised the lift. The user described rooms and a staircase, that is, chose
**the real house**. Stage 1 is needed for any option.

## Stage 1. Fortress

### Goals
- The fortress IS the post: it has the post's integrity (300), at zero the run
  is lost. The rule "death of player or post = the end" is unchanged.
- Creatures deal damage by reaching the fortress **from any side**, including
  the protruding entrance at the back.
- The player circles the fortress; crates and spawn remain reachable.
- Identical on both sides, solo and co-op.

### Stage non-goals
- Going inside, door with integrity, staircase, balcony, rooms.
- Fortress repair, new creature and weapon types.
- Square tower on the second post (stage 2).

### Anti-goals
- A fortress creatures cannot damage.
- A creature stuck at the wall not attacking.
- One's own shot at the wall subtracting fortress integrity.

### What exists now (measurements in Unity, side A positions)
- The plateau inside the walls x +/-30, z -25...15. The post at (0, 0, -5), that is the centre.
- The round tower (`Env/TowerFilm.prefab`) stands in the east corner,
  instances `StoneTower` under `Level` and `SideB/LevelB`; it has 36 mesh
  colliders on the base and entrance.
- Base: radius about 8.9 m at faces and 9.6 m at corners. The entrance
  protrudes backward up to 13.2 m from the axis.
- `Creature` measures distance to the post's `transform.position`,
  `attackRange` 2 m, and drives the agent into that point. `Targeting` compares
  this distance with the distance to the player.
- `CreatureAnimator.ScanTargets` measures to the `transform` of any
  `HealthBehaviour`. `PlayerInteractor` forbids a mine closer than
  `minPostDist` 5 m from the post centre. `HudBinder` writes "Post N/300".
- `WeaponShooter` hits only the `damageMask` layers, but its ray
  is stopped by any collider.
- Wave: 5 creatures, 6 s interval; creature speed 3 m/s.
- The PlayMode test requires a `PostObjective`.

### The decision

The `Post` object stays the same (it holds `HealthBehaviour`, `PostObjective`,
`NetworkObject`, `SideMarker`, `EffectPlayer`): the scene network object is not
recreated, its position unchanged. The tower axis is placed at this point.
The beacon (visible cylinder and its collider) is removed.

**Hit zones.** The post gains a set of simple colliders along the fortress
outline (the base and separately the entrance). The distance from a creature or mine
to the fortress is the **horizontal distance to the nearest zone**.
- Zones are triggers on the `Ignore Raycast` layer: they do not interfere with
  shots, crate pickup, mine placement, walking and navmesh re-baking. Verify
  this in fact.
- Zones sit on **child objects** of the post without their own `HealthBehaviour`:
  the mine (`Trap`) and the weapon look for the target on the collider's own
  object, and a zone on the post's object would take their damage.
- `Collider.ClosestPoint` works only with Box, Sphere, Capsule and
  convex MeshCollider. The tower meshes are unsuitable for it.
- If the post has no zones, behaviour is unchanged: distance to `transform`.
  This way the code can merge before the scene change.

**Code (Devin):**
1. `Creature`: for the post take the distance to the nearest zone, in target
   selection too; drive the agent to the nearest zone point, not the centre
   (the centre is inside a navmesh hole).
2. `CreatureAnimator`: swing by the same distance.
3. `PlayerInteractor`: no mine closer than **2 m from the wall**
   (my decision: the meaning of the "not flush" rule is preserved).
4. `HudBinder`: "Fortress N/300" instead of "Post".
5. A test for the zone distance calculation. Put the shared zones component
   where `Gorge.Creatures` and `Gorge.Player` can see it (e.g.
   `Gorge.Combat`).

**Scene (Claude), both sides:**
1. `StoneTower` to the post point, balcony toward the gorge, entrance backward.
   Calculated gaps: ahead to the edge about 10 m, behind past the entrance
   about 7 m, at the sides about 20 m.
2. Remove the wooden watchtower (`Level/Watchtower` and its copy on B): the
   fortress replaces it and they intersect *(my decision, verify)*.
3. The player spawns in front of the fortress facing the gorge, about z = 7
   *(my decision, verify)*.
4. Move the crate points `SupplyPoint0`, `1`, `5` and their pairs on B to
   free places around; leave the other three untouched.
5. Remove the lantern and `PostLight` from the fortress footprint; move the
   light to the door.
6. Add hit zones, re-bake both navmeshes. Before that make sure a re-bake
   without changes yields the previous map.

### Night difficulty

Creatures have a shorter walk to the fortress. Now from spawn to the first
hit on the post it is 6-8 s (path 20-26 m minus 2 m range). With the fortress
in the centre, estimate 2.5-5 s. After the rearrangement the time is measured
in fact, then the user plays the first night. If too hard, tune creature speed,
wave interval and size or fortress integrity. Numbers are not
changed in advance.

### Done when
- From all 4 spawns of both sides creatures reach the fortress and subtract
  integrity; the hit verified separately in front, at the sides, behind and at the entrance.
- The player circles the fortress, does not spawn inside colliders and
  reaches all 6 crate points.
- A shot at the wall does not subtract integrity; a mine cannot be placed closer
  than 2 m from the wall and can be placed farther.
- The HUD writes "Fortress"; at zero integrity the game is over.
- EditMode and PlayMode pass, no console errors.
- Two-player game verified live. Until done, write as much.

### Order
First Devin's code (with the old scene behaviour unchanged), then the scene.

### At the implementer's discretion
Shape and number of hit zones, exact crate and spawn places, where to hang
the door light, the zone component name.

## Stages 2 and 3: what is already known

Discussed separately; here only what must not be lost.
- Creatures both hit from outside and burst in through the door.
- **Model requirements to avoid rework** *(my numbers, refine at
  stage 2 design)*: staircase no narrower than 2 m and no steeper than 35 deg,
  a smooth ramp for the collider (player `stepOffset` 0.3, slope up to 45 deg;
  creature radius 0.5, height 2); openings no narrower than 1.4 m and no lower
  than 2.2 m; ceilings from 2.4 m; cabin glazing — thin walls, not a solid
  block; normals outward; model root at (0,0,0); object names unchanged.
- Measurement on the round tower: from the balcony the ground closer than
  about 14 m from the axis is not visible, so creatures at the walls cannot
  be reached from there.
- Proposal (unconfirmed): the round tower on our post, the square
  `WestTower` from `_ref_scene.glb` on the second, balconies facing each other;
  rooms and capabilities identical, as the side equality of the general
  design requires. The square tower was neither measured nor exported
  into the project.
- What the storage, armoury and living zone give — undecided.
