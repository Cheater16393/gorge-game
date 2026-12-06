# "Fortress", stage 4: the film tower instead of the fortress

Date: 2026-12-04. Status: **approved by the user (2026-12-04, "yes, we install it")**.
Replaces the draft West tower from `2026-11-29-west-tower-design.md`
(the prefab remains in git history).

Tags: **[U]** decided or approved by the user; **[M]** my decision, open to correction.

## Why

**[U]** Devin made the tower model after the film (`Assets/Models/WatchtowerFilm.fbx`);
it stands **instead of** the `FortWest` fortress.

## Approved decisions [U]

1. The model is visuals only. Everything the player and creatures lean on (walls,
   floors, the climb) — our own invisible colliders.
2. The staircase stays spiral. The former "straight" requirement came from the
   rooms, and here the rooms are in the round cabin, the staircase in the trunk.
3. The fortress heart is on the first floor. The door faces the forest.
4. The towers are identical on both sides.
5. No firing slits for now: the user's playtest comes first. From the gallery
   the ground within about 4 m of the trunk is not visible.

## Approaches

| Option | What it gives and what it costs | Verdict |
|---|---|---|
| Own simple colliders, model is visuals | exact walkability, creatures climb; the invisible boundary may diverge from the visuals by centimetres | **chosen** |
| Colliders from the model meshes | less placement; measurements show an r=0.5 agent does not climb the steps, physics heavier | rejected |

## Model measurements (2026-12-04, Unity coordinates, +z toward the gorge)

| What | Value |
|---|---|
| Size | 18.4 x 31.9 m, 701k triangles, 269 renderers, 48 materials |
| Trunk | 12-gon, outside r 4.9-5.2 (at y=4), inside about 4.25 |
| Entrance | on the -z side, door `WT_EntDoor` x +/-0.7, y up to 2.28, z about -5.1 |
| Spiral staircase | axis x 0, z -1.1; step radius 1.62; 4.6 m per turn |
| Cabin and gallery floor | 18.2 |
| Cabin | circle r 5.9; doors `WT_DoorL/R` at the back, `WT_DoorFL/FR` front-left |
| Gallery | circle r 8.8 |

## Non-goals
Firing slits; creatures climbing cliffs and walls; partner assistance (aiming,
ammo handoff); furniture interactions; model re-export; model optimization
until FPS demands it.

## Anti-goals
- A creature stuck on the staircase, in the doors or behind furniture, attacking nothing.
- Damage through a wall, floor or closed door.
- The player gets stuck, falls through, falls off the staircase or gallery, ends up trapped.
- A mine placed inside the fortress or on the gallery.

## Constraints
- Unity 6000.3.10f1. Navmesh: agent radius 0.5, height 2.
- `Post` and `PostB` are not recreated (their `GlobalObjectIdHash` must not change).
- Door state is decided by the host (as now, `FortDoor`).
- Fortress rules unchanged: integrity, door on E, breaking in,
  morning repair, double damage to the heart, creature roles.

## Done when
- The player with the real `CharacterController` walks from spawn to the gallery
  and back; does not fall through at the rails.
- A creature walks the same path on navmesh: door, staircase, cabin, gallery.
- The door opens, breaks, repairs.
- No damage through walls and the closed door.
- All creature spawn points of own side visible from the gallery; from gallery B —
  side A's.
- EditMode and PlayMode pass, no console errors.
- FPS measured and recorded.
- Two-player live play untested — state it as such.

## At the implementer's discretion [M]
Tower position within the plateau, what the colliders are built from, which
furniture is solid, lighting, materials, object names.

## Open risks
- 701k triangles per tower, two towers: FPS drop possible.
- `Fortress.IsInside` knows only rectangles. Measurements say squares should
  suffice; if not — a code fix (Devin's zone).
- Passages between furniture are 0.8 m in places, while creatures need 1 m.
