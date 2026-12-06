# "Fortress", stage 4: the film tower. Implementation plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.
>
> Implementer: Claude in this session (no subagents).

**Goal:** instead of `FortWest`, both sides have the tower from `WatchtowerFilm.fbx`, walkable by player and creatures, fortress rules working.

**Architecture:** the model is visuals only; walkability comes from own colliders in the `FilmTower` prefab; the scene is wired by existing `Fortress`, `FortDoor`, `HitZones`. Gameplay code unchanged.

**Tech Stack:** Unity 6000.3.10f1, URP, AI Navigation, Netcode for GameObjects, Unity Test Framework.

**Spec:** `docs/superpowers/specs/2026-12-04-film-tower-design.md`

## Global Constraints

- Unity **6000.3.10f1**; `Assets/Scripts` not to be changed.
- Coordinates local to the tower axis, +z toward the cliff. A: (0,0,-12) in `Level`; B: same prefab in `LevelB` (rotated 180 deg).
- Navmesh: agent r 0.5, h 2; a creature passage no narrower than 1.2 m by colliders.
- Player: `CharacterController` r 0.35, h 1.8, step 0.3.
- Fortress 300, door 200, heart x2. `Post`/`PostB` not recreated, no new `NetworkObject`s.
- Colliders on layer `Default`, hit zones — triggers on layer 2.
- No more than 4 additional light sources per object (Forward).
- Commit only own files by name. Do not push without the user's word.
- Scene builders live outside `Assets` (scratchpad); their results and tests go into the repo.

## Rulings during assembly

- Ruling: `Level` and `LevelB` navmeshes given 0.1 m accuracy (default 0.167): at it the 1.0-1.3 m passages between furniture and rails are walkable. Cost: slightly longer baking.
- Ruling: gate and front door are 0.2 m wider by colliders than visually: otherwise creatures cannot pass.
- Ruling: furniture boxes 0.2 m narrower than visible; the gallery armchair and the machine-gun shield are not solid (only the pedestal is): they cut off part of the gallery.

## Review Focus

1. A creature cannot reach a player behind furniture or at the gate: from any spot the player fits in, the creature must reach (2 m attack).
2. The player is pushed off the staircase or gallery: the rails must hold.
3. Shots through floor or staircase from below: the barrier must be double-sided.
4. The post hit zone intercepts the E key ray at the door: the door must answer outside and inside.
5. A mine inside the fortress or on the gallery: must not place.

## Numbers

| What | Value |
|---|---|
| Trunk walls | 10 faces (normals 0, 36, ... deg); inside apothem 4.25; outside 5.7 at y<1.2 and 5.1 above; height up to 18.0 |
| Doorway | face 180 deg, x +/-0.75, height 2.35 |
| Staircase | axis (0, -1.1), r 0.18...1.62, y(theta)=17.80+(240-theta)*4.6/360, theta from +z clockwise; from floor to y=18.0 (theta ~224 deg); handrail outside at 1.0 |
| Landing | from ramp end to the gate x -1.25...0.35, z -2.9...-1.2, top 18.0 |
| Cabin and gallery floor | top 18.2, circle r 8.8, except rectangle x +/-2.0, z -2.8...0.8 |
| Opening rails | along the rectangle edge; gate at the back x -1.25...0.35; landing handrails at x -1.3 and 0.4 |
| Cabin walls | ring r 5.9...6.15, y 18.2...21.6; openings 180 deg (x +/-0.71) and 330 deg (1.44 m); windows +/-60 deg: open y 19.0...21.4 |
| Gallery rails | r 8.65...8.75, bar y 19.15...19.3 and posts (a ray passes under the bar) |
| Door | `Post/Door` (0,0,-5.1); hinge x -0.7, leaf 1.4x2.3; open: -90 deg turn |
| Heart | `Post/Heart` (0,0,3.9), shields 2x0.6; `HeartApproach` (0,0,2.8) |
| `Fortress` | `groundHalf` (4.35, 4.35); `upperHeight` 15; `upper` Rect(-8.9,-8.9,17.8,17.8) |
| Post hit zones | triggers on the outer faces (r 5.62...5.72, y 0...3), doorway excluded |
| Player spawn | A (-2.5, 0.1, 1.0) locally, B mirrored; faces the door |

---

### Task 1: Tower materials

**Files:** Create `Assets/Settings/Materials/Env/FilmTower/*.mat`, `Assets/Tests/EditMode/FilmTowerAssetsTests.cs`; Modify `Assets/Models/WatchtowerFilm.fbx.meta` (remap, no light from FBX).

**Interfaces:** Produces: every model renderer has a material from `Assets/Settings/Materials/Env/FilmTower/`.

- [ ] **Step 1:** tests `Tower_UsesProjectMaterials` (every `sharedMaterial` lies in the FilmTower folder), `Props_HaveTheirManifestTextures` (`_BaseMap` = diff from `Tex/props/wiring_manifest.json`), `Glass_IsTransparent` (`renderQueue >= 3000`).
- [ ] **Step 2:** run EditMode. Expected: three new tests FAIL.
- [ ] **Step 3:** builder: URP Lit materials per the journal palette (Concrete #C2B79F, MetalPaintDark #204A50, CheckerPlate #2C3B50, GalvPipe #A9BBC2, MilitaryPaint #697D3C, SheetMetal #668095, Glass #83D4EA a .24, armchair — warm wood), props — textures from the manifest; `ModelImporter.AddRemap`; `importLights=false`.
- [ ] **Step 4:** run EditMode. Expected: PASS.
- [ ] **Step 5:** commit materials, model `.meta` and the test.

### Task 2: Tower scene tests (red first)

**Files:** Create `Assets/Tests/PlayMode/FilmTowerPlayTests.cs`.

**Interfaces:** Consumes: objects `Post`, `PostB`, `PlayerSpawnA`, `Spawn0..3`, `CreatureSpawnB0..3`; components `Fortress`, `FortDoor`. Produces: criteria for tasks 3-4.

- [ ] **Step 1:** tests (scene `Slice`, launch `Solo()` as in `SliceSmokeTest`):
  `Creature_CanWalkFromSpawnsToTheGalleryAndTheHeart` (A, B: door broken, `PathComplete` to (0,18.2,7.4) and `HeartApproach`);
  `ClosedDoor_KeepsCreaturesOut`;
  `Player_CanClimbFromSpawnToTheGallery` (walks `CharacterController` through path corners; end y >= 18.0);
  `Rails_KeepThePlayerIn` (12 gallery angles and 6 staircase heights, 3 m outward push, height drops no more than 0.4);
  `Gallery_SeesEveryCreatureSpawn` (A, B);
  `Inside_IsTheTower_NotTheYard`;
  `Walls_And_Floors_StopRaysFromBothSides`;
  `Door_AnswersTheUseRay_FromOutsideAndInside` (first hit of a 3 m ray belongs to `FortDoor`);
  `EveryStandableSpot_IsWithinCreatureReach` (grid over first floor, cabin, gallery).
- [ ] **Step 2:** run PlayMode on the current scene. Expected: the new gallery and door tests FAIL (`FortWest` has no 18.2 gallery); old PASS.

### Task 3: `FilmTower` prefab

**Files:** Create `Assets/Prefabs/Env/FilmTower.prefab`, `Assets/Prefabs/Env/Meshes/FilmTower_Meshes.asset`.

**Interfaces:** Consumes: Task 1 materials. Produces: prefab with children `Model`, `Colliders`, `HeartVisual`, `Lights`; root = post axis.

- [ ] **Step 1:** builder per the Numbers section: walls, slabs, closed spiral staircase ribbon and handrail (meshes with thickness), rails, large furniture (boxes to size), heart shields from `FortWest`, light; in `Model` hide `WT_EntDoor`, cabin leaves rotated open.
- [ ] **Step 2:** out-of-scene check: temporary navmesh — path from ground to gallery `PathComplete`.
- [ ] **Step 3:** commit prefab and meshes.

### Task 4: Wire into `Slice`

**Files:** Modify `Assets/Scenes/Slice.unity`, `Assets/Scenes/Slice/NavMesh-Slice.asset`, `Assets/Scenes/Slice/NavMesh-SliceB.asset`.

**Interfaces:** Consumes: `FilmTower.prefab`; serialized fields of `Fortress` (`door`, `heart`, `heartApproach`, `groundHalf`, `upperHeight`, `upper`) and `FortDoor` (`leaf`, `openLocalPosition`, `openLocalEuler`, `obstacle`, `doorwayCenter`, `doorwaySize`, `outsidePoint`).

- [ ] **Step 1:** builder: `FortWest` -> `FilmTower` in both levels; reposition door, heart, zones, `DamageFlash`, player spawns, `PostLight`; re-bake both navmeshes; save.
- [ ] **Step 2:** run EditMode and PlayMode. Expected: all PASS.
- [ ] **Step 3:** commit scene and navmeshes.

### Task 5: Playtest verification

- [ ] **Step 1:** in Play: a creature wave breaks the door, climbs and hits the player on the gallery; screenshots from the gallery, inside the cabin, outside.
- [ ] **Step 2:** FPS: same viewpoints as before the replacement (the "before" measurement taken before Task 3).
- [ ] **Step 3:** the whole test suite twice; console error-free; report in the journal, commit fixes.

## Outcome (2026-12-04)

All five tasks complete. EditMode 124/124, PlayMode 37/37 twice.

- Siege in game (5 creatures, door integrity lowered to 12): door broken at
  second 17, first creature upstairs at 36, three hitting the player on the
  gallery, one the heart, one the wall.
- Path from spawn to the gallery front edge 45 m (about 9 s at a run, calculated).
- FPS in editor, "before -> after": rear 221 -> 212, from the cliff 274 -> 254,
  other side 242 -> 233.
- Ruling: cabin and shaft lights dimmed, foliage inside the trunk disabled.
- Ruling: the camera pause test compares only the hit pitch (a real mouse
  turned the view during the run).
- Ruling: tower tests unload the scene behind them: a leftover game
  froze time and subsequent tests hung.
- Final review: own, no separate reviewer.
- Untested: two-player game, shooting from the gallery by the player's own hands.

## Addendum: defects after the user's playtest (2026-12-04)

- The model export lost furniture meshes (`PI_*` placeholders), rear door
  handles and five textures. Devin's scripts fixed (with user permission), model
  re-exported: 345 interior meshes, 701k -> 1.08M triangles.
- `Material` and `material` shared one material file; separated, test added.
- The street was visible around the entrance door: `DoorTrim` in the prefab,
  `Entrance_HasNoSeeThroughGaps` test.
- Ruling: only large furniture is solid; chairs, stools, jerrycans, tool chest,
  armchair, coffee table, stove and small items are walk-through.
- Camera shake no longer depends on keyboard presence.
- Windowless Unity runs (`--batchmode`): EditMode 125/125, PlayMode 39/39
  twice; siege with the player in the cabin: door at second 17, creature upstairs at 36.
- Not measured: FPS after the heavier model (measurement meaningless without a window).

## Addendum: user screenshot review, second round (2026-12-06)

- The export lost the position of ten roof parts (the dish lay as a ring on the
  trunk floor) and produced 60+ pieces with flipped faces (door, frame, peephole,
  canopy, rails at the staircase top, rear door plinths, machine-gun pedestal).
  Script `ft23_export2.py` fixed (tags `[fix 2026-12-04b...f]`), model
  re-exported; all 1077 parts verified in Blender.
- Tests: `Tower_HasNoInsideOutPieces`, `RoofKit_IsOnTheRoof`,
  `Shadows_AreSoftAndCascaded`, `StairTop_PlayerStandsOnSomethingVisible`.
- My defects: entrance slopes as a single sloped prism plus planks in the gaps
  by the door; visible decking at the staircase top (the player stood over a
  void); warm lamp at the heart instead of the turquoise one by the wall;
  bulbs less white.
- Settings: shadows in two cascades, soft enabled (in-game frames not measured).
- Ruling: 5 cm tolerance at the ramp outer edge in the support test; bolts and
  lenses under 500 cc excluded from the inside-out test.
- Not done by agreement: heart shields (draft boxes) and weapons.
