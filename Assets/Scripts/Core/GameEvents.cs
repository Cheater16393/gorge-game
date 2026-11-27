using System;
namespace Gorge.Core {

    public class GameEvents
    {
        public event Action<GamePhase>? PhaseChanged;
        public event Action? PlayerDied;
        public event Action? PostDestroyed;

        internal void RaisePhaseChanged(GamePhase phase) => PhaseChanged?.Invoke(phase);
        internal void RaisePlayerDied() => PlayerDied?.Invoke();
        internal void RaisePostDestroyed() => PostDestroyed?.Invoke();
    }
}
