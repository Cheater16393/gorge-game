# Gorge

Co-op wave-defense FPS for two players, inspired by the film *The Gorge* (2025).
Two watchtowers face each other across a fog-filled chasm. At night the creatures
come — pale, root-textured hollow men that swarm in masses, climb any vertical
surface and never stop. Hold the tower, hold the line.

## Status

Vertical slice in active development: menu flow, solo and co-op play, waves,
traps, pause/game-over chain are working end-to-end. Art pass in progress
(film-accurate brutalist tower, autumn forest, fog layers).

## Tech

- Unity 6000.3 (URP), Netcode for GameObjects, Unity Relay
- Gameplay logic in plain C# classes with NUnit EditMode coverage
  (`Assets/Tests`) — tactics, wave direction and economy are pure functions
  tested without a running engine
- Multi-agent development: gameplay code, scene/prefab integration and
  3D art are built in parallel by coordinated agents; `docs/superpowers`
  holds the specs and plans

## Creature behaviour

Movement and attack patterns are modeled on the film, not on zombie templates:
burst pacing (sprint — freeze — sprint, each creature off-beat), lateral
zigzag on approach, swarm cohesion, lunging grapples instead of stationary
hits, zero self-preservation. See `Assets/Scripts/Creatures/CreatureMotion.cs`
and the references breakdown in the design notes.

## Running the tests

```
Unity.exe -batchmode -projectPath <repo> -runTests -testPlatform EditMode \
  -testResults Logs/editmode-results.xml -logFile Logs/batch.log
```

## Layout

- `Assets/Scripts` — gameplay code (Combat, Creatures, Core, Net, Player, Traps, UI)
- `Assets/Tests` — EditMode and PlayMode suites
- `docs/superpowers` — design specs and implementation plans
- `Assets/Models` — tower, environment and prop art
