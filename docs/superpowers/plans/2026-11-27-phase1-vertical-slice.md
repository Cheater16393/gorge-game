# Phase 1 — Соло-вертикальный срез: Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Одна сторона ущелья, один полный цикл день/ночь: подготовка (припасы, мины) → ночная волна тварей → утро или смерть.

**Architecture:** Чистые C#-системы по asmdef-ам, события вместо прямых ссылок (netcode-ready seam). Сцены и префабы собирает второй агент по serialized-полям, которые код уже объявил.

**Tech Stack:** Unity 6000.3.10f1, URP, Input System, Test Framework (EditMode). Netcode пакеты пока НЕ ставим — только seam под них.

**Spec:** `docs/superpowers/specs/2026-11-27-gorge-design.md`

## Владельцы

- **[DEVIN]** — весь C#-код, тесты, git-инфра, headless-проверки (`unity test`).
- **[CLAUDE]** — всё, что делается руками в редакторе: сцены, префабы,
  навмеш, свет, Input Actions, сборка префабов на готовых скриптах.
- Правило: никто не трогает файлы другого. Сток — только git.

## Global Constraints

- Версия редактора строго `6000.3.10f1` (ProjectVersion.txt не менять).
- **Нет статических полей с состоянием игрока или мира** — только через
  интерфейсы и события (netcode-ready).
- Одна жизнь: никакого respawn/revive API даже в коде.
- Соло: симулируется одна сторона; никаких ссылок на «второго игрока».
- Тесты — EditMode (`unity test -testPlatform EditMode` обязан проходить
  после каждой задачи [DEVIN]).

## Review Focus

- Существо недостижимо (застряло/упало с карты) → волна не «cleared», ночь
  вечная. Ожидание: failsafe-таймаут волны (Task 4).
- Игрок умер и волна ещё идёт → GameOver один раз, симуляция останавливается,
  никакого второго GameOver (Task 1, 5).
- Патроны 0 и припасы кончились → мягкий лок. Ожидание: оружие ближнего боя /
  минимальный скудный реслой припасов на день (Task 3, пин в TestDayStartRestock).
- Мина ставится вплотную к посту или в воздух → валидация места (Task 6).
- Смерть существа в момент конца волны → события не теряются, счётчик
  сходится (Task 4).

## Файловая карта

```
Assets/                  (реальная структура, утверждена 2026-11-27)
  Scripts/
    Core/GameLoop.cs, GameEvents.cs, IClock.cs, GamePhase.cs,
        GameLoopRunner.cs (UnityClock + runner)        [DEVIN ✓]
    Combat/IDamageable.cs, Health.cs, HitscanWeapon.cs,
         HealthBehaviour.cs, WeaponShooter.cs          [DEVIN ✓]
    Creatures/Creature.cs, WaveDirector.cs, WaveDef.cs,
              WaveEntry.cs, Targeting.cs, WaveRunner.cs [DEVIN ✓]
    Traps/Trap.cs, TrapCore.cs, TrapPlacer.cs,
        SupplyPickup.cs, SupplyPile.cs                 [DEVIN ✓]
    Base/PostObjective.cs                              [DEVIN ✓]
    Player/FirstPersonController.cs, PlayerInteractor.cs [DEVIN ✓]
  Tests/EditMode/ (asmdef Gorge.Tests.EditMode)        [DEVIN ✓]
  Scenes/Slice.unity                                   [CLAUDE]
  Prefabs/Creature.prefab, TrapMine.prefab,
          SupplyCrate.prefab, Post.prefab, PlayerRig.prefab [CLAUDE]
  Settings/InputActions.inputactions, URP volumes      [CLAUDE]
```

> Tasks 1–6 перенесены и зелёные: `unity test --mode EditMode` = 30/30
> (коммит 07e87ce). Урок переноса: Unity собирает под C# 9 — нельзя
> file-scoped namespace и ImplicitUsings, весь код — `namespace X { }`
> и явные `using`.

### Task 0: Сетап проекта [CLAUDE — готово 2026-11-27]

- [x] Проект на 6000.3.10f1, URP, пакеты: Input System, AI Navigation
      (NavMesh), Test Framework.
- [x] git init + Unity .gitignore + LFS (бинарные ассеты; из `*.asset` только
      `LightingData` и `TerrainData`, остальные — текст + UnityYAMLMerge);
      GitHub private remote.
- [x] Папки по файловой карте; asmdef `Gorge.Core/Combat/Creatures/Traps/
      Base/Player` и `Gorge.Tests.EditMode` (refs на нужные asmdef + nunit).
- [x] Проверка: `unity test <проект> --mode EditMode` зелёный (2/2 проверочных
      теста настроек); пуш в main.

### Task 1: GameLoop + события [DEVIN]

**Files:**
- Create: `Assets/Scripts/Core/GameLoop.cs`, `GameEvents.cs`, `IClock.cs`
- Test: `Assets/Tests/EditMode/GameLoopTests.cs`

**Interfaces:**
- Produces: `enum GamePhase { Prep, Night, DayEnd, GameOver }`;
  `class GameEvents { event Action<GamePhase> PhaseChanged; event Action PlayerDied; event Action PostDestroyed; }`;
  `interface IClock { float Now { get; } }`;
  `class GameLoop(GameEvents events, IClock clock, float prepSeconds)`;
  `void Tick()`, `void NotifyPlayerDied()`, `void NotifyWaveCleared()`, `void NotifyPostDestroyed()`, `GamePhase Phase { get; }`.
- Consumes: ничего.

- [ ] **Step 1: Write failing tests**

```csharp
// GameLoopTests.cs
TestPrepToNight_WhenTimerExpires()      // Tick до prepSeconds → PhaseChanged(Night)
TestNightToDayEnd_WhenWaveCleared()     // NotifyWaveCleared → DayEnd
TestPlayerDeath_ToGameOver_Once()       // NotifyPlayerDied → GameOver; повторный вызов не шлёт второй event
TestPostDestroyed_ToGameOver()
TestNextDay_PrepStartsAgain()           // DayEnd → BeginNextDay() → Prep, день++
```

- [ ] **Step 2:** `unity test -testPlatform EditMode --filter GameLoopTests` → FAIL (нет типов).
- [ ] **Step 3:** Реализовать GameLoop чистым C# (MonoBehaviour-обёртка `GameLoopRunner` в той же папке, вызывает Tick из Update через `UnityClock : IClock`).
- [ ] **Step 4:** тесты зелёные.
- [ ] **Step 5:** Commit `feat(core): day/night game loop with event bus`.

### Task 2: Урон и здоровье [DEVIN]

**Files:**
- Create: `Assets/Scripts/Combat/IDamageable.cs`, `Health.cs`, `HitscanWeapon.cs`
- Test: `Assets/Tests/EditMode/HealthTests.cs`

**Interfaces:**
- Produces: `interface IDamageable { void Damage(float amount); bool Dead { get; } }`;
  `class Health : IDamageable { Health(float max); float Current; event Action Died; }`;
  `class HitscanWeapon { HitscanWeapon(float damage, int magazine); int Ammo; bool TryFire(); }` — рейкаст делает MonoBehaviour `WeaponShooter` (он же Consume: `IDamageable`).
- Consumes: `GameEvents` (смерть игрока → `events.PlayerDied`).

- [ ] **Step 1:** тесты: `Damage_ReducesCurrent`, `Damage_AtZero_FiresDied_Once`, `TryFire_WithoutAmmo_ReturnsFalse`, `Reload_ClampsToMagazine`.
- [ ] **Step 2-5:** красный → зелёный → `feat(combat): health, damage, hitscan weapon`.

### Task 3: Стрельба в мире + припасы [DEVIN]

**Files:**
- Create: `Assets/Scripts/Combat/WeaponShooter.cs` (MonoBehaviour: Camera+Input → raycast → `IDamageable.Damage`),
  `Assets/Scripts/Traps/SupplyPickup.cs`
- Test: `Assets/Tests/EditMode/SupplyTests.cs`

**Interfaces:**
- Produces: `class SupplyPile { SupplyPile(int ammoPerDay); int Take(); void Restock(int day); }`;
  `SupplyPickup : MonoBehaviour` с serialized `int ammoAmount`.
- Consumes: Task 1 (`GameLoop` — ресток на `Prep`), Task 2 (`HitscanWeapon.Ammo`).

- [ ] **Step 1:** `TestDayStartRestock_AmmoGrant`, `TestTake_RespectsPile`.
- [ ] **Step 2-5:** красный → зелёный → `feat(combat): weapon shooter, supply restock`.
- [ ] Пин из Review Focus: в `TestDayStartRestock_AmmoGrant` проверить, что ресток даёт >0 патронов — защита от soft-lock.

### Task 4: Существа и волна [DEVIN]

**Files:**
- Create: `Assets/Scripts/Creatures/Creature.cs` (MonoBehaviour: NavMeshAgent → цель),
  `WaveDef.cs` (ScriptableObject: `entries[] {count, interval}`),
  `WaveDirector.cs` (чистый C#: расписание спавна, cleared-состояние, failsafe-таймаут)
- Test: `Assets/Tests/EditMode/WaveDirectorTests.cs`

**Interfaces:**
- Produces: `class WaveDirector { WaveDirector(WaveDef def, float failsafeSeconds); bool SpawnDue(float now); bool Cleared { get; } void NotifySpawned(); void NotifyCreatureDied(); }`;
  `Creature : MonoBehaviour { void Init(IDamageable target); }` — цель: Post или Player, ближайшая.
- Consumes: Task 1 (`GameLoop.NotifyWaveCleared`, `Tick`), Task 2 (`IDamageable`, `Health`).

- [ ] **Step 1:** тесты: `SpawnDue_RespectsInterval`, `Cleared_WhenAllSpawnedAndDead`, `Failsafe_MarksCleared_AfterTimeout` (вот её failsafe), `NotifyCreatureDied_CountsDown`.
- [ ] **Step 2-5:** красный → зелёный → `feat(creatures): wave director + creature brain`.
- [ ] Движение/NavMesh — проверка в редакторе (Task 7), логика выбора цели — юнит: ближайший из [Post, Player].

### Task 5: Пост и провал [DEVIN]

**Files:**
- Create: `Assets/Scripts/Base/PostObjective.cs`
- Test: `Assets/Tests/EditMode/PostObjectiveTests.cs`

**Interfaces:**
- Produces: `PostObjective : MonoBehaviour, IDamageable { float Integrity; event Action Destroyed; }` — смерть поста → `GameEvents.PostDestroyed` → GameOver (Task 1).
- Consumes: Task 1, 2.

- [ ] **Step 1:** `Damage_ReducesIntegrity`, `Integrity_Zero_RaisesDestroyed_Once`, `GameOver_NotDoubleFired_WithPlayerDeath`.
- [ ] **Step 2-5:** → `feat(base): post objective with integrity`.

### Task 6: Мины и установка [DEVIN]

**Files:**
- Create: `Assets/Scripts/Traps/Trap.cs`, `Assets/Scripts/Player/PlayerInteractor.cs`
- Test: `Assets/Tests/EditMode/TrapTests.cs`

**Interfaces:**
- Produces: `class Trap : MonoBehaviour { void Arm(); }` (триггер → `IDamageable.Damage` по области);
  `class TrapPlacer { bool TryPlace(Vector3 pos, Vector3 postPos, float minPostDist); }` — валидация: не в воздухе (raycast вниз), не ближе minPostDist к посту.
- Consumes: Task 2 (`IDamageable`), Task 3 (`SupplyPickup` — интерактор также подбирает).

- [ ] **Step 1:** `TryPlace_TooCloseToPost_Fails`, `TryPlace_OnGround_Succeeds`, `Arm_ThenTrigger_DamagesOnce`.
- [ ] **Step 2-5:** → `feat(traps): placeable mines + interactor`.

### Task 7: Сцена и префабы [CLAUDE]

- [x] `Slice.unity`: одна сторона — вышка+пост, край пропасти, спавн-зоны тварей,
  NavMesh запечён по игровой зоне, туман/свет (URP volume: туман к пропасти).
- [x] `InputActions.inputactions`: Move/Look/Fire/Interact/PlaceTrap.
- [x] Префабы по файловой карте: Creature (NavMeshAgent + Creature + Health),
  TrapMine (Trap + trigger), SupplyCrate (SupplyPickup), Post (PostObjective),
  PlayerRig (CharacterController + FirstPersonController + PlayerInteractor +
  WeaponShooter + Health→GameEvents).
- [x] Проверка руками: Play → день, минута подготовки → ночь, волна идёт,
  пост теряет HP, смерть игрока → GameOver. Запись в журнал Obsidian.
  (2026-11-27: пользователь поиграл на 1x и ответил «всё ок»; отдельные пункты
  не перечислял. Смерть игрока → GameOver проверена и PlayMode-тестом.)

### Task 8: Интеграция и смоук-тест [DEVIN]

- [x] PlayMode-тест `NightSmokeTest`: поднять сцену, форснуть `Night`,
  прогнать спавн 3 тварей → `Cleared`, фаза → `DayEnd`.
  (реализовано как `Slice_FullNight_Spawns_Clears_And_Rolls_Day` —
  x20 время, реальная ночь, 5 тварей, отбитие → DayEnd → Prep дня 2;
  прогнан в редакторе 3/3 без флаки)
- [x] `unity test` (EditMode + PlayMode) весь зелёный; `unity command` скриншот
  из открытого редактора — глазами проверить сцену.
  (31/31 + 3/3; скриншот-глазами заменил ручной прогон пользователя — «всё ок»)
- [x] Обновить `разработка игр/Главная.md`: статус фазы 1, уроки.
- [x] Commit + push; тег `slice-v0.1`.

### Task 9: HUD-минимум [CLAUDE]

- [x] Текст-элементы: фаза дня, HP поста, патроны, HP игрока; привязка к
  `GameEvents`/`Health`/`HitscanWeapon` через маленький `HudBinder` (скрипт
  от [DEVIN] по запросу, если нужен — 20 строк).
- [x] Экран GameOver: «Забег окончен» + рестарт сцены.

## Self-review notes

- Покрытие спеки: день/ночь ✔, стрельба ✔, мины/ловушки ✔, одна тварь ✔,
  пост+HP ✔, одна жизнь ✔, соло-сторона ✔. Прокачка/кооп/спуск — фазы 2-4,
  здесь нет мест им — верно.
- Стыки DEVIN→CLAUDE сведены к serialized-полям и именам компонентов —
  префабы собираются на готовых скриптах, конфликтов файлов нет.
