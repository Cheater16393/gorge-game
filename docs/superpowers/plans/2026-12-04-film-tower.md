# «Крепость», этап 4: башня из фильма. План реализации

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.
>
> Исполнитель: Claude в этой сессии (без субагентов).

**Goal:** вместо `FortWest` на обеих сторонах стоит башня из `WatchtowerFilm.fbx`, по ней ходят игрок и твари, правила крепости работают.

**Architecture:** модель только для вида; проходимость задают свои коллайдеры в префабе `FilmTower`; сцену подключают существующие `Fortress`, `FortDoor`, `HitZones`. Игровой код не меняется.

**Tech Stack:** Unity 6000.3.10f1, URP, AI Navigation, Netcode for GameObjects, Unity Test Framework.

**Spec:** `docs/superpowers/specs/2026-12-04-film-tower-design.md`

## Global Constraints

- Unity **6000.3.10f1**; `Assets/Scripts` не менять.
- Координаты локальные от оси башни, +z к обрыву. A: (0,0,−12) в `Level`; B: тот же префаб в `LevelB` (развёрнут на 180°).
- Навмеш: агент r 0.5, h 2; проём для твари не уже 1.2 м по коллайдерам.
- Игрок: `CharacterController` r 0.35, h 1.8, step 0.3.
- Крепость 300, дверь 200, сердце ×2. `Post`/`PostB` не пересоздавать, новых `NetworkObject` не добавлять.
- Коллайдеры на слое `Default`, зоны ударов — триггеры на слое 2.
- Не больше 4 дополнительных источников света на объект (Forward).
- Коммитить только свои файлы по именам. Не пушить без слова пользователя.
- Построители сцены лежат вне `Assets` (scratchpad); в репозиторий идут их результаты и тесты.

## Уточнения при сборке

- Ruling: навмешам `Level` и `LevelB` задана точность 0.1 м (по умолчанию 0.167): при ней проходы 1.0–1.3 м между мебелью и перилами проходимы. Цена: чуть дольше выпечка.
- Ruling: калитка и передняя дверь по коллайдерам шире видимого на 0.2 м: иначе твари не проходят.
- Ruling: коробки мебели на 0.2 м уже видимого; кресло на галерее и щит пулемёта не твёрдые (твёрдая только тумба): они отрезали часть галереи.

## Review Focus

1. Тварь не может добраться до игрока за мебелью или у калитки: из любой точки, где помещается игрок, тварь должна дотянуться (атака 2 м).
2. Игрока выталкивают с лестницы или галереи: перила держат.
3. Выстрел сквозь пол или лестницу снизу: преграда должна быть двусторонней.
4. Зона удара поста перехватывает луч клавиши E у двери: дверь должна отвечать снаружи и изнутри.
5. Мина внутри крепости или на галерее: не ставится.

## Числа

| Что | Значение |
|---|---|
| Стены ствола | 10 граней (нормали 0°, 36°, …); внутри апофема 4.25; снаружи 5.7 при y<1.2 и 5.1 выше; высота до 18.0 |
| Дверной проём | грань 180°, x ±0.75, высота 2.35 |
| Лестница | ось (0, −1.1), r 0.18…1.62, y(θ)=17.80+(240−θ)·4.6/360, θ от +z по часовой; от пола до y=18.0 (θ≈224°); поручень снаружи на 1.0 |
| Площадка | от конца ската до калитки x −1.25…0.35, z −2.9…−1.2, верх 18.0 |
| Пол кабины и галереи | верх 18.2, круг r 8.8, кроме прямоугольника x ±2.0, z −2.8…0.8 |
| Перила проёма | по краю прямоугольника; калитка сзади x −1.25…0.35; поручни площадки по x −1.3 и 0.4 |
| Стены кабины | кольцо r 5.9…6.15, y 18.2…21.6; проёмы 180° (x ±0.71) и 330° (1.44 м); окна ±60°: открыто y 19.0…21.4 |
| Перила галереи | r 8.65…8.75, брус y 19.15…19.3 и стойки (луч под брусом проходит) |
| Дверь | `Post/Door` (0,0,−5.1); петля x −0.7, створка 1.4×2.3; открыта: поворот −90° |
| Сердце | `Post/Heart` (0,0,3.9), щиты 2×0.6; `HeartApproach` (0,0,2.8) |
| `Fortress` | `groundHalf` (4.35, 4.35); `upperHeight` 15; `upper` Rect(−8.9,−8.9,17.8,17.8) |
| Зоны ударов поста | триггеры по наружным граням (r 5.62…5.72, y 0…3), без проёма |
| Спавн игрока | A (−2.5, 0.1, 1.0) локально, B зеркально; смотрит на дверь |

---

### Task 1: Материалы башни

**Files:** Create `Assets/Settings/Materials/Env/FilmTower/*.mat`, `Assets/Tests/EditMode/FilmTowerAssetsTests.cs`; Modify `Assets/Models/WatchtowerFilm.fbx.meta` (remap, без света из FBX).

**Interfaces:** Produces: у каждого рендерера модели материал из `Assets/Settings/Materials/Env/FilmTower/`.

- [ ] **Step 1:** тесты `Tower_UsesProjectMaterials` (каждый `sharedMaterial` лежит в папке FilmTower), `Props_HaveTheirManifestTextures` (`_BaseMap` = diff из `Tex/props/wiring_manifest.json`), `Glass_IsTransparent` (`renderQueue >= 3000`).
- [ ] **Step 2:** прогнать EditMode. Expected: три новых теста FAIL.
- [ ] **Step 3:** построитель: материалы URP Lit по палитре из журнала (Concrete #C2B79F, MetalPaintDark #204A50, CheckerPlate #2C3B50, GalvPipe #A9BBC2, MilitaryPaint #697D3C, SheetMetal #668095, Glass #83D4EA a .24, кресло — тёплое дерево), пропсы — текстуры из манифеста; `ModelImporter.AddRemap`; `importLights=false`.
- [ ] **Step 4:** прогнать EditMode. Expected: PASS.
- [ ] **Step 5:** коммит материалов, `.meta` модели и теста.

### Task 2: Тесты башни в сцене (сначала красные)

**Files:** Create `Assets/Tests/PlayMode/FilmTowerPlayTests.cs`.

**Interfaces:** Consumes: объекты `Post`, `PostB`, `PlayerSpawnA`, `Spawn0..3`, `CreatureSpawnB0..3`; компоненты `Fortress`, `FortDoor`. Produces: критерии для задач 3–4.

- [ ] **Step 1:** тесты (сцена `Slice`, запуск `Solo()` как в `SliceSmokeTest`):
  `Creature_CanWalkFromSpawnsToTheGalleryAndTheHeart` (A, B: дверь выломана, `PathComplete` до (0,18.2,7.4) и `HeartApproach`);
  `ClosedDoor_KeepsCreaturesOut`;
  `Player_CanClimbFromSpawnToTheGallery` (идёт `CharacterController` по углам пути; конец y ≥ 18.0);
  `Rails_KeepThePlayerIn` (12 углов галереи и 6 высот лестницы, толчок наружу 3 м, высота не падает > 0.4);
  `Gallery_SeesEveryCreatureSpawn` (A, B);
  `Inside_IsTheTower_NotTheYard`;
  `Walls_And_Floors_StopRaysFromBothSides`;
  `Door_AnswersTheUseRay_FromOutsideAndInside` (первое попадание луча 3 м принадлежит `FortDoor`);
  `EveryStandableSpot_IsWithinCreatureReach` (сетка по первому этажу, кабине, галерее).
- [ ] **Step 2:** прогнать PlayMode на нынешней сцене. Expected: новые тесты про галерею и дверь FAIL (на `FortWest` галереи 18.2 нет); старые PASS.

### Task 3: Префаб `FilmTower`

**Files:** Create `Assets/Prefabs/Env/FilmTower.prefab`, `Assets/Prefabs/Env/Meshes/FilmTower_Meshes.asset`.

**Interfaces:** Consumes: материалы Task 1. Produces: префаб с детьми `Model`, `Colliders`, `HeartVisual`, `Lights`; корень = ось поста.

- [ ] **Step 1:** построитель по разделу «Числа»: стены, плиты, замкнутая спиральная лента лестницы и поручень (меши с толщиной), перила, крупная мебель (боксы по габаритам), щиты сердца из `FortWest`, свет; в `Model` скрыть `WT_EntDoor`, створки кабины повернуть открытыми.
- [ ] **Step 2:** проверка вне сцены: временный навмеш — путь от земли до галереи `PathComplete`.
- [ ] **Step 3:** коммит префаба и мешей.

### Task 4: Подключить в `Slice`

**Files:** Modify `Assets/Scenes/Slice.unity`, `Assets/Scenes/Slice/NavMesh-Slice.asset`, `Assets/Scenes/Slice/NavMesh-SliceB.asset`.

**Interfaces:** Consumes: `FilmTower.prefab`; сериализованные поля `Fortress` (`door`, `heart`, `heartApproach`, `groundHalf`, `upperHeight`, `upper`) и `FortDoor` (`leaf`, `openLocalPosition`, `openLocalEuler`, `obstacle`, `doorwayCenter`, `doorwaySize`, `outsidePoint`).

- [ ] **Step 1:** построитель: `FortWest` → `FilmTower` в обоих уровнях; переставить дверь, сердце, зоны, `DamageFlash`, спавны игроков, `PostLight`; перепечь оба навмеша; сохранить.
- [ ] **Step 2:** прогнать EditMode и PlayMode. Expected: всё PASS.
- [ ] **Step 3:** коммит сцены и навмешей.

### Task 5: Проверка игрой

- [ ] **Step 1:** в Play: волна тварей ломает дверь, поднимается и бьёт игрока на галерее; снимки с галереи, из кабины, снаружи.
- [ ] **Step 2:** FPS: те же точки обзора, что и до замены (замер «до» снят перед Task 3).
- [ ] **Step 3:** весь набор тестов дважды; консоль без ошибок; отчёт в журнал, коммит исправлений.

## Итог (2026-12-04)

Все пять задач выполнены. EditMode 124/124, PlayMode 37/37 дважды.

- Осада в игре (5 тварей, прочность двери занижена до 12): дверь выломана на
  17-й секунде, первая тварь наверху на 36-й, трое бьют игрока на галерее,
  одна сердце, одна стену.
- Путь от спавна до переднего края галереи 45 м (около 9 с бегом, расчёт).
- FPS в редакторе, «до → после»: сзади 221 → 212, от обрыва 274 → 254,
  с другой стороны 242 → 233.
- Ruling: свет в кабине и шахте приглушён, листва внутри ствола выключена.
- Ruling: тест паузы камеры сравнивает только наклон от удара (настоящая
  мышь крутила взгляд во время прогона).
- Ruling: тесты башни выгружают за собой сцену: оставшаяся игра
  останавливала время, и следующие тесты зависали.
- Финальная проверка: своя, без отдельного ревьюера.
- Не проверено: игра вдвоём, стрельба с галереи руками игрока.
