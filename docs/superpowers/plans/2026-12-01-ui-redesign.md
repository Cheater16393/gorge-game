# UI Redesign Implementation Plan

> **For agentic workers:** implement task-by-task (executing-plans). Steps use `- [ ]` tracking.
> Spec: `docs/superpowers/specs/2026-12-01-ui-redesign.md` — читать первым.

## Контекст и ключевые факты кодовой базы

- `Assets/Scripts/Net/NetworkBootstrap.cs` — уже умеет `Solo()`, `HostRelay()` (код комнаты),
  `JoinRelay(code)`. Мультиплеер НЕ строим — переиспользуем.
- Сейчас меню живёт внутри игровой сцены (menuPanel + menuCamera скрываются после старта).
  Переделка: меню выносится в отдельную сцену MenuScene.
- Сцены: `Slice.unity` — основная игровая. TextMesh Pro в проекте есть, шрифт Inter — в `Assets/UI/Fonts`.
- Стиль TLOU: текстовые кнопки без рамок, заглавные, Inter Light, строка-описание под меню.
- Постановка MenuScene (башня/лес/дождь/свет) — зона Claude, ПОСЛЕ готовности мира 3D-сессии.
  До того строим каркас на тёмной заглушке: вся логика и потоки работают end-to-end.
- Тесты: EditMode для чистой логики (настройки, статистика). UI-сцены — ручная проверка + PlayMode-дым.

## Файловая структура (новое — все в зоне Devin)

```
Assets/Scripts/UI/Menu/
  GameSettings.cs        — данные настроек + JSON-персистентность (чистый класс, тестируемый)
  SettingsApplier.cs     — применение настроек к Unity (AudioListener, QualitySettings, Screen)
  ScreenManager.cs       — показ/скрытие экранов-панелей, один активный
  MainMenuScreen.cs      — ИГРАТЬ/МУЛЬТИПЛЕЕР/НАСТРОЙКИ/ВЫХОД + описания
  MultiplayerScreen.cs   — создать/подключиться, код комнаты (обёртка NetworkBootstrap)
  SettingsScreen.cs      — слайдеры/тумблеры -> GameSettings
  PauseScreen.cs         — оверлей в игре (Esc)
  GameOverScreen.cs      — статистика + заново/в меню
  MenuLoader.cs          — переходы сцен с затемнением
Assets/Scripts/Core/RunStats.cs  — счёт убийств/дней (чистый класс, тестируемый)
Assets/Tests/EditMode/GameSettingsTests.cs
Assets/Tests/EditMode/RunStatsTests.cs
```

## Task 1: GameSettings + персистентность

Чистый класс без MonoBehaviour: volume(0..1), mouseSensitivity, fullscreen, shadowQuality(0/1).
`Load()`/`Save()` — JSON в Application.persistentDataPath/settings.json. Событие Changed.

- [ ] Тест: Save→Load round-trip сохраняет все поля
- [ ] Тест: Load без файла — дефолты (volume 0.8, sensitivity 1.0, fullscreen true, shadows 1)
- [ ] Реализация GameSettings; тесты зелёные
- [ ] SettingsApplier: громкость→AudioListener.volume, экран→Screen.fullScreen, тени→QualitySettings.shadows, sensitivity читает PlayerLook (найти поле чувствительности в Player/)
- [ ] Коммит

## Task 2: RunStats — счёт дней и убийств

Чистый класс: CreaturesKilled, DaysSurvived. Подписка на существующие события:
смерть твари (Creature.Died/HealthBehaviour), смена дня (GameLoopRunner).
Ищем существующие события, НЕ создаём новые без нужды.

- [ ] Тест: NotifyCreatureDied инкрементит, NotifyDayStarted инкрементит дни
- [ ] Реализация + подключение в WaveRunner/GameLoopRunner (минимальная правка)
- [ ] Тесты зелёные, коммит

## Task 3: ScreenManager + каркас MenuScene

- [ ] ScreenManager: панели регистрируются, Show(name) скрывает остальные. Простой, без стека.
- [ ] Новая сцена `Assets/Scenes/MenuScene.unity`: камера, canvas (uGUI), EventSystem,
  тёмный фон-заглушка. Добавить в Build Settings ПЕРВОЙ.
- [ ] MenuLoader: затемнение (full-screen Image alpha-анимация coroutine) + SceneManager.LoadScene async
- [ ] PlayMode-дым: MenuScene загружается без ошибок в консоли
- [ ] Коммит

## Task 4: MainMenuScreen в стиле TLOU

- [ ] 4 текстовые кнопки заглавными (Inter Light): ИГРАТЬ / МУЛЬТИПЛЕЕР / НАСТРОЙКИ / ВЫХОД,
  выход оторван вниз колонки. Под колонкой — строка описания, меняется при наведении:
  «Соло-вылазка», «Дуо: создать или принять игру», «Звук, мышь, экран», «Покинуть ущелье»
- [ ] Hover/selected — яркость текста (цвет 0.75→1.0), без рамок и фонов
- [ ] ИГРАТЬ → NetworkBootstrap.Solo() + загрузка Slice через MenuLoader
- [ ] МУЛЬТИПЛЕЕР → ScreenManager.Show(Multiplayer), НАСТРОЙКИ → Settings, ВЫХОД → Application.Quit
- [ ] Ручная проверка в редакторе, коммит

## Task 5: MultiplayerScreen

- [ ] Две текстовые кнопки: СОЗДАТЬ ИГРУ / ПОДКЛЮЧИТЬСЯ + поле ввода кода + статус-строка
- [ ] Создать → HostRelay(): статус «Создаю комнату…» → показ кода крупно + «ожидание напарника»,
  старт когда клиент вошёл (или кнопка НАЧАТЬ для игры вдвоём-неготовой — решение: автостарт при входе клиента, как сейчас)
- [ ] Подключиться → JoinRelay(code) с валидацией непустого кода; ошибки в статус-строку
- [ ] Кнопка НАЗАД в главное меню
- [ ] Коммит

## Task 6: SettingsScreen

- [ ] Слайдеры: громкость, чувствительность; тумблер полноэкранный; выбор теней высоко/низко
- [ ] Применение сразу через SettingsApplier + автосохранение при изменении (debounce 0.5с)
- [ ] НАЗАД. Та же панель переиспользуется из паузы
- [ ] Коммит

## Task 7: PauseScreen в игре

- [ ] Esc в Slice: оверлей поверх игры, игра НЕ останавливается (timeScale не трогаем — кооп)
- [ ] Продолжить / Настройки / Выйти в меню. Выход в меню — shutdown NetworkManager корректно
  (заодно часть старого бэклога по shutdown), загрузка MenuScene
- [ ] Блокировка стрельбы/движения пока открыт (курсор unlock), клик сквозь оверлей не проходит
- [ ] Коммит

## Task 8: GameOverScreen

- [ ] Заменить/расширить текущее «Игра окончена»: заголовок исхода + статистика RunStats
  («Продержались N дней», «Тварей уничтожено: M») + кнопки ЗАНОВО / В МЕНЮ
- [ ] Заново — перезагрузка Slice с тем же режимом сети; В меню — shutdown + MenuScene
- [ ] Коммит

## Task 9: Постановка MenuScene (Клод, после готовности мира 3D — отдельная запись в журнале)

Башня 3/4, лес, дождь, пасмурный свет, левая треть кадра в тени под колонку меню,
тёплый огонёк в окне. НЕ часть этого плана — записывается в журнал как задача Claude
когда пользователь скажет что мир готов.

## Проверки после каждой задачи

- EditMode: полный прогон зелёный (72+2 новых)
- Ручная проверка экрана в редакторе перед коммитом
- Коммит по окончании каждой задачи, только свои файлы
