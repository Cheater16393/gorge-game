# "Gorge" (working title) — design document

Date: 2026-11-27. Status: approved (2026-11-27).

## Why

A game for two with a solo mode, inspired by the film "The Gorge" (2025).
Team: 2 developers + AI agents. The film's IP is not used:
own title, own heroes, own backstory of the gorge — we take only
the genre frame (two people at a chasm, creatures from the fog, the descent).

## Essence

Two operatives guard opposite sides of the gorge.
FPS with free movement within one's own side. The cycle:

- **Day** — scouting the territory, gathering supplies, mines, traps,
  turret repair, exchanging signals with the partner across the chasm.
- **Night** — defence: creature waves climb out of the fog up both
  walls. You shoot both at your own side up close and at the partner's
  wall across the chasm through the scope — covering each other.

One life per run: no respawning or reviving.

A campaign of ~7 day cycles with events between days and rising
difficulty. The finale — the descent into the gorge: a full chapter (~hour),
in co-op both players share one space for the first time; in solo — alone.
A genre shift: from defence to horror exploration.

## Goals

- Co-op for 2 players, host-client through Unity Relay by code.
- Solo mode: the same loop, the second side hidden by fog, no partner.
- Isolation of sides: no crossing until the finale; the partner is visible
  only across the chasm through the scope.
- Cross-cover: creatures on the partner's side are simulated,
  visible and killable by your shots — and vice versa.
- Communication mechanics in co-op: signals and signs as gameplay actions;
  a "connection level" unlocks synergy (target marking in the scope,
  joint shots, supply transfer over a cargo zipline).
- The descent finale as the second chapter and the game's climax.

## Non-goals (for now)

- Endless mode, PvP, more than two players.
- AI partner in solo (team decision — fog instead).
- Respawning, reviving, reanimation — one life, period.
- Dedicated servers, matchmaking.

## Anti-goals

- Nothing from the film's IP: neither title, nor names, nor plot one-to-one.
- Netcode before a working solo loop (but the architecture for it — from day one).
- Open world: the player's side is a compact fenced plot
  (tower, minefields, supply points).

## Constraints

- Unity 6.3 LTS, exact version **6000.3.10f1** (matching the partner's version).
- A two-person team; work volume — for a vertical slice first.

## Approaches (what was considered)

| Decision | Options | Chosen | Why |
|---|---|---|---|
| Viewpoint | scope-only / free FPS / top-down | free FPS | the film's fantasy; higher cost — accepted knowingly |
| Solo mode | AI partner / fog hides the second side | fog | an AI companion is the most expensive system; fog is free and atmospheric |
| Structure | campaign with descent / endless defence | campaign | the descent is the game's promise; endless can be added later |
| Shooting core | own wall only / other wall only / both | **both** | the full film fantasy: covering each other across the chasm |
| Death | night restart / one life per night / **one life per run** | one life | team decision; maximum stakes |
| Descent | 20-30 min episode / **full ~hour chapter** | full chapter | team decision; more expensive — a separate phase |
| Netcode | NGO + Relay / Mirror / Photon / dedicated | NGO + Relay | 2 players, no server, free tier suffices |

## Resolved parts of the "how"

- **Stack:** Unity 6000.3.10f1, URP, Netcode for GameObjects,
  Unity Relay/Lobby.
- **Development order:**
  1. Solo vertical slice: one side, one day/night cycle,
     shooting, traps/mines, one creature type.
  2. Netcode and co-op: second side, synchronization, cross-cover,
     signals.
  3. Campaign content: days, events, difficulty curve.
  4. The descent finale (a separate full chapter).
  5. Polish, sound, balance.
- **Architecture:** netcode-ready from day one — world state
  and events through layers that later wrap into
  NetworkBehaviour without rework; no logic tied to
  "one player".
- **Combat:** creatures climb both walls; the player shoots at his own
  side up close and at the partner's side across the chasm.
  Simulation of the other side — a mandatory part of the netcode, and
  it is what the slice verifies (in solo — only your own wall).
- **Death:** one life per run, no respawn. In solo death =
  end of run. In co-op — shared fate: anyone's fall = mission
  failure for both (agent's interpretation — to be confirmed). Escape
  valve if hardcore suffocates: restart from the current day's morning.
- **What we defend:** oneself and the post (HP on the tower/object); creature
  breakthroughs to the post reduce HP. *(Agent's decision.)*
- **Sides mirrored at start:** damage, armament, equipment
  and base identical. Asymmetry is born from upgrades: points
  are distributed evenly, the upgrade tree is shared, but each player
  spends his own points — one into weapons, another into the base.
  *(Team decision.)* Consequence under cross-cover:
  builds create interdependence — a "sniper" and an "engineer"
  strengthen each other.
- **The base persists between days:** damage, mines, repairs and upgrades
  accumulate through the campaign; saving between days. *(Agent's decision:
  otherwise repair and the day phase lose meaning.)*
- **"Connection level" — a bonus, not mandatory progress:** a pair
  that does not signal hits no wall; the bonuses accelerate.
  *(Agent's decision: mandatory communication is hostile to random
  pairs and has no solo analogue.)*
- **Zipline — cargo only:** supplies and equipment across
  the chasm; no people carried — the isolation rule stands.
  *(Agent's decision.)*
- **Events between days:** mostly narrative (radio, notes,
  findings) + rare scripted gameplay inserts (early
  wave, supply drop). *(Agent's decision.)*
- **Solo = a subset of co-op:** no second side or partner,
  waves come only to the player's side, the story — through radio,
  notes and findings. Optional: scripted "signals from the fog"
  (sounds, flashes) without simulating a partner.

## What is left to the builder

- Art style (recommendation: stylized realism on URP;
  photorealism is beyond reach).
- The concrete arsenal and bestiary (start: rifle, shotgun,
  2-3 creature types).
- Narrative: names, the gorge's backstory, note texts.
- Saves, settings, UI details.
- Exact number of days and difficulty curve — by feel from the slice.
- Sound and music — a late stage.

## Open risks

- Free FPS + netcode + simulation of the other side — the most expensive
  combination possible; the vertical slice will show the real scale.
- "One life" + a hours-long campaign — hardcore; if it
  suffocates, the first valve is restarting from the day's morning.
- The descent as a full chapter — a separate production block
  (own levels, melee, horror systems); do not start early.
- Solo depth without relationship mechanics — verify on the slice;
  fallback — "signals from the fog".
