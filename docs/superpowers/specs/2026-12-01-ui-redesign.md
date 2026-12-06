# Complete UI rework — design doc

Date: 2026-12-01. Status: awaiting user approval.

## Scope

The ENTIRE UI is reworked. The compass is left alone — the user will later say what to finish in it.

**Style direction: The Last of Us Part I — main menu** (reference approved
by the user from video):

- Buttons are plain text WITHOUT frames: capital letters, small light grotesque (Inter Light),
  grayish-white; the active item is brighter. The frames from the first sketch are cancelled.
- The scene fills the WHOLE frame, the menu lies on its dark part: the scene is composed so
  that the left third is in deep shadow/dusk — the menu column goes over it.
- A small description line under the menu items explains the selected one.
- The single warm light source in a cold scene: for Gorge — a firelight in the fortress
  window against the overcast rain (a direct analogue of TLOU's sunset window).
- The scene's liveliness is barely noticeable: rain, swaying trees — breathing, not action.
- Style as a layer: the screen structure does not depend on it; the skin can be re-done
  without reworking the skeleton.

## Main menu — a living scene

Layout per the user's sketch: button column on the left, tower on the right.

- **A separate MenuScene** (not the gameplay one): the fortress at a ~3/4 angle, forest
  all around (trees from the 3D session assets), overcast weather, rain, cold gray light.
  Camera static or with a very slow drift. No gameplay logic in the scene —
  only staging: tower model, trees, rain (particle system), light, fog.
- **Buttons top to bottom on the left**: game title above them, "play", "multiplayer",
  "settings", "quit" detached at the bottom.
- Menu -> game transition: fade to black, load the game scene.

## Flows

- **Play** = solo. Launches the game at once: host mode without waiting for a partner
  (solo already works as host — same flow, just without a client).
- **Multiplayer** = duo. Simplest panel: "create game" / "join".
  Create — host + show own IP/waiting ("partner is connecting...", a start button
  or auto-start when the second enters). Join — an IP input field. No server
  lists, lobby chats, readiness — two players over direct IP.
- **Pause** (Esc in game): resume / settings / quit to menu. In co-op the game
  does NOT stop — pause is just an overlay (as in co-op games: the world lives on).
- **Game over**: outcome (victory/defeat already exists as an event), minimal
  statistics — days survived, creatures killed; buttons: restart / to menu.
- **Settings** minimal viable set: volume, mouse sensitivity,
  fullscreen/windowed, shadow quality (high/low). Saved to a settings file.

## HUD (a separate stage after the menu flow)

Finishing the combat HUD in the same style: health, ammo, fortress/door state
in segment ticks, phase timer, partner state. Compass — after the user's edits.
HUD details are specified when we get there — not part of this document.

## What is NOT included

Server browser, Steam lobby, avatars, inventory, store, achievements, tutorial,
localization, reconnect on disconnect.

## Technical boundaries

- MenuScene is pure staging, zero gameplay systems; it launches first at game start.
- Rain/weather live only in MenuScene — the game scene is not loaded with weather
  (a separate question for later, not in this document).
- The menu scene is Claude's zone by agreement; staging of light/rain/camera
  is done jointly or in his slot, screen logic is code (Devin's zone).
