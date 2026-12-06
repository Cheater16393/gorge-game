# "Fortress", stage 3: the West tower (block draft)

Date: 2026-11-29. Status: **approved by the user (2026-11-29)**. Nothing per
this document has been built yet. Two corrections found while writing the
plan are marked with the word "correction". Replaces the draft round tower
from `2026-11-28-fortress-stage2-house-design.md` (saved in `58ded0b`).

Tags: **[U]** decided by the user; **[M]** my proposal, open to correction.

## Why

**[U]** The spiral staircase leaves no room for armoury, kitchen and bedroom;
the staircase must be straight. **[U]** We build the West tower.

**[U]** How the defence should play (the film's idea):
1. Creatures come from the cliff. Mines are hung on the cliff.
2. From cliff to tower there is enough distance to start shooting from the balcony.
3. If ammo runs out at your own base, the partner helps with fire from the
   other tower.

References: 8 pictures in `TowerReferefnc/` (neural-net generated,
inconsistent in places) and a description of the towers sent by
the user. The pictures do not go into git.

## What exists now (scene measurements 2026-11-29)

| What | Value |
|---|---|
| Tower axes A and B | z = -5 and z = 95, 100 m apart |
| Own side's cliff edge | z = 15 (side B — 75), a 60 m drop |
| Creature spawn points | z = 13, 2 m from the edge |
| Plateau | z from -25 to 15 |
| Wave | 5 creatures, one every 6 s; integrity 50, speed 3 m/s |
| Weapon | damage 25 (two hits per creature), magazine 30, range 500 m |
| Crates | 6 per side with 10 rounds, laid out every morning |
| Mines | 2 per day, damage 80, radius 3 m, placed with the Q key |

**Time to shoot is short now** (straight-line calculation, creature hits from 2 m):
from appearance to the current tower's wall about **3 s**.

## Goals
- Tower silhouette and layout like the West one in the pictures.
- Straight zigzag flights from entrance to hall; in the hall a sleeping corner,
  kitchen, observation post and weapon corner.
- From the balcony one can start shooting as soon as creatures leave the
  cliff, and the shooter has time for it.
- The climb noticeably faster than the current 19 s.
- All fortress rules from stage 2 and both of today's creature fixes
  keep working.

## Non-goals (separate stages, order **[M]**)
1. Mines hung on the cliff as in the film. For now a mine can be placed
   with Q at the very edge: one can walk there up to z = 14.5.
2. Partner assistance: magnifying scope and, if needed, ammo transfer.
   Shooting across the gorge at the other side's creatures already exists
   in code (damage applies to any creature; untested live in duo).
3. Machine guns and spotlights on the balcony.
4. The East tower on the second side.
5. Outside bunker, radio, roof, generators, bathhouse and the rest of
   the description.

Also not now: actions in the corners (sleep, eat, take ammo from the rack),
working lift, the pretty model.

## Anti-goals
- A creature stuck on a flight, landing or corner attacking nothing.
- Damage through wall, floor or closed door.
- Player gets stuck, falls off the staircase or balcony, ends up trapped.
- The balcony does not show where creatures come from.

## Approaches

| Question | Options | Chosen |
|---|---|---|
| Layout | one hall upstairs with corners; rooms by floors; one hall and armoury below | **one hall** — as in the pictures and the description; I understood the user's choice from "we build the West tower" **[M: confirm]** |
| Which tower first | West (square); East (round) | **West [U]**, on both sides **[M]** |
| Armoury | outside bunker (description); corner in the hall (pictures) | corner in the hall for now; bunker later **[M]** |
| How to give shooting time | move the tower away from the cliff; extend the plateau toward the gorge; creatures climb the cliff for a long time | **move it 7 m [M]**: does not change the gorge, needs no new animation |
| What to build the draft with | simple shapes in Unity; straight to a Blender model | **Unity [M]**: sizes change fast, colliders exact |

**[U]** Blender may be used. **[M]** It will be needed for the pretty
model, after the sizes are verified by play. Who makes it (Devin or
Claude) we decide then; one model is not built by two.

## Dimensions

All of these are **initial values [M]**: estimated from side views (measured
against a 2.2 m door, low accuracy) and fitted to player and creature. Verified
by play. Coordinates relative to the tower axis, +z toward the cliff.

| What | Value |
|---|---|
| Tower axis | A: z = -12, B: z = 102 (was -5 and 95) |
| Trunk | square **10 x 10** outside, wall 0.3, inside 9.4 x 9.4 (widened, was 8 x 8) |
| Door | at the back, toward the forest, 2.0 x 3.0 (narrower in the pictures; this admits player and creature), shifted right of centre so as not to hit the staircase |
| Buttress | two sloped wedges flanking the door, solid |
| Balcony and hall floor | 12.0 |
| Hall | square **12 x 12** outside, height 3.0, overhangs the trunk (was 10 x 10) |
| Balcony | front and both sides, 1.8 wide; none at the back. Edge out to +/-7.8 |
| Rails | thin handrail on posts (verified on the round tower: solid ones block the view) |

Calculated time from creature appearance to the wall: with the current axis and this
tower about **4 s**, with the tower moved back **6-8 s**. Straight-line calculation.
The price: the partner will be farther, about 83-108 m instead of 78-101.

## Expansion (2026-11-29)

**[U]** "The whole tower": after the first build the staircase opening together with
the useless strip beside it occupied almost half the hall width. The tower
was widened by 2 m; **the staircase stayed the same** and stands in the rear-left
corner (flights z -3.1...1.1, front landings z 1.1...2.8 with railing in front).
Shields at the right wall x 4.1...4.7. The front wall came 1 m closer to the cliff;
the towers were not moved. Read the table sizes and below with this correction.

**The strip left of the opening (2026-11-30, correction per in-game verification).**
The 0.9 m strip between the staircase opening and the hall's left wall was closed
with rails at both ends. A player standing there was more than 1 m from the floor
the creatures walk on: 15 of 24 probe creatures dithered, the rest hit through
the partition from the left balcony.

## Layout

```
Side view                       Hall, top view (top = forest, bottom = cliff)

   roof (visual)                 +--------------------------------+
 ______________                  |           | beds       cabinets|
|     hall     |___ balcony      | opening   |                    |
|______   _____|___| -> cliff    | staircase |    free            | door
      |  / |                     | railed    |    floor    kitchen| to balcony
      |  \ |  flights            |           |             table   |
      |  / |                     |           |            rack     |
 _____|  \ |                     |   post: table, radio, screens   |
|door shields|                   +----====== windows to cliff ==--+
                                    balcony front and sides
```

**Below.** Door at the back. **[M]** The fortress heart — power shields at the
right wall (integrity 300 and double heart damage unchanged). A creature must
be able to reach them from three sides. Small cabinets for looks.

**Firing slits [M].** The pictures have none, but creatures under the balcony
and at the door are not visible from above (calculation). We keep narrow slits
(0.8 x 0.7, bottom 1.2) as before, front and right, plus one right of the door
(correction: was "two at the door", but left of the door inside stands the
filled staircase bottom). Exact number — by ray verification. Earlier the user
chose "slits below"; the question about the pictures has no direct answer yet.
On the left, behind the flights, there will be no slits.

**Staircase.** 5 straight flights of 2.4 m rise along the left wall, in two
1.6 m strips; landings 1.6 m deep at the ends (narrower and a creature cannot
turn: a navmesh passage must remain on the landing). Flight length
4.2 m, slope 30 deg. Collider — a smooth sloped deck, steps are visual only. The bottom
of the first flight, wherever under-deck headroom is below 2.4 m, is filled.
Headroom at least 2.4 m. Railings 1.1 m on both sides of flights and landings.
Calculated path from entrance to balcony about 40 m, **10-12 s**.

**Hall.** One hall. The well is no longer needed: the through-floor hit was
fixed in code. Floor solid except the staircase opening along the left side
(about a third of the hall, railed; size per the "2.4 m headroom" rule). Furniture
per the pictures, moved into the free two thirds: bunk bed and cabinets at the
back, kitchen and table, weapon rack and crates on the right, observation post
at the sloped windows. To the balcony — an opening in the right wall (always
open); a second door on the left, as in the picture, only if a passage remains
past the staircase opening. Front windows — visual, no glass in colliders.

**Furniture.** Large — solid, so nothing walks through it; passages between
items at least 1.4 m. Small — no colliders.

**Visual only:** mesh cage by the staircase, machine guns, roof with
spotlights, siren and antenna, facade ribs.

## What moves around it [M]
- `Post` and `PostB` shift 7 m away from the cliff. The objects are not
  recreated, their `GlobalObjectIdHash` does not change. This cancels the
  stage 2 rule "do not move".
- Player spawn — inside, below. Crates stay outside; those caught under
  the tower are moved. Creature spawn points do not move.
- Door, heart, hit zones, HUD labels — to new places.
- `FortDraft` is replaced by the new `FortWest` prefab; the old one stays in
  git history. `StoneTower` stays disabled.
- Both navmeshes are re-baked.

## What changes in code
- `Fortress` currently understands "inside" only as a **circle**. The square
  tower needs a rectangle: separately for the trunk and for the top with the
  balcony. A circle does not fit: it either fails to cover the room corners
  (then one can hit through the wall there), or captures the street at
  mid-walls. New tests needed.
- Correction: the shields stand at the wall, and a creature outside ends up
  0.8 m from them. The heart can be hit **only from inside**, and the creature
  must walk to a point in front of the shields inside (`Fortress.HeartApproach`),
  otherwise it will stop under the wall outside.
- Ban on placing a mine **inside the fortress**. Currently the ban rests only
  on horizontal distance to the walls: at the round tower it covered the
  balcony, but the new balcony edge protrudes farther than 2 m from the wall.
- Verify on the square: the point where a creature goes to hit the wall
  (currently pushed 0.6 m off the axis), and the animation swing.
- Everything else (creature roles, door, hunter, heart distance by height)
  unchanged.

## Constraints
- Unity 6000.3.10f1. Both sides identical.
- Door and fortress state decided by the host.
- Navmesh: agent radius 0.5, height 2; paths through the door, along all
  flights, through hall and balcony.
- Up to 4 additional light sources per object: large surfaces are split
  into parts.
- Mines do not place closer than 2 m from the wall and do not place upstairs.
- Commit and push — at the user's request.

## Who does what and in what order [M]
1. `Fortress` code and the mine ban, with tests (Devin; or Claude if the
   user assigns).
2. Draft tower, moving the posts, navmesh, checks (Claude).
3. **Checkpoint 1:** the user plays and reports shooting time, crampedness
   below, staircase and balcony. Tune one thing at a time.
4. Live two-player game, including shooting the partner's creatures.

## Done when
- From the balcony at the rails all creature spawn points visible; a shot at
  a creature there hits.
- In-game measured time from creature appearance to first wall hit; at the
  calculated 6-8 s or explained why not.
- The player walks from entrance to balcony and back, pushes at edges cause
  no falls; climb time measured.
- A creature walks the same path; from any spot of the staircase, hall and
  balcony reaches its target; the hunter does not dither.
- No damage through walls (including corners), floor and closed door.
- The door opens on E, breaks, restores in the morning.
- A creature at the wall and at the door visible through at least one slit
  (by rays).
- Side A spawn points visible from balcony B.
- EditMode and PlayMode pass, no console errors.
- Until the two-player game is verified live, write as much.

## At the implementer's discretion
What the draft is assembled from, exact number and placement of slits,
furniture arrangement within the layout, materials and temporary light,
object names, how `Fortress` defines the rectangles.

## Open risks
- Below 7.4 x 7.4 m with staircase and shields: may turn out cramped for combat.
- 6-8 s may still be too little for 5 creatures; then change distance or
  wave after play.
- At 100 m a creature on screen is about 7 x 14 pixels (at 1080p): without a
  scope the partner will struggle to hit.
- The plateau behind the tower: from the door to the edge of walkable ground
  about 8 m minus the buttress overhang.
