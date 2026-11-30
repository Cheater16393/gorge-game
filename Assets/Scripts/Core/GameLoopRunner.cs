using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;

namespace Gorge.Core
{
    public class UnityClock : IClock
    {
        public float Now => Time.time;
    }

    // HostLike: истинна на хосте, в офлайне (без NetworkManager) и пока
    // сессия не поднята (NM есть, но IsListening=false — Play до коннекта).
    // Тогда всё ведёт себя как старое соло, симуляция локальная.
    public static class NetGuard
    {
        public static bool HostLike =>
            NetworkManager.Singleton == null
            || !NetworkManager.Singleton.IsListening
            || NetworkManager.Singleton.IsServer;
    }

    // Вешается на сцену один раз (GameSystems + NetworkObject).
    // Хост: создаёт GameLoop и гоняет Tick; фаза/день — NetworkVariable.
    // Клиент: Loop не тикает; фаза/день приходят из netvar'ов, локальные
    // GameEvents поднимаются из OnValueChanged — HUD/эффекты работают
    // без изменений.
    public class GameLoopRunner : NetworkBehaviour
    {
        [SerializeField] float prepSeconds = 60f;
        // Пауза на экране «утро» перед авто-стартом следующего дня;
        // 0 = цикл не крутится сам, BeginNextDay зовут извне.
        [SerializeField] float dayEndSeconds = 5f;

        readonly NetworkVariable<int> _phaseNet = new();
        readonly NetworkVariable<int> _dayNet = new();
        // Стороны, у которых ночь ещё идёт: волна отбита глобально,
        // когда отбились все активные стороны (не первая попавшаяся).
        readonly HashSet<int> _expectedSides = new();
        float _clientPhaseStart;
        // В сцене с NetworkManager цикл ждёт Solo()/Host()/Join() — иначе
        // день отсчитывался бы в меню. Без NM — стартуем сразу (старый оффлайн).
        bool _sessionStarted;

        public GameEvents Events { get; private set; } = null;
        public GameLoop Loop { get; private set; } = null;

        // Единые точки чтения для HUD — работают на хосте и клиенте.
        public GamePhase Phase => NetGuard.HostLike ? Loop.Phase : (GamePhase)_phaseNet.Value;
        public int Day => NetGuard.HostLike ? Loop.Day : _dayNet.Value;
        public float SecondsInPhase => NetGuard.HostLike
            ? Loop.SecondsInPhase : Time.time - _clientPhaseStart;
        public float PrepTimeLeft => NetGuard.HostLike
            ? Loop.PrepTimeLeft
            : (Phase == GamePhase.Prep ? Mathf.Max(0f, prepSeconds - SecondsInPhase) : 0f);

        void Awake()
        {
            Time.timeScale = 1f; // после GameOver+перезагрузки сцены время заморожено
            Events = new GameEvents();
            Loop = new GameLoop(Events, new UnityClock(), prepSeconds);
            _clientPhaseStart = Time.time;
            Events.PhaseChanged += p =>
            {
                if (p != GamePhase.GameOver) return;
                Time.timeScale = 0f;
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true; // иначе кнопку рестарта не нажать
            };
        }

        public override void OnNetworkSpawn()
        {
            if (IsServer)
            {
                _phaseNet.Value = (int)Loop.Phase;
                _dayNet.Value = Loop.Day;
                Events.PhaseChanged += p => _phaseNet.Value = (int)p;
            }
            else
            {
                _phaseNet.OnValueChanged += (_, p) =>
                {
                    _clientPhaseStart = Time.time;
                    Events.RaisePhaseChanged((GamePhase)p);
                };
            }
        }

        void Update()
        {
            if (!NetGuard.HostLike) return;
            if (!_sessionStarted)
            {
                var nm = NetworkManager.Singleton;
                if (nm != null && !nm.IsListening) return; // меню: время ещё не пошло
                _sessionStarted = true;
                // Часовой старт Loop — Awake; пересоздаём, чтобы Prep
                // отсчитывал 60с от выбора режима, а не от загрузки сцены.
                Loop = new GameLoop(Events, new UnityClock(), prepSeconds);
            }
            Loop.Tick();
            // Проверка сторон ПОСЛЕ Tick: подписки WaveRunner на PhaseChanged
            // срабатывают внутри Tick — к этой строке все стороны уже
            // зарегистрированы, гонки порядка подписки нет.
            if (Loop.Phase == GamePhase.Night && _expectedSides.Count == 0)
                Loop.NotifyWaveCleared();
            if (Loop.Day != _dayNet.Value && IsSpawned)
                _dayNet.Value = Loop.Day;
            if (dayEndSeconds > 0f && Loop.Phase == GamePhase.DayEnd
                && Loop.SecondsInPhase >= dayEndSeconds)
            {
                Loop.BeginNextDay();
                RunStatsTracker.Current.NotifyDayStarted();
            }
        }

        // Уведомления вызывают только HostLike-стороны (смерти и волны
        // всегда случаются на хосте) — но метод публичный для всех.
        public void NotifyPlayerDied() => Loop.NotifyPlayerDied();
        public void NotifyPostDestroyed() => Loop.NotifyPostDestroyed();

        // WaveRunner сообщает о своей стороне в начале ночи:
        // active=false — сторона без игрока не блокирует конец ночи.
        public void ExpectWaveSide(int side, bool active)
        {
            if (active) _expectedSides.Add(side);
            else _expectedSides.Remove(side);
        }

        public void NotifyWaveCleared(int side)
        {
            _expectedSides.Remove(side);
            if (Loop.Phase == GamePhase.Night && _expectedSides.Count == 0)
                Loop.NotifyWaveCleared();
        }
    }
}
