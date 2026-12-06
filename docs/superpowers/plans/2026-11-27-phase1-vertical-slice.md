# Phase 1 — Solo vertical slice: Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** One side of the gorge, one full day/night cycle: preparation (supplies, mines) -> night creature wave -> morning or death.

**Architecture:** Pure C# systems per asmdef, events instead of direct references (netcode-ready seam). Scenes and prefabs are assembled by the second agent from the serialized fields the code already declares.

**Tech Stack:** Unity 6000.3.10f1, URP, Input System, Test Framework (EditMode). Netcode packages NOT installed yet — only the seam for them.

**Spec:** `docs/superpowers/specs/2026-11-27-gorge-design.md`

## Owners

- **[DEVIN]** — all C# code, tests, git infra, headless checks (`unity test`).
- **[CLAUDE]** — everything done by hand in the editor: scenes, prefabs,
  navmesh, lighting, Input Actions, prefab assembly on finished scripts.
- Rule: nobody touches the other's files. The only channel is git.

## Global Constraints

- Editor version strictly `6000.3.10f1` (ProjectVersion.txt unchanged).
- **No static fields holding player or world state** — interfaces and
  events only (netcode-ready).
- One life: no respawn/revive API even in code.
- Solo: one side is simulated; no references to a "second player".
- Tests — EditMode (`unity test -testPlatform EditMode` must pass
  after every task [DEVIN]).

## Review Focus

- Creature unreachable (stuck/fell off the map) -> wave never "cleared", endless
  night. Expectation: wave failsafe timeout (Task 4).
- Player died while the wave still runs -> GameOver once, simulation stops,
  no second GameOver (Task 1, 5).
- Ammo 0 and supplies exhausted -> soft lock. Expectation: melee weapon /
  minimal scant supply restock per day (Task 3, pin in TestDayStartRestock).
- Mine placed flush against the post or in mid-air -> placement validation (Task 6).
- Creature death at the exact wave end -> events not lost, counter
  reconciles (Task 4).

## File map

```
Assets/                  (real structure, approved 2026-11-27)
  Scripts/
    Core/GameLoop.cs, GameEvents.cs, IClock.cs, GamePhase.cs,
        GameLoopRunner.cs (UnityClock + runner)        [DEVIN done]
    Combat/IDamageable.cs, Health.cs, HitscanWeapon.cs,
         HealthBehaviour.cs, WeaponShooter.cs          [DEVIN done]
    Creatures/Creature.cs, WaveDirector.cs, WaveDef.cs,
              WaveEntry.cs, Targeting.cs, WaveRunner.cs [DEVIN done]
    Traps/Trap.cs, TrapCore.cs, TrapPlacer.cs,
        SupplyPickup.cs, SupplyPile.cs                 [DEVIN done]
    Base/PostObjective.cs                              [DEVIN done]
    Player/FirstPersonController.cs, PlayerInteractor.cs [DEVIN done]
  Tests/EditMode/ (asmdef Gorge.Tests.EditMode)        [DEVIN done]
  Scenes/Slice.unity                                   [CLAUDE]
  Prefabs/Creature.prefab, TrapMine.prefab,
          SupplyCrate.prefab, Post.prefab, PlayerRig.prefab [CLAUDE]
  Settings/InputActions.inputactions, URP volumes      [CLAUDE]
```

> Tasks 1-6 carried over and green: `unity test --mode EditMode` = 30/30
> (commit 07e87ce). Carryover lesson: Unity builds for C# 9 — no
> file-scoped namespaces and no ImplicitUsings; all code is `namespace X { }`
> with explicit `using`.

### Task 0: Project setup [CLAUDE — done 2026-11-27]

- [x] Project on 6000.3.10f1, URP, packages: Input System, AI Navigation
      (NavMesh), Test Framework.
- [x] git init + Unity .gitignore + LFS (binary assets; of `*.asset` only
      `LightingData` and `TerrainData`, the rest — text + UnityYAMLMerge);
      GitHub private remote.
- [x] Folders per the file map; asmdefs `Gorge.Core/Combat/Creatures/Traps/
      Base/Player` and `Gorge.Tests.EditMode` (refs to needed asmdefs + nunit).
- [x] Check: `unity test <project> --mode EditMode` green (2/2 settings check
      tests); push to main.

### Task 1: GameLoop + events [DEVIN]

**Files:**
- Create: `Assets/Scripts/Core/GameLoop.cs`, `GameEvents.cs`, `IClock.cs`
- Test: `Assets/Tests/EditMode/GameLoopTests.cs`

**Interfaces:**
- Produces: `enum GamePhase { Prep, Night, DayEnd, GameOver }`;
  `class GameEvents { event Action<GamePhase> PhaseChanged; event Action PlayerDied; event Action PostDestroyed; }`;
  `interface IClock { float Now { get; } }`;
  `class GameLoop(GameEvents events, IClock clock, float prepSeconds)`;
  `void Tick()`, `void NotifyPlayerDied()`, `void NotifyWaveCleared()`, `void NotifyPostDestroyed()`, `GamePhase Phase { get; }`.
- Consumes: nothing.

- [ ] **Step 1: Write failing tests**

```csharp
// GameLoopTests.cs
TestPrepToNight_WhenTimerExpires()      // Tick to prepSeconds -> PhaseChanged(Night)
TestNightToDayEnd_WhenWaveCleared()     // NotifyWaveCleared -> DayEnd
TestPlayerDeath_ToGameOver_Once()       // NotifyPlayerDied -> GameOver; repeat call sends no second event
TestPostDestroyed_ToGameOver()
TestNextDay_PrepStartsAgain()           // DayEnd -> BeginNextDay() -> Prep, day++
```

- [ ] **Step 2:** `unity test -testPlatform EditMode --filter GameLoopTests` -> FAIL (no types).
- [ ] **Step 3:** Implement GameLoop as pure C# (MonoBehaviour wrapper `GameLoopRunner` in the same folder, calls Tick from Update via `UnityClock : IClock`).
- [ ] **Step 4:** tests green.
- [ ] **Step 5:** Commit `feat(core): day/night game loop with event bus`.

### Task 2: Damage and health [DEVIN]

**Files:**
- Create: `Assets/Scripts/Combat/IDamageable.cs`, `Health.cs`, `HitscanWeapon.cs`
- Test: `Assets/Tests/EditMode/HealthTests.cs`

**Interfaces:**
- Produces: `interface IDamageable { void Damage(float amount); bool Dead { get; } }`;
  `class Health : IDamageable { Health(float max); float Current; event Action Died; }`;
  `class HitscanWeapon { HitscanWeapon(float damage, int magazine); int Ammo; bool TryFire(); }` — the raycast is done by MonoBehaviour `WeaponShooter` (it is also the Consume of `IDamageable`).
- Consumes: `GameEvents` (player death -> `events.PlayerDied`).

- [ ] **Step 1:** tests: `Damage_ReducesCurrent`, `Damage_AtZero_FiresDied_Once`, `TryFire_WithoutAmmo_ReturnsFalse`, `Reload_ClampsToMagazine`.
- [ ] **Step 2-5:** red -> green -> `feat(combat): health, damage, hitscan weapon`.

### Task 3: Shooting in the world + supplies [DEVIN]

**Files:**
- Create: `Assets/Scripts/Combat/WeaponShooter.cs` (MonoBehaviour: Camera+Input -> raycast -> `IDamageable.Damage`),
  `Assets/Scripts/Traps/SupplyPickup.cs`
- Test: `Assets/Tests/EditMode/SupplyTests.cs`

**Interfaces:**
- Produces: `class SupplyPile { SupplyPile(int ammoPerDay); int Take(); void Restock(int day); }`;
  `SupplyPickup : MonoBehaviour` with serialized `int ammoAmount`.
- Consumes: Task 1 (`GameLoop` — restock on `Prep`), Task 2 (`HitscanWeapon.Ammo`).

- [ ] **Step 1:** `TestDayStartRestock_AmmoGrant`, `TestTake_RespectsPile`.
- [ ] **Step 2-5:** red -> green -> `feat(combat): weapon shooter, supply restock`.
- [ ] Pin from Review Focus: in `TestDayStartRestock_AmmoGrant` check the restock grants >0 ammo — soft-lock protection.

### Task 4: Creatures and the wave [DEVIN]

**Files:**
- Create: `Assets/Scripts/Creatures/Creature.cs` (MonoBehaviour: NavMeshAgent -> target),
  `WaveDef.cs` (ScriptableObject: `entries[] {count, interval}`),
  `WaveDirector.cs` (pure C#: spawn schedule, cleared state, failsafe timeout)
- Test: `Assets/Tests/EditMode/WaveDirectorTests.cs`

**Interfaces:**
- Produces: `class WaveDirector { WaveDirector(WaveDef def, float failsafeSeconds); bool SpawnDue(float now); bool Cleared { get; } void NotifySpawned(); void NotifyCreatureDied(); }`;
  `Creature : MonoBehaviour { void Init(IDamageable target); }` — target: Post or Player, nearest.
- Consumes: Task 1 (`GameLoop.NotifyWaveCleared`, `Tick`), Task 2 (`IDamageable`, `Health`).

- [ ] **Step 1:** tests: `SpawnDue_RespectsInterval`, `Cleared_WhenAllSpawnedAndDead`, `Failsafe_MarksCleared_AfterTimeout` (the failsafe itself), `NotifyCreatureDied_CountsDown`.
- [ ] **Step 2-5:** red -> green -> `feat(creatures): wave director + creature brain`.
- [ ] Movement/NavMesh — editor check (Task 7), target selection logic — unit: nearest of [Post, Player].

### Task 5: Post and failure [DEVIN]

**Files:**
- Create: `Assets/Scripts/Base/PostObjective.cs`
- Test: `Assets/Tests/EditMode/PostObjectiveTests.cs`

**Interfaces:**
- Produces: `PostObjective : MonoBehaviour, IDamageable { float Integrity; event Action Destroyed; }` — post death -> `GameEvents.PostDestroyed` -> GameOver (Task 1).
- Consumes: Task 1, 2.

- [ ] **Step 1:** `Damage_ReducesIntegrity`, `Integrity_Zero_RaisesDestroyed_Once`, `GameOver_NotDoubleFired_WithPlayerDeath`.
- [ ] **Step 2-5:** -> `feat(base): post objective with integrity`.

### Task 6: Mines and placement [DEVIN]

**Files:**
- Create: `Assets/Scripts/Traps/Trap.cs`, `Assets/Scripts/Player/PlayerInteractor.cs`
- Test: `Assets/Tests/EditMode/TrapTests.cs`

**Interfaces:**
- Produces: `class Trap : MonoBehaviour { void Arm(); }` (trigger -> `IDamageable.Damage` over an area);
  `class TrapPlacer { bool TryPlace(Vector3 pos, Vector3 postPos, float minPostDist); }` — validation: not in mid-air (downward raycast), not closer than minPostDist to the post.
- Consumes: Task 2 (`IDamageable`), Task 3 (`SupplyPickup` — the interactor also picks up).

- [ ] **Step 1:** `TryPlace_TooCloseToPost_Fails`, `TryPlace_OnGround_Succeeds`, `Arm_ThenTrigger_DamagesOnce`.
- [ ] **Step 2-5:** -> `feat(traps): placeable mines + interactor`.

### Task 7: Scene and prefabs [CLAUDE]

- [x] `Slice.unity`: one side — tower+post, chasm edge, creature spawn zones,
  NavMesh baked over the play area, fog/light (URP volume: fog toward the chasm).
- [x] `InputActions.inputactions`: Move/Look/Fire/Interact/PlaceTrap.
- [x] Prefabs per the file map: Creature (NavMeshAgent + Creature + Health),
  TrapMine (Trap + trigger), SupplyCrate (SupplyPickup), Post (PostObjective),
  PlayerRig (CharacterController + FirstPersonController + PlayerInteractor +
  WeaponShooter + Health->GameEvents).
- [x] Manual check: Play -> day, one minute of preparation -> night, wave runs,
  post loses HP, player death -> GameOver. Entry in the Obsidian journal.
  (2026-11-27: the user played at 1x and answered "all ok"; individual items
  not enumerated. Player death -> GameOver also verified by a PlayMode test.)

### Task 8: Integration and smoke test [DEVIN]

- [x] PlayMode test `NightSmokeTest`: raise the scene, force `Night`,
  run the spawn of 3 creatures -> `Cleared`, phase -> `DayEnd`.
  (implemented as `Slice_FullNight_Spawns_Clears_And_Rolls_Day` —
  x20 time, real night, 5 creatures, repelled -> DayEnd -> day 2 Prep;
  run in editor 3/3 without flakiness)
- [x] `unity test` (EditMode + PlayMode) all green; `unity command` screenshot
  from the open editor — verify the scene by eye.
  (31/31 + 3/3; the screenshot-by-eye was replaced by the user's manual run — "all ok")
- [x] Update the main project note: phase 1 status, lessons.
- [x] Commit + push; tag `slice-v0.1`.

### Task 9: HUD minimum [CLAUDE]

- [x] Text elements: day phase, post HP, ammo, player HP; binding to
  `GameEvents`/`Health`/`HitscanWeapon` through a small `HudBinder` (script
  from [DEVIN] on request if needed — 20 lines).
- [x] GameOver screen: "Run over" + scene restart.

## Self-review notes

- Spec coverage: day/night yes, shooting yes, mines/traps yes, one creature yes,
  post+HP yes, one life yes, solo side yes. Upgrades/coop/descent are phases 2-4,
  no place for them here — correct.
- DEVIN->CLAUDE joints reduced to serialized fields and component names —
  prefabs assemble on finished scripts, no file conflicts.
