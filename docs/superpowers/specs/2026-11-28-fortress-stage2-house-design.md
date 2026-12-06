# "Fortress", stage 2: the house (block draft)

Date: 2026-11-28. Status: **approved by the user (2026-11-28)**.
Code, models and scene unchanged per this document.
Base: `2026-11-28-fortress-design.md` (stage 1 done, `203a59c`).

## Why

User: "the tower is a home, a fortress you must defend". After
stage 1: "the nights are easy, but you cannot enter the tower, the door
does not open". Needed: the tower can be entered and defended from inside,
and creatures can break the door and burst in.

## What exists now

- `TowerFilm.fbx` — a stack of **closed solid bodies**: base 0-2.8 m
  (radius 9.6) and 2.8-5.2 m (7.6), trunk 5.1-17.7 m (5.4), cabin up to 23 m.
  Door `Mesh_298` is glued to the solid block `Mesh_296`. No empty space
  inside, no door code.
- `Creature` picks the nearest of "fortress / player" by distance, **ignoring
  walls**; hits from 2 m, 10 damage per second, speed 3 m/s.
- Hit zones cover all the tower's insides too: from inside the distance to
  them is 0.
- `HealthBehaviour` synchronizes over the network; integrity does not
  regenerate between days.
- Creatures spawn in front (at the gorge), the door is at the back: by navmesh
  37-38 m to it, about 12-13 s.

## Goals
- The player opens the door, enters, climbs the staircase to the balcony.
- From the lower floor through the firing slits a creature at the wall and at
  the door is visible and killable.
- Part of the wave breaks the door; once inside, breaks the fortress heart or
  goes for the player.
- Part of the wave keeps hitting the walls.
- The sizes of door, staircase and slits are verified by play **before** the
  pretty model.

## Non-goals
- The pretty model (Devin's next job, to the verified sizes).
- What the storage, armoury and living zone give (stage 3): floors empty for now.
- Square tower on the second post: both sides have the same one.
- Fortress repair, new creature and weapon types.

## Anti-goals
- A creature stuck at the closed door or wall attacking nothing.
- Damage through a wall or closed door (either direction).
- The player gets stuck, falls through or ends up trapped with no exit.
- A door that is never worth defending.
- Own shot or mine subtracting integrity of door, heart or walls.

## Approaches

| Option | Pros | Cons |
|---|---|---|
| **Block draft, then the model** | sizes change fast, play verified early | the tower is gray for a while |
| Pretty model by floors right away | always pretty | inconvenience -> model rework |

The whole model at once, without in-between checks, was rejected: mistakes
would surface at the end. **The user chose the draft** (I advised it too).

## User decisions
- Burst-in creatures both break the heart below and go after the player,
  including up the staircase.
- Part of the wave breaks the door, the rest hit the walls.
- Close targets are shot through the slits on the lower floor; the balcony is
  for far ones.
- In the middle the staircase (and, "say", storage — stage 3); upstairs the
  glazing: living zone, firing balcony, armoury.
- Of those going to break the door, **half after the break-in hit the heart,
  and half hunt the player wherever he is**: the balcony is no refuge.
  (By the single rule "hit the nearest", a creature would never walk from the
  heart to the balcony, about 21 m.)

**How this works** (details mine): of the two "door" creatures in each
five, the second goes to the heart, the fourth is the hunter. Until the break-in
both break the door. The hunter, once inside, walks to the player however far
he is; while the player cannot be reached (he is outside behind a closed door),
the hunter hits the heart. A creature that ran inside in pursuit but is not
a hunter picks the nearer: heart or player.

## Rules (my proposals, the user may correct)

**Integrity.** "Fortress 300" is the shared pool, and it IS the heart on the first
floor (the `Post` object remains the carrier). Hits on the walls from outside
subtract it as now. A hit on the heart from inside is **twice as strong**
(20 per second): otherwise breaking the door is pointless for creatures.

**Door.** Its own integrity **200** (two creatures break it in 10 s). The player
opens and closes with the E key; it cannot close while someone stands in the
doorway. Creatures cannot open. A broken door stays an opening until the start
of the next day, then it is restored. The HUD shows door integrity.

**Who goes for the door.** Every second and fourth creature of each five.
If the door is open or broken, they walk in at once. On the way they, like
everyone, switch to the player if he is closer than their target.

**Inside.** A burst-in creature measures distance to the heart, not to the wall
zones (from inside the distance to them is 0).

**Walls separate.** While the doorway is closed, a creature outside neither hits
nor chases the player inside, and vice versa; the animation swing follows the
same rule. An open or broken doorway joins the sides: any creature chasing the
player inside may enter. The balcony counts as "inside".

**The door at day start** stands intact and closed; if a player stands in the
doorway — open.

**Firing slits.** Real holes around the lower floor, narrower than a creature's
body (a creature cannot climb through nor hit through them). Shots pass.

**Mines** — outside only, as now (no closer than 2 m from the wall).
**Crates** — outside in their former places: for ammo one must go out.
**The player spawns** inside, on the first floor.

## The draft tower

Built in Unity from simple shapes; the current `StoneTower` is disabled, not
deleted. Silhouette and large sizes — as the model's, so the pretty model
lies onto the same colliders. Hit zones are fitted to the draft: there is no
porch in it, hence no porch zone.

| What | Requirement |
|---|---|
| lower floor | floor at ground level, inside about 8 m from centre, ceiling from 3 m, light inside |
| door | at the back, in the base wall, no protruding porch; opening no narrower than 2 m and no lower than 2.8 m |
| firing slits | around, at least 8, two beside the door |
| staircase | around the centre inside the trunk (inner radius about 4.8), no narrower than 2 m, no steeper than 35 deg at the inner edge, smooth ramp collider, headroom from 2.4 m |
| top | floor at about 20.9 m, glazed room (thin walls) and balcony toward the gorge |
| heart | centre of the first floor, a noticeable object, walk-around from all sides |

**Calculation, not measurement:** the staircase comes out about two turns and 50 m.
Player ascent or descent — about 10 s, creature — about 17 s. This
is the main thing the draft must verify: whether running between
balcony and slits takes too long.

## Constraints
- Unity 6000.3.10f1.
- `Post` and `PostB` not recreated and not moved (`NetworkObject`).
- Door state and integrity decided by the host; both players see the same,
  the client opens the door through a host request.
- Both sides identical.
- Navmesh: agent radius 0.5, height 2; paths must go through the open
  doorway, across the first floor and up the staircase. A closed door blocks.
- Without stage 2 components in the scene the code behaves as now, so it
  can merge before the scene.
- Shared working folder; commit and push — at the user's request.

## Who does what and in what order
Code and tests — Devin; draft tower, scene, navmesh, verification — Claude.
Two checkpoints, after each the user plays:
1. **First floor:** door, slits, heart, intrusion.
2. **Staircase and top:** ascent, balcony, pursuit upstairs.

## Done when
- The door opens and closes on E; closed admits neither player nor
  creatures.
- Part of the wave reaches the door from all spawns, breaks it, enters and
  hits the heart; the rest hit the walls. No creature stands idle.
- A creature at the wall and at the door is visible and killable through at
  least one slit (verified by rays around).
- No damage through wall and closed door.
- The player walks from entrance to balcony and back; a creature walks the
  same path.
- The hunter after break-in reaches the player on the balcony.
- Own shots and mines do not subtract door and fortress integrity.
- At zero "Fortress" the game is over.
- EditMode and PlayMode pass, no console errors.
- Two-player game verified live; until then — write as much.

## Night difficulty
Nights are easy now (user's words). Wave numbers unchanged until the first
checkpoint: the intrusion itself changes the fight. Then one tuning at a time.

## At the implementer's discretion
What the draft is assembled from, number and exact size of slits (within
"Done when"), how the navmesh learns about the door, how inside/outside is
determined, component names, the look of the heart and the door label on the HUD.
