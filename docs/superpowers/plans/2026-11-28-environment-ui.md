# Окружение и интерфейс Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** заменить серый бокс миром ущелья (мрачный реализм, сильные
силуэты, холодный туман) и дать интерфейсу законченный вид.

**Architecture:** Devin моделит hero-ассеты в Blender (прогон Python
через MCP, верификация — preview-рендеры, которые читает глазами),
CC0-наполнение из Poly Haven/Poly Pizza; UI-графика процедурная
(фон меню — рендер ущелья, виньетка — PIL). Claude собирает мир
и Canvas в редакторе по спеке. Геймплейная геометрия не меняется.

**Tech Stack:** Blender (bpy через MCP), FBX-экспорт, Unity
6000.3.10f1 URP, Pillow (виньетка), Inter (OFL).

**Spec:** `docs/superpowers/specs/2026-11-28-environment-ui-design.md`

## Global Constraints

- Unity 6000.3.10f1, URP; FBX несёт только геометрию (материалы
  собирает Claude в URP); метрика 1 ед. = 1 м; pivot у основания.
- НЕ менять геймплейные поверхности, коллайдеры, навмеш.
  Сторона x∈[−30.5,30.5], край пропасти z≈+15(A)/z≈−30(B),
  пропасть ~45 м, дно y=−42.
- Никогда не коммитить файлы Claude и динамический кэш шрифта;
  `git add` только с явным списком файлов.
- C# 9, block-scoped namespaces. Редактор закрыт для headless-тестов.

## Review Focus

- Сегмент утёса в неверном масштабе сломает сборку: проверка —
  bounding box каждой модели против спеки (утёс ~15×45 м,
  башня ~8 м, ящик ~0.8 м) — Task 2–4, шаг верификации.
- FBX без применённых трансформов приедет в Unity повёрнутым/
  перекошенным: проверка — после экспорта читать bounding box
  из FBX-превью в Blender, не из сцены — Task 6.
- Интер в кириллице: файл должен содержать кириллические глифы —
  проверка после скачивания (TTFont-листинг charset) — Task 7.
- HP напарника на клиенте: HUD должен читать НЕ-owned риг; ошибка
  «оба видят свой HP» — проверка в коде: фильтр `!no.IsOwner` — Task 8.
- Ночная читаемость силуэтов — не тестируется кодом; живой Play-
  чек Claude — Task 10.

---

### Task 1: Blender поднят + текстуры CC0 скачаны

**Files:**
- Create: `Assets/Textures/` — rock, concrete, metal, snow PNG/JPG из Poly Haven (CC0)
- Create: `Assets/Models/` (пустая структура)

- [ ] **Step 1: проверить Blender MCP** — `get_addon_status`; если Blender не запущен — попросить пользователя открыть Blender.
- [ ] **Step 2: скачать текстуры** — Poly Haven: rock face, rough concrete, corroded metal, snow/ground — 2K, в `Assets/Textures/` с лицензией CC0 в имени или `LICENSES.md`.
- [ ] **Step 3: commit** — `git add Assets/Textures` + коммит.

### Task 2: Сегменты утёса (3 варианта)

**Files:**
- Create: `Assets/Models/CliffA/B/C.fbx`

**Interfaces:**
- Produces: сегменты ~15 м шириной, ~45 м высотой, pivot внизу — сборка (Task 9) повторяет их вдоль стен пропасти.

- [ ] **Step 1:** bpy — высокополигональный сегмент: subdivided cube → displacement шумом (несколько октав) → decimate ~20k трисов → apply transforms.
- [ ] **Step 2: верификация глазами** — preview-рендер с камерой «в упор» и «издали», MCP `look`: силуэт ломаный, не «плоская стена с рябью»; bounding box ≈ спеке.
- [ ] **Step 3:** вариации B/C — другой seed/поворот силуэта, тот же масштаб.
- [ ] **Step 4: экспорт FBX** (только mesh, apply transforms) в `Assets/Models/`.

### Task 3: Башня-пост

**Files:**
- Create: `Assets/Models/Watchtower.fbx`

- [ ] **Step 1:** bpy — бетонная вышка ~8 м: опора, площадка, ограждение, лестница-силуэт (не играбельная, визуальная); силуэт читается через пропасть.
- [ ] **Step 2: верификация** — рендер с расстояния ~45 м (ширина пропасти): башня читается как силуэт — `look`.
- [ ] **Step 3: экспорт FBX.**

### Task 4: Пропсы

**Files:**
- Create: `Assets/Models/SupplyCrate.fbx`, `Mine.fbx`, `SandbagBarrier.fbx`, `FencePost.fbx`, `Lantern.fbx`

- [ ] **Step 1:** ящик 0.8 м (коробка + крышка + ребро), мина — диск ~0.25 м с красным «глазом» (эмиссивный канал — материал Claude), барьер-мешки ~1.2 м, столб ~1 м, фонарь.
- [ ] **Step 2: верификация** — общий lineup-рендер всех пропсов с мерной фигурой 1.8 м — `look` на пропорции.
- [ ] **Step 3: экспорт FBX.**

### Task 5: CC0-наполнение

**Files:**
- Create: `Assets/Models/Rock*.fbx`, `Tree*.fbx`

- [ ] **Step 1:** импорт 3–4 камней и 2–3 деревьев (Poly Haven/Poly Pizza) через blender MCP `import_asset`; переэкспорт FBX в едином масштабе (дерево 6–10 м — хвойное, под холодную гамму).
- [ ] **Step 2: commit Tasks 2–5** — `git add Assets/Models Assets/Textures` явно.

### Task 6: Экспорт-верификация всего набора

- [ ] **Step 1:** свежая Blender-сцена, импорт всех FBX обратно — bounding box и ориентация соответствуют спеке (это то, что увидит Unity).
- [ ] **Step 2:** lineup-рендер — `look`; если модель повёрнута/масштаб неверен — фикс экспорта, повтор.

### Task 7: UI-графика

**Files:**
- Create: `Assets/UI/MenuBackground.png` (1920×1080), `DamageVignette.png`, `Fonts/Inter*.ttf` + OFL license

- [ ] **Step 1:** сборка «висты» в Blender: утёсы + башня вдоль пропасти + туман (volume или mist pass) → рендер 1920×1080 — `look`: меню читается, центр свободен под кнопки.
- [ ] **Step 2:** виньетка — PIL: краевой красный градиент (прозрачный центр ≥60% площади), 1024×1024 PNG.
- [ ] **Step 3:** Inter (OFL, проверка кириллицы в charset) в `Assets/UI/Fonts/` + `OFL.txt`.
- [ ] **Step 4: commit** — явный `git add Assets/UI`.

### Task 8: Код — панель напарника + UI-спека

**Files:**
- Modify: `Assets/Scripts/UI/HudBinder.cs` (ResolveLocalRig + partner-поля)

**Interfaces:**
- Produces: `[SerializeField] TMP_Text partnerHpText` — Claude связывает в Canvas (Task 10).

- [ ] **Step 1:** `ResolveLocalRig` дополняется: найти риг с `IsPlayerObject && !IsOwner` → его `HealthBehaviour` → `partnerHpText.text = $"Напарник HP {hp:0}"`; в соло текст пуст/скрыт (панель не показывается, если нет рига).
- [ ] **Step 2: верификация** — headless EditMode+PlayMode зелёные (логика не ломается); живой чек в коопе — Claude.
- [ ] **Step 3:** UI-спека для Claude в журнал: точные размеры/цвета/позиции из дизайн-дока (таймер 56pt янтарь #E8A33D верх-центр; HP/пост 24pt левый низ; патроны 36pt правый низ; напарник 20pt правый верх; кнопки меню равной ширины по центру).
- [ ] **Step 4: commit** — HudBinder + план/спека.

### Task 9: Claude — сборка мира (журнал-задание)

- [ ] Утёсы вдоль стен пропасти и дно; башни на посты; пропсы по точкам; камни/деревья по краям участков; URP-материалы из `Assets/Textures`; свет холодный низкий + bloom; проверка: навмеш не перепекался, PlayMode 3/3.

### Task 10: Claude — Canvas (журнал-задание)

- [ ] HUD по спеке Task 8 Step 3; фон меню; Inter-TMP; виньетка на `flashObject`; верификация в Play + headless-прогон после закрытия редактора.
