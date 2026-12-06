# Environment and UI — design document

Date: 2026-11-28. Status: awaiting approval.

## Why

The slice plays, but the world is a gray box and the interface a draft. The phase:
turn the scene into a place that feels like a gorge — a chasm
with cold fog, two towers across the void, grim realism with
strong readable silhouettes — and give the interface the finished look
of a game rather than a debug layout.

## Goals

- Visual target: cold gray palette, low saturation,
  silhouette reads before details. The fog in the chasm — dense and
  alive. At night a creature must read against the rock within 0.2 s.
- The world stays playable without reworking logic: colliders,
  navmesh, spawn points, posts — untouched. We dress geometry
  around existing surfaces, not rebuild them.
- Interface: the timer is the largest element; one font;
  one accent colour (amber).

## Non-goals

- Creature animations, VFX, weather, time-of-day changes — later.
- Store-bought assets. Only self-made (Blender) + CC0.
- Final campaign polish — this is "vertical slice plus"
  quality, not release art.

## Anti-goals

- Rebuilding gameplay geometry -> re-baking navmesh and code
  edits. Forbidden: the navmesh is already baked and green.
- Semi-transparent textures under HUD text, skeuomorphic frames,
  eternally animated elements.

## Constraints

- Unity 6000.3.10f1, URP. NavMesh-Slice/SideB in LFS — not re-baked.
- All network/gameplay objects by coordinates: side
  x in [-30.5, 30.5], chasm edge at z ~ +15 (side A) / z ~ -30 (B),
  chasm ~45 m wide, bottom y = -42.
- Division of labour: Devin — Blender assets, UI graphics, code;
  Claude — assembly in the editor (materials, light, Canvas).

## Approaches

| Part | Options | Chosen | Why |
|---|---|---|---|
| World production | store / pure CC0 assembly / **self-made hero assets + CC0 filler** | hybrid | tower, chasm, cliffs are unique, store and CC0 cannot provide them consistently; trees/rocks/props — CC0 is faster and free |
| Chasm cliffs | one huge mesh / **modular cliff segments** | modular | reused on both sides, easier variation |
| UI graphics | drawn in the editor by Claude / **Devin renders in Blender** | Devin | the menu background is a render of the gorge itself: world and menu from one material |
| Damage vignette | solid red square / **edge gradient sprite** | edge | centre = crosshair, must not be invaded |
| Font | Liberation Sans / **Inter (OFL)** | Inter | clean grotesque, free |

## Resolved parts of the "how"

### World (Devin in Blender -> FBX into Assets/Models/)

1. **Chasm cliffs** — 3-4 modular rock wall segments
   (~15 m wide, ~45 m tall), rotation/mirroring gives variation.
   Texture: gray Poly Haven stone (CC0), snow/lichen subtle.
2. **Post tower** — concrete watchtower: support + railed platform,
   ~8 m. One model placed on both posts instead of the placeholder.
   The silhouette must read across the chasm — it is the reference
   point of "where the partner is".
3. **Plot props:** supply crate (instead of the cube), mine
   (disc with a readable red eye — a gameplay signal), sandbags/
   barrier along the edge, fence post, post lantern.
4. **Filler rocks and trees** — Poly Pizza/Poly Haven CC0,
   imported through Blender re-export for a unified scale.
5. Export: FBX — geometry only (Blender materials do not
   transfer to URP). Textures are placed separately in `Assets/Textures/`;
   URP materials and their assignment — part of Claude's assembly.
   Metric 1 unit = 1 m, pivot at the object base.

### World assembly (Claude in the editor)

- Dresses the geometry: cliffs under/around edges, the chasm gets
  a bottom and walls, towers onto posts, props at points.
- **Does not change** walkable surfaces and wall colliders — the navmesh
  stays valid, tests green.
- Light: cold directional (low sun), dense fog in the
  chasm already present (RenderSettings fog), post-processing: light
  bloom + cold grading curve. Night: dark, but creature silhouettes
  readable — post lanterns as landmarks.

### Interface (Devin: spec + graphics; Claude: Canvas assembly)

HUD layout (1920x1080 reference, margins >= 48px):

```
            [ Preparation · Night in 47s ]         <- 56pt, amber
                                              +----------+
                                              | Partner  |        <- 20pt, dimmed
                                              | HP 80    |           (co-op only)
                                              +----------+

 [ HP 100 ]  [ Post 300 ]                      [ 12/40 ] [ Mines 2 ]
   24pt gray                                    36pt white  20pt
```

- **Timer** — top-centre, the largest text, amber #E8A33D.
  Phase above it in a smaller size.
- **HP/post** — bottom-left, gray-white, no frames.
- **Ammo/mines** — bottom-right, white; "empty" = amber.
- **Partner panel** — top-right, dimmed; needs code:
  `HudBinder` will look for the NON-owned rig and take its HP
  (the HP netvar already replicates) — Devin's task.
- **Damage vignette** — PNG sprite of a red edge gradient,
  rendered procedurally (Devin), `flashObject` already ready.
- **Menu:** background — a gorge render from Blender (view along the chasm,
  fog, tower in the distance); centred three equal-width buttons
  "Solo / Host / Join", code in large type, status under the buttons.
- Font **Inter** (OFL) — file in the repo, TMP asset created by Claude.

## What is left to the builders

- Exact light/fog numbers — by live verification in Play.
- Rock/tree placement — Claude to taste within the palette.
- Solo/co-op fog density already in the scene (0.022/0.008) — untouched.
