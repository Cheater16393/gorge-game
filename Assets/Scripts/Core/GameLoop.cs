using System;
namespace Gorge.Core {

    public class GameLoop
    {
        readonly GameEvents _events;
        readonly IClock _clock;
        readonly float _prepSeconds;
        float _phaseStart;
        bool _over;

        public GameLoop(GameEvents events, IClock clock, float prepSeconds)
        {
            _events = events;
            _clock = clock;
            _prepSeconds = prepSeconds;
            _phaseStart = clock.Now;
            Phase = GamePhase.Prep;
            Day = 1;
        }

        public GamePhase Phase { get; private set; }
        public int Day { get; private set; }
        public float SecondsInPhase => _clock.Now - _phaseStart;
        // Preparation countdown for the HUD; outside Prep — 0.
        public float PrepTimeLeft => Phase == GamePhase.Prep
            ? Math.Max(0f, _prepSeconds - SecondsInPhase) : 0f;

        public void Tick()
        {
            if (_over) return;
            if (Phase == GamePhase.Prep && _clock.Now - _phaseStart >= _prepSeconds)
                SetPhase(GamePhase.Night);
        }

        public void NotifyWaveCleared()
        {
            if (_over || Phase != GamePhase.Night) return;
            SetPhase(GamePhase.DayEnd);
        }

        public void NotifyPlayerDied()
        {
            if (_over) return;
            _events.RaisePlayerDied();
            EndRun();
        }

        public void NotifyPostDestroyed()
        {
            if (_over) return;
            _events.RaisePostDestroyed();
            EndRun();
        }

        public void BeginNextDay()
        {
            if (_over || Phase != GamePhase.DayEnd) return;
            Day++;
            _phaseStart = _clock.Now;
            SetPhase(GamePhase.Prep);
        }

        void EndRun()
        {
            if (_over) return;
            _over = true;
            SetPhase(GamePhase.GameOver);
        }

        void SetPhase(GamePhase phase)
        {
            Phase = phase;
            _phaseStart = _clock.Now;
            _events.RaisePhaseChanged(phase);
        }
    }
}
