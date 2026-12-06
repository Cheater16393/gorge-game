using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;

namespace Gorge.Core
{
    public class UnityClock : IClock
    {
        public float Now => Time.time;
    }

    // HostLike: true on the host, offline (no NetworkManager) and while the
    // session is not up yet (NM exists but IsListening=false — Play before connect).
    // Then everything behaves like the old solo, simulation local.
    public static class NetGuard
    {
        public static bool HostLike =>
            NetworkManager.Singleton == null
            || !NetworkManager.Singleton.IsListening
            || NetworkManager.Singleton.IsServer;
    }

    // Placed on the scene once (GameSystems + NetworkObject).
    // Host: creates the GameLoop and ticks it; phase/day are NetworkVariables.
    // Client: Loop does not tick; phase/day arrive from netvars, local
    // GameEvents are raised from OnValueChanged — HUD/effects work
    // unchanged.
    public class GameLoopRunner : NetworkBehaviour
    {
        [SerializeField] float prepSeconds = 60f;
        // Pause on the 'morning' screen before the next day auto-starts;
        // 0 = the loop does not run by itself, BeginNextDay is called externally.
        [SerializeField] float dayEndSeconds = 5f;

        readonly NetworkVariable<int> _phaseNet = new();
        readonly NetworkVariable<int> _dayNet = new();
        // Sides whose night is still ongoing: the wave is repelled globally
        // when all active sides have repelled (not the first one done).
        readonly HashSet<int> _expectedSides = new();
        float _clientPhaseStart;
        // In a scene with NetworkManager the loop waits for Solo()/Host()/Join() —
        // otherwise the day would count down in the menu. Without NM — start at once (legacy offline).
        bool _sessionStarted;

        public GameEvents Events { get; private set; } = null;
        public GameLoop Loop { get; private set; } = null;

        // Single read points for the HUD — work on host and client.
        public GamePhase Phase => NetGuard.HostLike ? Loop.Phase : (GamePhase)_phaseNet.Value;
        public int Day => NetGuard.HostLike ? Loop.Day : _dayNet.Value;
        public float SecondsInPhase => NetGuard.HostLike
            ? Loop.SecondsInPhase : Time.time - _clientPhaseStart;
        public float PrepTimeLeft => NetGuard.HostLike
            ? Loop.PrepTimeLeft
            : (Phase == GamePhase.Prep ? Mathf.Max(0f, prepSeconds - SecondsInPhase) : 0f);

        void Awake()
        {
            Time.timeScale = 1f; // after GameOver+scene reload time is frozen
            Events = new GameEvents();
            Loop = new GameLoop(Events, new UnityClock(), prepSeconds);
            _clientPhaseStart = Time.time;
            Events.PhaseChanged += p =>
            {
                if (p != GamePhase.GameOver) return;
                Time.timeScale = 0f;
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true; // otherwise the restart button cannot be clicked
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
                if (nm != null && !nm.IsListening) return; // menu: time has not started yet
                _sessionStarted = true;
                // Loop's clock start is Awake; recreate so Prep counts
                // its 60s from mode selection, not from scene load.
                Loop = new GameLoop(Events, new UnityClock(), prepSeconds);
            }
            Loop.Tick();
            // Side check AFTER Tick: WaveRunner's PhaseChanged subscriptions
            // fire inside Tick — by this line all sides are already
            // registered, no subscription-order race.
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

        // Notifications are invoked only by HostLike sides (deaths and waves
        // always happen on the host) — but the method is public for all.
        public void NotifyPlayerDied() => Loop.NotifyPlayerDied();
        public void NotifyPostDestroyed() => Loop.NotifyPostDestroyed();

        // WaveRunner reports its side at nightfall:
        // active=false — a side without a player does not block the night's end.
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
