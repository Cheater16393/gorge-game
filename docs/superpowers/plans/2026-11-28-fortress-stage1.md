# «Крепость», этап 1: план реализации

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.
>
> Исполнители в этом проекте: задачи **1–3 — Devin** (код и тесты), задачи
> **4–5 — Claude** (сцена и проверка). Связь через журнал Obsidian.

**Goal:** круглая башня в центре площадки становится постом: твари бьют по
её стенам с любой стороны, обе стороны перестроены под неё.

**Architecture:** объект `Post` остаётся носителем прочности и сети, а
контур крепости задают триггер-«зоны удара» на его дочерних объектах. Все
расстояния «до поста» считаются одной функцией `HitZones.DistanceTo`; без
зон она ведёт себя как раньше, поэтому код вливается до изменения сцены.

**Tech Stack:** Unity 6000.3.10f1, URP, C#, AI Navigation
(`NavMeshSurface`), Netcode for GameObjects, Unity Test Framework.

**Spec:** `docs/superpowers/specs/2026-11-28-fortress-design.md`

## Global Constraints

- Unity **6000.3.10f1**, версию не менять.
- Прочность крепости = прочность поста, **300**. Правило «смерть игрока
  или поста = конец забега» не меняется.
- Мина не ближе **2 м от стены**.
- HUD: **`Крепость N/300`**.
- Объекты `Post` и `PostB` не пересоздавать и не двигать: на них сетевой
  объект сцены (`NetworkObject`).
- Зоны удара: триггеры, слой **`Ignore Raycast`** (2), на **дочерних**
  объектах поста без своего `HealthBehaviour`.
- **Рабочая папка общая.** В ней лежат незакоммиченные изменения сцены,
  префабов, материалов и навмеша (Claude). Devin добавляет в коммит только
  свои файлы по именам: без `git add -A`, `git stash`, `git checkout` и
  `git reset`.
- Claude коммитит и пушит только по просьбе пользователя.

## Review Focus

1. Тварь подходит сзади, к выступу входа и стенке перед ступенями:
   ожидается атака, а не стояние у стены. Проверка: задача 4, шаг 9.
2. Тварь бьёт крепость, стоя **внутри** зоны, игрок стреляет в неё: выстрел
   попадает в тварь, зона его не останавливает. Задача 4, шаг 10.
3. Поста без зон (старая сцена): поведение прежнее. Задача 1, два теста.
4. Игрок стоит у стены чуть дальше от твари, чем сама стена: тварь бьёт
   то, что ближе, а не выбирает по центру башни. Задача 1, последний тест.
5. Кооп: у клиента анимация замаха считается по тем же зонам, а мину
   проверяет хост. Только живая проверка вдвоём, задача 5.

## Файлы

| Файл | Что делает | Кто |
|---|---|---|
| `Assets/Scripts/Combat/HitZones.cs` (новый) | расстояние и точка удара по зонам | Devin |
| `Assets/Tests/EditMode/HitZonesTests.cs` (новый) | тесты расчёта | Devin |
| `Assets/Scripts/Creatures/Creature.cs`, `CreatureAnimator.cs` | цель и замах по зонам | Devin |
| `Assets/Scripts/Player/PlayerInteractor.cs`, `Assets/Scripts/UI/HudBinder.cs` | мина от стены, подпись | Devin |
| `Slice.unity`, `Env/EnvSide.prefab`, `PlayerRig.prefab`, два `NavMesh-*.asset` | перестройка площадки | Claude |

---

### Task 1 [Devin]: зоны удара

**Files:** Create `Assets/Scripts/Combat/HitZones.cs`,
`Assets/Tests/EditMode/HitZonesTests.cs`

**Interfaces — Produces:** в сборке `Gorge.Combat`:

```csharp
public sealed class HitZones : MonoBehaviour
{
    public static float DistanceTo(Transform target, Vector3 from, out Vector3 aimPoint);
}
```

- Зоны — включённые **триггер**-коллайдеры на дочерних объектах (Box,
  Sphere, Capsule, выпуклый Mesh). Коллайдеры на самом `target` и твёрдые
  дочерние зонами не считаются. Собирать лениво при первом вызове
  (в EditMode `Awake` не вызывается).
- Если на `target` есть `HitZones` и хотя бы одна зона: для каждой взять
  `ClosestPoint` от `(from.x, zone.bounds.center.y, from.z)`; результат —
  наименьшее **горизонтальное** расстояние; `aimPoint` — эта точка с
  `y = from.y`.
- Иначе: `aimPoint = target.position`,
  результат `Vector3.Distance(from, target.position)`.

- [ ] **Step 1: тесты**

```csharp
using NUnit.Framework;
using UnityEngine;
using Gorge.Combat;
using Gorge.Creatures;

namespace Gorge.Tests {

    public class HitZonesTests
    {
        GameObject _post;

        [SetUp] public void SetUp() => _post = new GameObject("post");
        [TearDown] public void TearDown() => Object.DestroyImmediate(_post);

        T Child<T>(string name) where T : Collider
        {
            var go = new GameObject(name);
            go.transform.SetParent(_post.transform, false);
            var c = go.AddComponent<T>();
            c.isTrigger = true;
            return c;
        }

        void Fortress()
        {
            _post.AddComponent<HitZones>();
            var round = Child<CapsuleCollider>("HitZoneBase");
            round.radius = 9.6f; round.height = 30f; round.center = new Vector3(0, 1, 0);
            var door = Child<BoxCollider>("HitZoneEntrance");
            door.center = new Vector3(0, 1, -11.15f); door.size = new Vector3(8, 6, 4.3f);
        }

        float Distance(Vector3 from, out Vector3 aim)
        {
            Physics.SyncTransforms();
            return HitZones.DistanceTo(_post.transform, from, out aim);
        }

        [Test]
        public void NoComponent_PlainDistanceToTransform()
        {
            Assert.That(Distance(new Vector3(3, 4, 0), out var aim), Is.EqualTo(5f).Within(.001f));
            Assert.That(aim, Is.EqualTo(Vector3.zero));
        }

        [Test]
        public void OwnAndSolidColliders_AreNotZones()
        {
            _post.AddComponent<HitZones>();
            _post.AddComponent<CapsuleCollider>().isTrigger = true;
            Child<BoxCollider>("solid").isTrigger = false;
            Assert.That(Distance(new Vector3(3, 4, 0), out _), Is.EqualTo(5f).Within(.001f));
        }

        [Test]
        public void OutsideZone_FlatDistanceToSurface()
        {
            Fortress();
            Assert.That(Distance(new Vector3(0, 0, 19), out var aim), Is.EqualTo(9.4f).Within(.01f));
            Assert.That(Vector3.Distance(aim, new Vector3(0, 0, 9.6f)), Is.LessThan(.02f));
        }

        [Test]
        public void Height_IsIgnored()
        {
            Fortress();
            Assert.That(Distance(new Vector3(0, 5, 19), out _), Is.EqualTo(9.4f).Within(.01f));
        }

        [Test]
        public void InsideZone_IsZero()
        {
            Fortress();
            Assert.That(Distance(new Vector3(0, 0, 5), out _), Is.EqualTo(0f).Within(.001f));
        }

        [Test]
        public void NearestZoneWins_BehindTheEntrance()
        {
            Fortress();
            Assert.That(Distance(new Vector3(0, 0, -15), out _), Is.EqualTo(1.7f).Within(.01f));
        }

        [Test]
        public void WallCloserThanPlayer_FortressIsChosen()
        {
            Fortress();
            var wall = Distance(new Vector3(0, 0, 12), out _); // 2.4 м до стены, 12 м до оси
            Assert.That(Targeting.Nearest(wall, 4f), Is.EqualTo(CreatureTarget.Post));
        }
    }
}
```

- [ ] **Step 2:** запустить EditMode — новые тесты не компилируются
  (`HitZones` не существует).
- [ ] **Step 3:** реализовать по Interfaces.
- [ ] **Step 4:** EditMode — **38/38**.
- [ ] **Step 5:** коммит только этих двух файлов с их `.meta`.

### Task 2 [Devin]: тварь атакует крепость

**Files:** Modify `Assets/Scripts/Creatures/Creature.cs` (метод `Update`),
`CreatureAnimator.cs` (метод `ScanTargets`)

**Interfaces — Consumes:** `HitZones.DistanceTo` из задачи 1.

- [ ] **Step 1:** в `Creature.Update` расстояние до поста (`dp`) брать из
  `HitZones.DistanceTo(_postT, transform.position, out var postAim)`; оно
  же идёт в `Targeting.Nearest` и в проверку `attackRange` (2 м).
- [ ] **Step 2:** когда цель — пост, `SetDestination(postAim)`, а не
  `_postT.position`: центр крепости лежит в дыре навмеша. Для игрока без
  изменений.
- [ ] **Step 3:** в `ScanTargets` заменить `Vector3.Distance(...)` на
  `HitZones.DistanceTo(h.transform, transform.position, out _)`; порог
  `attackRange + 0.5f` прежний.
- [ ] **Step 4:** EditMode 38/38, PlayMode **3/3** на нынешней сцене
  (зон на посту ещё нет, поведение прежнее).
- [ ] **Step 5:** коммит этих двух файлов.

### Task 3 [Devin]: мины и подпись на HUD

**Files:** Modify `Assets/Scripts/Player/PlayerInteractor.cs`
(`TryPlaceAt`), `Assets/Scripts/UI/HudBinder.cs` (строка с `postHpText`)

**Interfaces — Consumes:** `HitZones.DistanceTo`.

- [ ] **Step 1:** `distToPost = HitZones.DistanceTo(post, point, out _)`.
  Значение `minPostDist` в коде поставить 2; в `PlayerRig.prefab` его
  меняет Claude в задаче 4 (в префабе сейчас 5).
- [ ] **Step 2:** текст HUD:
  `$"Крепость {postHealth.Current:0}/{postHealth.Max:0}"`.
- [ ] **Step 3:** EditMode 38/38, PlayMode 3/3.
- [ ] **Step 4:** коммит этих двух файлов. В журнале Obsidian написать,
  что задачи 1–3 готовы.

### Task 4 [Claude]: перестроить площадку

**Files:** Modify `Assets/Scenes/Slice.unity`,
`Assets/Prefabs/Env/EnvSide.prefab`, `Assets/Prefabs/PlayerRig.prefab`,
`Assets/Scenes/Slice/NavMesh-Slice.asset`, `NavMesh-SliceB.asset`

**Interfaces — Consumes:** компонент `HitZones` из задачи 1.

Перед началом: задачи 1–3 в репозитории, тесты зелёные. Нынешняя
незакоммиченная работа (ели, башня в углу) должна быть закоммичена как
точка отката — для этого нужна просьба пользователя.

- [ ] **Step 1:** перепечка без изменений даёт прежнюю карту (сейчас 243
  треугольника, 1994 м² на сторону). Иначе остановиться и разобраться.
- [ ] **Step 2:** `StoneTower` под `Level` и `LevelB`: локально (0, 0, −5),
  yaw −90 (как сейчас).
- [ ] **Step 3:** удалить `Level/Watchtower` и `LevelB/Watchtower`.
- [ ] **Step 4:** маркеры, мировые координаты:

| Маркер | Сторона A | Сторона B |
|---|---|---|
| спавн игрока | (0, 0.1, 7), yaw 0 | (0, 0.1, 83), yaw 180 |
| ящик 0 | (13, 0, −3) | (−13, 0, 93) |
| ящик 1 | (−13, 0, −3) | (13, 0, 93) |
| ящик 5 | (0, 0, −21.5) | (0, 0, 111.5) |

- [ ] **Step 5:** на `Post` и `PostB`: убрать их `CapsuleCollider`,
  выключить `Generator`, `Mast`, `Beacon`; `DamageFlash` перенести локально
  в (0, 3.5, 10.5), чтобы вспышка урона была видна перед стеной.
- [ ] **Step 6:** на `Post` и `PostB` добавить `HitZones` и два дочерних
  триггера на слое 2, локально: `HitZoneBase` — Capsule, radius 9.6,
  height 30, center (0, 1, 0); `HitZoneEntrance` — Box, center
  (0, 1, −11.15), size (8, 6, 4.3). Проверить, что `GlobalObjectIdHash`
  постов в диффе сцены не изменился.
- [ ] **Step 7:** `PostLight` (есть только на стороне A) перенести к двери
  в (0, 3.3, −14.8); из
  `EnvSide` убрать фонарь в (−2.4, 0, −3.6). `minPostDist` в
  `PlayerRig.prefab`: 5 → 2. `PostHpText`: «Крепость 300/300» помещается и
  не наезжает на соседние надписи.
- [ ] **Step 8:** перепечь оба навмеша в те же ассеты.
- [ ] **Step 9:** на обеих сторонах пути от всех 4 спавнов до точек
  спереди, с боков, сзади и у входа полные. В Play переставить тварей в
  каждую из этих точек: прочность крепости убывает от каждой. При нуле
  прочности появляется «Игра окончена».
- [ ] **Step 10:** в Play луч камеры в стену не меняет прочность; луч в
  тварь у стены попадает в тварь. Мина в 1.5 м от стены не ставится, в 3 м
  ставится.
- [ ] **Step 11:** капсула игрока обходит крепость полным кругом; спавн не
  внутри коллайдера; все 6 точек ящиков достижимы.
- [ ] **Step 12:** EditMode 38/38, PlayMode 3/3, ошибок в консоли нет,
  `Time.timeScale` = 1. Итог в журнал Obsidian.

### Task 5 [Claude и пользователь]: сложность первой ночи

- [ ] **Step 1:** замерить для каждого спавна время от появления твари до
  первого удара по крепости. До перестановки по расчёту было 6–8 с.
- [ ] **Step 2:** пользователь играет первую ночь в соло и говорит, тяжело
  ли.
- [ ] **Step 3:** если тяжело, менять по одной вещи и играть снова:
  скорость твари (`Creature.prefab`, сейчас 3), волна (сейчас 5 тварей,
  интервал 6 с), прочность крепости (сейчас 300). Цифры выбирает
  пользователь по ощущениям.
- [ ] **Step 4:** живая проверка вдвоём: замах тварей у клиента, мины,
  урон крепости на обеих сторонах. Пока не проведена, так и писать в
  журнале.
