# «Крепость», этап 2: дом (черновик). План реализации

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.
>
> Исполнители: задачи **1–5 — Devin** (код и тесты), задачи **6 и 8 —
> Claude** (сцена), **7 и 9 — пользователь и Claude**. Связь через журнал
> Obsidian.

**Goal:** в черновую башню можно войти; часть волны выламывает дверь,
ломает сердце крепости и охотится за игроком.

**Architecture:** новые `Fortress` (на `Post`) и `FortDoor` (дочерний)
задают «внутри / снаружи» и проход. Выбор цели твари — чистая функция
`CreatureTactics.Choose`. Без компонента `Fortress` код ведёт себя как
сейчас, поэтому вливается до изменения сцены. Черновая башня — отдельный
префаб из простых форм.

**Tech Stack:** Unity 6000.3.10f1, URP, C#, AI Navigation (`NavMeshSurface`,
`NavMeshObstacle`), Netcode for GameObjects, Unity Test Framework.

**Spec:** `docs/superpowers/specs/2026-11-28-fortress-stage2-house-design.md`

## Global Constraints

- Unity **6000.3.10f1**, версию не менять.
- Крепость **300**, дверь **200**. Удар по сердцу изнутри **×2**
  (20 в секунду). Смерть игрока или крепости = конец забега.
- Роли в каждой пятёрке волны: **2-я — к сердцу, 4-я — охотник**,
  остальные бьют стены.
- Пока проём закрыт: **ни урона, ни преследования сквозь стены**.
- `Post` и `PostB` не пересоздавать и не двигать. Новых `NetworkObject`
  не добавлять: дверь — дочерний объект поста. Состояние двери решает хост.
- Объекты с `HealthBehaviour` (пост, дверь) **без коллайдера на самом
  объекте**: мина и оружие ищут цель на объекте коллайдера.
- Зоны удара: триггеры на слое `Ignore Raycast` (2).
- Рабочая папка общая: коммитить только свои файлы по именам, без
  `git add -A`, `stash`, `checkout`, `reset`. Claude коммитит и пушит
  только по просьбе пользователя.

## Review Focus

1. Игрок закрывает дверь, когда тварь стоит в проёме: дверь остаётся
   открытой. Задача 2 (`CanToggle`) и задача 6, шаг 6.
2. Игрок стоит в открытом проёме, тварь на пороге: тварь заходит и бьёт, а
   не замирает. Задача 6, шаг 6.
3. Тварь «к стенам» у задней стороны: бьёт снаружи и не уходит по навмешу
   внутрь. Задача 4, шаг 2; задача 6, шаг 6.
4. Новый день после выломанной двери: дверь целая, закрытая и снова не
   пускает. Задача 1 (`Restore`) и задача 6, шаг 6.
5. Кооп: клиент открывает дверь через хоста, видит то же состояние и не
   видит замахов сквозь стену. Только живая проверка, задача 9.

## Файлы

| Файл | Что делает | Кто |
|---|---|---|
| `Scripts/Combat/HitZones.cs`, `Health.cs`, `HealthBehaviour.cs` | чужие зоны не брать; восстановление | Devin |
| `Scripts/Combat/Fortress.cs`, `FortDoor.cs` (новые) | внутри/снаружи; дверь | Devin |
| `Scripts/Creatures/CreatureTactics.cs` (новый) | роли и выбор цели | Devin |
| `Scripts/Creatures/Creature.cs`, `CreatureAnimator.cs`, `WaveRunner.cs` | поведение | Devin |
| `Scripts/Player/PlayerInteractor.cs`, `Scripts/UI/HudBinder.cs` | клавиша E, надпись двери | Devin |
| `Tests/EditMode/FortressTests.cs`, `CreatureTacticsTests.cs` (новые), `HitZonesTests.cs`, `CombatTests.cs` | тесты | Devin |
| `Prefabs/Env/FortDraft.prefab` (новый), `Slice.unity`, два `NavMesh-*.asset` | черновая башня | Claude |

---

### Task 1 [Devin]: чужие зоны и восстановление прочности

**Files:** Modify `Combat/HitZones.cs`, `Health.cs`, `HealthBehaviour.cs`;
tests `HitZonesTests.cs`, `CombatTests.cs`

**Interfaces — Produces:**
- `HitZones` берёт только свои триггеры: коллайдер, у которого ближайший
  `HitZones` вверх по иерархии другой, не считается.
- `public void Health.Restore()` — `Current = Max`, `Dead = false`.
- `public void HealthBehaviour.Restore()` — только на хосте; обновляет и
  сетевые значения.

- [ ] **Step 1: тесты**

```csharp
// HitZonesTests
[Test]
public void NestedOwnerZones_AreNotMine()
{
    Fortress();
    var door = new GameObject("door");
    door.transform.SetParent(_post.transform, false);
    door.transform.localPosition = new Vector3(0, 0, -30);
    door.AddComponent<HitZones>();
    var z = new GameObject("z");
    z.transform.SetParent(door.transform, false);
    z.AddComponent<BoxCollider>().isTrigger = true;
    Assert.That(Distance(new Vector3(0, 0, -29), out _), Is.GreaterThan(14f));
}

// CombatTests
[Test]
public void Restore_AfterDeath_AliveFullAndCanDieAgain()
{
    var h = new Health(200); var deaths = 0; h.Died += () => deaths++;
    h.Damage(500);
    h.Restore();
    Assert.AreEqual(200f, h.Current); Assert.IsFalse(h.Dead);
    h.Damage(500);
    Assert.AreEqual(2, deaths);
}
```

- [ ] **Step 2:** EditMode — не компилируется (`Restore` нет).
- [ ] **Step 3:** реализовать по Interfaces.
- [ ] **Step 4:** EditMode: все проходят (38 старых + 2).
- [ ] **Step 5:** коммит своих файлов.

### Task 2 [Devin]: `Fortress` и `FortDoor`

**Files:** Create `Combat/Fortress.cs`, `Combat/FortDoor.cs`,
`Tests/EditMode/FortressTests.cs`

**Interfaces — Consumes:** `HealthBehaviour.Restore()`.
**Produces** (сборка `Gorge.Combat`):

`public sealed class Fortress : MonoBehaviour` (на `Post`)
- поля: `FortDoor door`, `Transform heart`, `float wallRadius = 8.85f`,
  `float upperHeight = 5.2f`, `float upperRadius = 10.5f`
- `FortDoor Door`, `Transform Heart`, `bool Passable` (нет двери → `true`)
- `static bool IsInsideOffset(Vector3 offset, float wallRadius, float upperHeight, float upperRadius)`
  — горизонтальный радиус меньше `wallRadius`, либо `offset.y > upperHeight`
  и радиус меньше `upperRadius` (балкон)
- `bool IsInside(Vector3 world)`
- `static bool Separated(bool aInside, bool bInside, bool passable)` —
  `!passable && aInside != bInside`
- `static bool Blocks(Vector3 a, Vector3 b)` — `Separated` хотя бы для одной
  включённой крепости (список ведётся в `OnEnable`/`OnDisable`)

`[RequireComponent(typeof(HealthBehaviour))] public sealed class FortDoor : NetworkBehaviour`
- поля: `Transform leaf`, `Vector3 openLocalPosition`, `Vector3 openLocalEuler`,
  `NavMeshObstacle obstacle`, `Vector3 doorwayCenter`, `Vector3 doorwaySize`
  (локальные), `Transform outsidePoint`
- `HealthBehaviour Health`, `Transform OutsidePoint`, `bool IsOpen`
  (синхронизируется), `bool IsBroken` (= `Health.Dead`), `bool Passable`
  (открыта или выломана)
- `void Interact()` — на хосте переключает, клиент шлёт RPC хосту
- `static bool CanToggle(bool broken, bool open, bool occupied)` — сломанную
  нельзя; открытую с занятым проёмом закрыть нельзя
- проём занят: `Physics.OverlapBox` (триггеры игнорировать) находит
  `CharacterController` или `NavMeshAgent` (в том числе в родителях)
- `void ResetForNewDay()` — на хосте по фазе `Prep`: `Health.Restore()`,
  открыта только если проём занят
- вид на обеих машинах: створка (`leaf`, на ней твёрдый коллайдер) скрыта,
  если выломана; открыта — в позе `open…`, закрыта — в исходной;
  `obstacle.enabled = !Passable`
- `static string Label(bool broken, bool open, float current, float max)`

- [ ] **Step 1: тесты**

```csharp
[TestCase(0, 0, 8f, true)]      // у стены внутри
[TestCase(0, 0, 9.3f, false)]   // снаружи вплотную
[TestCase(0, 20.9f, 9.8f, true)]  // балкон
[TestCase(0, 20.9f, 11f, false)]
public void InsideByOffset(float x, float y, float z, bool inside)
    => Assert.AreEqual(inside, Fortress.IsInsideOffset(new Vector3(x, y, z), 8.85f, 5.2f, 10.5f));

[TestCase(true, false, false, true)]
[TestCase(false, true, false, true)]
[TestCase(true, false, true, false)]
[TestCase(true, true, false, false)]
public void WallsSeparate(bool a, bool b, bool passable, bool separated)
    => Assert.AreEqual(separated, Fortress.Separated(a, b, passable));

[TestCase(false, false, false, true)]
[TestCase(false, false, true, true)]   // открыть занятый можно
[TestCase(false, true, true, false)]   // закрыть занятый нельзя
[TestCase(true, false, false, false)]
public void DoorToggle(bool broken, bool open, bool occupied, bool can)
    => Assert.AreEqual(can, FortDoor.CanToggle(broken, open, occupied));

[Test]
public void DoorLabels()
{
    Assert.AreEqual("Дверь 150/200", FortDoor.Label(false, false, 150, 200));
    Assert.AreEqual("Дверь открыта 200/200", FortDoor.Label(false, true, 200, 200));
    Assert.AreEqual("Дверь выломана", FortDoor.Label(true, false, 0, 200));
}
```

- [ ] **Step 2:** EditMode — не компилируется.
- [ ] **Step 3:** реализовать по Interfaces.
- [ ] **Step 4:** EditMode: все проходят.
- [ ] **Step 5:** коммит.

### Task 3 [Devin]: роли и выбор цели

**Files:** Create `Creatures/CreatureTactics.cs`,
`Tests/EditMode/CreatureTacticsTests.cs`

**Interfaces — Produces** (`Gorge.Creatures`; `Targeting` не удалять):

```csharp
public enum CreatureRole { Wall, Heart, Hunter }
public enum CreatureGoal { Walls, Door, Heart, Player }
public struct Situation
{
    public bool creatureInside, passable, hasPlayer, playerInside;
    public float toWalls, toDoor, toHeart, toPlayer;
}
public static class CreatureTactics
{
    public static CreatureRole RoleFor(int spawnIndex);   // с нуля: 1 → Heart, 3 → Hunter, по кругу из 5
    public static CreatureGoal Choose(CreatureRole role, Situation s);
}
```

Правила `Choose`. Игрок достижим, если он есть и (по ту же сторону, что
тварь, или проход открыт). Внутри: охотник → достижимый игрок, иначе
сердце; остальные → игрок, если достижим и ближе сердца, иначе сердце.
Снаружи: своя цель — стены (`Wall`), иначе дверь, а при открытом проходе
сердце; игрок вместо неё, только если достижим и ближе.

- [ ] **Step 1: тесты**

```csharp
static Situation S(bool inside, bool passable, bool playerInside,
    float walls = 5, float door = 6, float heart = 12, float player = 30)
    => new Situation { creatureInside = inside, passable = passable, hasPlayer = true,
        playerInside = playerInside, toWalls = walls, toDoor = door, toHeart = heart, toPlayer = player };

[Test] public void Roles_SecondAndFourthOfFive()
{
    var got = string.Join(",", Enumerable.Range(0, 7).Select(CreatureTactics.RoleFor));
    Assert.AreEqual("Wall,Heart,Wall,Hunter,Wall,Wall,Heart", got);
}
[Test] public void ClosedDoor_PlayerInside_IsIgnoredFromOutside()
{
    var s = S(false, false, true, player: 1);
    Assert.AreEqual(CreatureGoal.Walls, CreatureTactics.Choose(CreatureRole.Wall, s));
    Assert.AreEqual(CreatureGoal.Door, CreatureTactics.Choose(CreatureRole.Heart, s));
    Assert.AreEqual(CreatureGoal.Door, CreatureTactics.Choose(CreatureRole.Hunter, s));
}
[Test] public void OpenPassage_DoorRolesGoForHeart_WallsKeepWalls()
{
    var s = S(false, true, true);
    Assert.AreEqual(CreatureGoal.Heart, CreatureTactics.Choose(CreatureRole.Hunter, s));
    Assert.AreEqual(CreatureGoal.Walls, CreatureTactics.Choose(CreatureRole.Wall, s));
}
[Test] public void NearerPlayer_IsChased()
{
    Assert.AreEqual(CreatureGoal.Player, CreatureTactics.Choose(CreatureRole.Wall, S(false, false, false, player: 3)));
    Assert.AreEqual(CreatureGoal.Player, CreatureTactics.Choose(CreatureRole.Heart, S(false, false, false, player: 4)));
}
[Test] public void Hunter_Inside_ChasesFarPlayer()
    => Assert.AreEqual(CreatureGoal.Player, CreatureTactics.Choose(CreatureRole.Hunter, S(true, false, true, heart: 3, player: 21)));
[Test] public void Hunter_Inside_PlayerBehindClosedDoor_HitsHeart()
    => Assert.AreEqual(CreatureGoal.Heart, CreatureTactics.Choose(CreatureRole.Hunter, S(true, false, false, player: 2)));
[Test] public void Others_Inside_PickNearer()
{
    Assert.AreEqual(CreatureGoal.Heart, CreatureTactics.Choose(CreatureRole.Wall, S(true, true, true, heart: 3, player: 21)));
    Assert.AreEqual(CreatureGoal.Player, CreatureTactics.Choose(CreatureRole.Heart, S(true, true, true, heart: 8, player: 3)));
}
[Test] public void NoPlayer_KeepsOwnGoal()
{
    var s = S(true, true, true, player: 0); s.hasPlayer = false;
    Assert.AreEqual(CreatureGoal.Heart, CreatureTactics.Choose(CreatureRole.Hunter, s));
}
```

- [ ] **Step 2:** EditMode — не компилируется.
- [ ] **Step 3:** реализовать.
- [ ] **Step 4:** EditMode: все проходят.
- [ ] **Step 5:** коммит.

### Task 4 [Devin]: поведение твари

**Files:** Modify `Creature.cs`, `WaveRunner.cs`, `CreatureAnimator.cs`

**Interfaces — Consumes:** `Fortress`, `FortDoor`, `CreatureTactics`,
`HitZones.DistanceTo`.
**Produces:** `Creature.Init(..., CreatureRole role = CreatureRole.Wall)`.

- [ ] **Step 1:** если у поста нет `Fortress`, `Update` работает как сейчас.
- [ ] **Step 2:** с `Fortress`: расстояния — до зон поста (`toWalls`), двери
  и сердца через `HitZones.DistanceTo`, до игрока напрямую. Идти: стены —
  точка прицела, отодвинутая на **0.6 м наружу** от оси поста (иначе
  ближайший навмеш может оказаться внутри); дверь — `OutsidePoint`; сердце —
  точка прицела сердца; игрок — его позиция. Нет двери — проход открыт.
- [ ] **Step 3:** бить с `attackRange`: стены → пост; сердце → пост с
  множителем `heartDamageMultiplier = 2`; дверь → `door.Health`; игрок →
  только если тварь и игрок по одну сторону, иначе продолжать идти.
- [ ] **Step 4:** `WaveRunner` считает спавны с нуля в начале каждой ночи и
  передаёт `CreatureTactics.RoleFor(n)`.
- [ ] **Step 5:** `CreatureAnimator`: цель без `HitZones` (игрок) не в счёт,
  если `Fortress.Blocks`; у поста с `Fortress` для твари внутри расстояние
  мерить до сердца.
- [ ] **Step 6:** EditMode все, PlayMode **3/3** на нынешней сцене.
- [ ] **Step 7:** коммит.

### Task 5 [Devin]: клавиша E и надпись двери

**Files:** Modify `Player/PlayerInteractor.cs`, `UI/HudBinder.cs`

**Interfaces — Consumes:** `FortDoor.Interact()`, `FortDoor.Label`,
`Fortress.Door`.

- [ ] **Step 1:** E: если луч (дальность `interactRange`) попал в объект с
  `FortDoor` в родителях — `Interact()`. Иначе подбор ящика как сейчас.
  Дверь работает и при полном магазине.
- [ ] **Step 2:** `HudBinder`: поле `[SerializeField] TMP_Text doorHpText`;
  дверь берётся от `postHealth` через `Fortress`; нет двери — пустая строка.
- [ ] **Step 3:** EditMode все, PlayMode 3/3.
- [ ] **Step 4:** коммит; в журнале Obsidian: «задачи 1–5 готовы» и итог
  тестов. Если редактор занят и тесты не запускались, так и написать.

### Task 6 [Claude]: черновик, первый этаж

**Files:** Create `Prefabs/Env/FortDraft.prefab`; modify `Slice.unity`, оба
`NavMesh-*.asset`

**Interfaces — Consumes:** задачи 1–5.

Размеры: стена-кольцо с внешним радиусом **9.0**, толщиной **0.3**, высотой
**5.2**; дверной проём сзади **2.0 × 3.0**; бойницы шириной **0.8** (уже
тела твари 0.9), низ 1.2, верх 1.9: **две у двери под ±14°** и остальные по
кругу, всего не меньше **14**; сердце — твёрдый цилиндр радиуса 0.8, высоты
1.6 в центре, со своим светом; внутри свет. Выше 5.2 — только силуэт ствола
и рубки без прохода.

Откуда числа (расчёт, не замер): с высоты глаз 1.6 в 0.35 м от стены тварь
в 0.6 м снаружи видна через такую бойницу примерно на ±2 м в стороны, а при
ширине 0.6 и стене 0.5 — только на ±1 м. Окружность на этом расстоянии
около 60 м. Видимость проверяется лучами на шаге 5; не хватит — добавить
бойницы или окошко в двери.

- [ ] **Step 1:** тесты зелёные, задачи 1–5 проверены мной. Написать
  проверку целевого состояния сцены и увидеть, что она не проходит.
- [ ] **Step 2:** префаб; инстансы под `Level` и `LevelB` в локальной точке
  (0, 0, −5); `StoneTower` выключить, не удалять.
- [ ] **Step 3:** на `Post` и `PostB`: `Fortress`; дочерний `Door` в локальной
  точке (0, 0, −8.85): `HealthBehaviour` 200, `FortDoor`, `HitZones` с
  зоной, створка с коллайдером, вырезающий `NavMeshObstacle`,
  `OutsidePoint` на 1.5 м наружу; дочерний `Heart`: `HitZones` с зоной
  радиуса 0.9. `HitZoneBase` радиус 9.0, `HitZoneEntrance` удалить.
  `GlobalObjectIdHash` постов в диффе не меняется.
- [ ] **Step 4:** спавн игрока A (0, 0.1, −1.5) yaw 180, B (0, 0.1, 91.5)
  yaw 0. HUD: `DoorHpText` над `PostHpText`, связать в `HudBinder`;
  подсказка «E — ящик / дверь».
- [ ] **Step 5:** перепечка без изменений даёт сохранённую карту; затем
  испечь оба навмеша (с открытым проёмом). Лучами: тварь в 0.6 м от стены
  через каждые 15° (и у двери) видна хотя бы из одной бойницы с высоты глаз
  1.6. Капсула игрока: входит в открытую дверь, обходит сердце, сквозь
  закрытую не проходит.
- [ ] **Step 6:** в Play (вырезание в навмеше действует только в игре).
  Дверь закрыта: путь от спавнов тварей до `OutsidePoint` полный, до сердца
  нет; открыта: до сердца полный. Дальше обе стороны ударами тварей:
  волна доходит и делится по ролям; дверь выламывается, дверные твари
  заходят; сердце теряет 20 в секунду от одной; охотник идёт за игроком
  внутри; «стенные» бьют снаружи, включая заднюю сторону; ни одна тварь не
  стоит без цели дольше 5 с; сквозь стену и закрытую дверь урона нет;
  E открывает и закрывает; с тварью в проёме не закрывается; игрок в
  открытом проёме получает удары; свой выстрел и взрыв своей мины не
  снимают прочность двери и крепости; на второй день выломанная дверь цела,
  закрыта и не пускает;
  при нуле крепости «Игра окончена».
- [ ] **Step 7:** EditMode все, PlayMode 3/3, ошибок в консоли нет,
  `Time.timeScale` = 1. Итог в журнал.

### Task 7 [пользователь и Claude]: первая контрольная точка

- [ ] **Step 1:** пользователь играет и говорит про тесноту, бойницы, дверь
  и сложность.
- [ ] **Step 2:** править по одной вещи и играть снова. Переход к задаче 8 —
  по слову пользователя.

### Task 8 [Claude]: черновик, лестница и верх

**Files:** Modify `FortDraft.prefab`, оба `NavMesh-*.asset`

Лестница: пандус-спираль между радиусами **2.8 и 4.8**, **11 м подъёма на
виток** (по внутреннему краю 32°), ступени только видом; низкая стенка
1.1 м по внутреннему краю; проём в перекрытии; пол верха **20.9**; комната
с оконными проёмами; балкон к ущелью с ограждением, не дальше радиуса
**10** от оси.

- [ ] **Step 1:** построить; перепечь.
- [ ] **Step 2:** капсула поднимается и спускается, не выпадает за стенки;
  путь навмеша от спавнов тварей до балкона при открытой двери полный.
- [ ] **Step 3:** в Play охотник после взлома доходит до игрока на балконе и
  бьёт его; остальные ворвавшиеся с балконной дистанции бьют сердце.
- [ ] **Step 4:** замерить время игрока балкон → бойница и обратно и время
  твари до балкона (расчёт был около 10 и 17 с).
- [ ] **Step 5:** тесты, консоль, журнал.

### Task 9 [пользователь и Claude]: вторая точка и игра вдвоём

- [ ] **Step 1:** пользователь играет; настройка по одной вещи (волна, двери
  прочность, множитель сердца, скорость тварей). Цифры выбирает он по
  ощущениям.
- [ ] **Step 2:** живая проверка вдвоём (Review Focus, п. 5). Пока не
  проведена, так и писать.
- [ ] **Step 3:** проверенные размеры записать в журнал для красивой модели.
