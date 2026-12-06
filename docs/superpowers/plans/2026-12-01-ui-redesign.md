# UI Redesign Implementation Plan

> **For agentic workers:** implement task-by-task (executing-plans). Steps use `- [ ]` tracking.
> Spec: `docs/superpowers/specs/2026-12-01-ui-redesign.md` — read first.

## Context and key codebase facts

- `Assets/Scripts/Net/NetworkBootstrap.cs` — already has `Solo()`, `HostRelay()` (room code),
  `JoinRelay(code)`. Multiplayer is NOT built — reused.
- Right now the menu lives inside the game scene (menuPanel + menuCamera hidden after start).
  The rework: the menu moves into a separate MenuScene.
- Scenes: `Slice.unity` — the main game one. TextMesh Pro is in the project, Inter font — in `Assets/UI/Fonts`.
- TLOU style: frameless text buttons, uppercase, Inter Light, description line under the menu.
- The MenuScene staging (tower/forest/rain/light) is Claude's zone, AFTER the 3D session's
  world is ready. Until then we build the skeleton on a dark placeholder: all logic and
  flows work end-to-end.
- Tests: EditMode for pure logic (settings, stats). UI scenes — manual check + PlayMode smoke.

## File structure (new — all in Devin's zone)

```
Assets/Scripts/UI/Menu/
  GameSettings.cs        — settings data + JSON persistence (pure class, testable)
  SettingsApplier.cs     — applying settings to Unity (AudioListener, QualitySettings, Screen)
  ScreenManager.cs       — showing/hiding screen panels, one active
  MainMenuScreen.cs      — PLAY/MULTIPLAYER/SETTINGS/QUIT + descriptions
  MultiplayerScreen.cs   — create/join, room code (NetworkBootstrap wrapper)
  SettingsScreen.cs      — sliders/toggles -> GameSettings
  PauseScreen.cs         — in-game overlay (Esc)
  GameOverScreen.cs      — stats + restart/to-menu
  MenuLoader.cs          — scene transitions with fade
Assets/Scripts/Core/RunStats.cs  — kill/day counting (pure class, testable)
Assets/Tests/EditMode/GameSettingsTests.cs
Assets/Tests/EditMode/RunStatsTests.cs
```

## Task 1: GameSettings + persistence

Pure class without MonoBehaviour: volume(0..1), mouseSensitivity, fullscreen, shadowQuality(0/1).
`Load()`/`Save()` — JSON in Application.persistentDataPath/settings.json. Changed event.

- [ ] Test: Save->Load round-trip preserves all fields
- [ ] Test: Load without a file — defaults (volume 0.8, sensitivity 1.0, fullscreen true, shadows 1)
- [ ] GameSettings implementation; tests green
- [ ] SettingsApplier: volume->AudioListener.volume, screen->Screen.fullScreen, shadows->QualitySettings.shadows, sensitivity read by PlayerLook (find the sensitivity field in Player/)
- [ ] Commit

## Task 2: RunStats — day and kill counting

Pure class: CreaturesKilled, DaysSurvived. Subscribing to existing events:
creature death (Creature.Died/HealthBehaviour), day change (GameLoopRunner).
Look for existing events, do NOT create new ones without need.

- [ ] Test: NotifyCreatureDied increments, NotifyDayStarted increments days
- [ ] Implementation + wiring in WaveRunner/GameLoopRunner (minimal edit)
- [ ] Tests green, commit

## Task 3: ScreenManager + MenuScene skeleton

- [ ] ScreenManager: panels register, Show(name) hides the rest. Simple, no stack.
- [ ] New scene `Assets/Scenes/MenuScene.unity`: camera, canvas (uGUI), EventSystem,
  dark placeholder background. Add to Build Settings FIRST.
- [ ] MenuLoader: fade (full-screen Image alpha coroutine animation) + SceneManager.LoadScene async
- [ ] PlayMode smoke: MenuScene loads without console errors
- [ ] Commit

## Task 4: MainMenuScreen in TLOU style

- [ ] 4 uppercase text buttons (Inter Light): PLAY / MULTIPLAYER / SETTINGS / QUIT,
  quit detached at the column bottom. Under the column — a description line changing on hover:
  "Solo outing", "Duo: create or join a game", "Sound, mouse, screen", "Leave the gorge"
- [ ] Hover/selected — text brightness (colour 0.75->1.0), no frames or backgrounds
- [ ] PLAY -> NetworkBootstrap.Solo() + loading Slice through MenuLoader
- [ ] MULTIPLAYER -> ScreenManager.Show(Multiplayer), SETTINGS -> Settings, QUIT -> Application.Quit
- [ ] Manual check in the editor, commit

## Task 5: MultiplayerScreen

- [ ] Two text buttons: CREATE GAME / JOIN + code input field + status line
- [ ] Create -> HostRelay(): status "Creating room..." -> show the code large + "waiting for partner",
  start when the client entered (or a START button for a not-ready duo — decision: autostart
  on client entry, as now)
- [ ] Join -> JoinRelay(code) with non-empty code validation; errors go to the status line
- [ ] BACK button to the main menu
- [ ] Commit

## Task 6: SettingsScreen

- [ ] Sliders: volume, sensitivity; fullscreen toggle; shadow quality high/low choice
- [ ] Applied at once through SettingsApplier + autosave on change (debounce 0.5s)
- [ ] BACK. The same panel is reused from pause
- [ ] Commit

## Task 7: PauseScreen in game

- [ ] Esc in Slice: overlay over the game, the game does NOT stop (timeScale untouched — co-op)
- [ ] Resume / Settings / Quit to menu. Quit to menu — shutdown NetworkManager properly
  (also part of the old shutdown backlog), load MenuScene
- [ ] Shooting/movement blocked while open (cursor unlocked), clicks do not pass through the overlay
- [ ] Commit

## Task 8: GameOverScreen

- [ ] Replace/extend the current "Game over": outcome title + RunStats stats
  ("Days survived: N", "Creatures killed: M") + RESTART / TO MENU buttons
- [ ] Restart — reload Slice with the same network mode; To menu — shutdown + MenuScene
- [ ] Commit

## Task 9: MenuScene staging (Claude, after the 3D world is ready — a separate journal entry)

Tower at 3/4, forest, rain, overcast light, left third of the frame in shadow for the
menu column, warm firelight in the window. NOT part of this plan — recorded in the
journal as Claude's task when the user says the world is ready.

## Checks after each task

- EditMode: full run green (72+2 new)
- Manual check of the screen in the editor before committing
- Commit at the end of each task, own files only
