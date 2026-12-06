# Environment and UI Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** replace the gray box with a gorge world (grim realism, strong
silhouettes, cold fog) and give the interface a finished look.

**Architecture:** Devin models hero assets in Blender (Python driven
through MCP, verification — preview renders read by eye), CC0 filler
from Poly Haven/Poly Pizza; UI graphics procedural (menu background —
a gorge render, vignette — PIL). Claude assembles the world
and the Canvas in the editor per spec. Gameplay geometry unchanged.

**Tech Stack:** Blender (bpy via MCP), FBX export, Unity
6000.3.10f1 URP, Pillow (vignette), Inter (OFL).

**Spec:** `docs/superpowers/specs/2026-11-28-environment-ui-design.md`

## Global Constraints

- Unity 6000.3.10f1, URP; FBX carries geometry only (materials
  assembled by Claude in URP); metric 1 unit = 1 m; pivot at base.
- DO NOT change gameplay surfaces, colliders, navmesh.
  Side x in [-30.5, 30.5], chasm edge z ~ +15(A) / z ~ -30(B),
  chasm ~45 m, bottom y = -42.
- Never commit Claude's files or the dynamic font cache;
  `git add` only with an explicit file list.
- C# 9, block-scoped namespaces. Editor closed for headless tests.

## Review Focus

- A cliff segment in the wrong scale breaks assembly: check —
  bounding box of each model against spec (cliff ~15x45 m,
  tower ~8 m, crate ~0.8 m) — Tasks 2-4, verification step.
- An FBX without applied transforms arrives in Unity rotated/
  skewed: check — after export read the bounding box from the
  FBX re-import in Blender, not from the scene — Task 6.
- Inter and Cyrillic: the file must contain Cyrillic glyphs —
  check after download (TTFont charset listing) — Task 7.
- Partner HP on the client: the HUD must read the NON-owned rig;
  the "both see their own HP" bug — check in code: the `!no.IsOwner`
  filter — Task 8.
- Night silhouette readability — not testable in code; live Play
  check by Claude — Task 10.

---

### Task 1: Blender up + CC0 textures downloaded

**Files:**
- Create: `Assets/Textures/` — rock, concrete, metal, snow PNG/JPG from Poly Haven (CC0)
- Create: `Assets/Models/` (empty structure)

- [ ] **Step 1: check Blender MCP** — `get_addon_status`; if Blender is not running — ask the user to open Blender.
- [ ] **Step 2: download textures** — Poly Haven: rock face, rough concrete, corroded metal, snow/ground — 2K, into `Assets/Textures/` with the CC0 license in the name or `LICENSES.md`.
- [ ] **Step 3: commit** — `git add Assets/Textures` + commit.

### Task 2: Cliff segments (3 variants)

**Files:**
- Create: `Assets/Models/CliffA/B/C.fbx`

**Interfaces:**
- Produces: segments ~15 m wide, ~45 m tall, pivot at the bottom — assembly (Task 9) repeats them along the chasm walls.

- [ ] **Step 1:** bpy — high-poly segment: subdivided cube -> noise displacement (several octaves) -> decimate ~20k tris -> apply transforms.
- [ ] **Step 2: eye verification** — preview render with a close-up and a far camera, MCP `look`: broken silhouette, not "flat wall with noise"; bounding box ~ spec.
- [ ] **Step 3:** variants B/C — different seed/silhouette rotation, same scale.
- [ ] **Step 4: FBX export** (mesh only, apply transforms) into `Assets/Models/`.

### Task 3: Post tower

**Files:**
- Create: `Assets/Models/Watchtower.fbx`

- [ ] **Step 1:** bpy — concrete tower ~8 m: support, platform, railing, staircase silhouette (non-playable, visual); the silhouette reads across the chasm.
- [ ] **Step 2: verification** — render from ~45 m (chasm width): the tower reads as a silhouette — `look`.
- [ ] **Step 3: FBX export.**

### Task 4: Props

**Files:**
- Create: `Assets/Models/SupplyCrate.fbx`, `Mine.fbx`, `SandbagBarrier.fbx`, `FencePost.fbx`, `Lantern.fbx`

- [ ] **Step 1:** crate 0.8 m (box + lid + rib), mine — ~0.25 m disc with a red "eye" (emissive channel — Claude's material), sandbag barrier ~1.2 m, post ~1 m, lantern.
- [ ] **Step 2: verification** — a lineup render of all props with a 1.8 m measuring figure — `look` for proportions.
- [ ] **Step 3: FBX export.**

### Task 5: CC0 filler

**Files:**
- Create: `Assets/Models/Rock*.fbx`, `Tree*.fbx`

- [ ] **Step 1:** import 3-4 rocks and 2-3 trees (Poly Haven/Poly Pizza) through blender MCP `import_asset`; re-export FBX in a unified scale (tree 6-10 m — coniferous, for the cold palette).
- [ ] **Step 2: commit Tasks 2-5** — explicit `git add Assets/Models Assets/Textures`.

### Task 6: Export verification of the whole set

- [ ] **Step 1:** fresh Blender scene, re-import all FBX — bounding box and orientation match spec (this is what Unity will see).
- [ ] **Step 2:** lineup render — `look`; if a model is rotated/scaled wrong — fix the export, repeat.

### Task 7: UI graphics

**Files:**
- Create: `Assets/UI/MenuBackground.png` (1920x1080), `DamageVignette.png`, `Fonts/Inter*.ttf` + OFL license

- [ ] **Step 1:** assemble the "vista" in Blender: cliffs + tower along the chasm + fog (volume or mist pass) -> render 1920x1080 — `look`: the menu reads, centre free for buttons.
- [ ] **Step 2:** vignette — PIL: edge red gradient (transparent centre >= 60% of area), 1024x1024 PNG.
- [ ] **Step 3:** Inter (OFL, Cyrillic check in charset) into `Assets/UI/Fonts/` + `OFL.txt`.
- [ ] **Step 4: commit** — explicit `git add Assets/UI`.

### Task 8: Code — partner panel + UI spec

**Files:**
- Modify: `Assets/Scripts/UI/HudBinder.cs` (ResolveLocalRig + partner fields)

**Interfaces:**
- Produces: `[SerializeField] TMP_Text partnerHpText` — Claude binds in the Canvas (Task 10).

- [ ] **Step 1:** `ResolveLocalRig` extended: find the rig with `IsPlayerObject && !IsOwner` -> its `HealthBehaviour` -> `partnerHpText.text = $"Partner HP {hp:0}"`; in solo text empty/hidden (panel hidden without a rig).
- [ ] **Step 2: verification** — headless EditMode+PlayMode green (logic unbroken); live check in co-op — Claude.
- [ ] **Step 3:** UI spec for Claude in the journal: exact sizes/colours/positions from the design doc (timer 56pt amber #E8A33D top-centre; HP/post 24pt bottom-left; ammo 36pt bottom-right; partner 20pt top-right; menu buttons equal width centred).
- [ ] **Step 4: commit** — HudBinder + plan/spec.

### Task 9: Claude — world assembly (journal task)

- [ ] Cliffs along the chasm walls and the bottom; towers onto posts; props at points; rocks/trees at plot edges; URP materials from `Assets/Textures`; cold low light + bloom; check: navmesh not re-baked, PlayMode 3/3.

### Task 10: Claude — Canvas (journal task)

- [ ] HUD per the Task 8 Step 3 spec; menu background; Inter-TMP; vignette on `flashObject`; verification in Play + headless run after the editor closes.
