using System.Collections.Generic;
namespace Gorge.Creatures {

    // Pure wave schedule: when to spawn, how many remain alive,
    // cleared state with a failsafe timeout (a stuck creature must not freeze the night).
    public class WaveDirector
    {
        readonly List<float> _spawnTimes = new();
        readonly float _failsafeSeconds;
        int _next;
        int _spawned;
        int _dead;

        public WaveDirector(IReadOnlyList<WaveEntry> entries, float failsafeSeconds)
        {
            _failsafeSeconds = failsafeSeconds;
            float t = 0f;
            bool first = true;
            foreach (var e in entries)
                for (int i = 0; i < e.Count; i++)
                {
                    if (first) first = false;      // the very first creature — at once
                    else t += e.Interval;          // the entry interval precedes each member
                    _spawnTimes.Add(t);
                }
        }

        public int Total => _spawnTimes.Count;
        public int Alive => _spawned - _dead;
        public bool Cleared { get; private set; }
        public bool FailsafeTriggered { get; private set; }

        // now — seconds since nightfall (GameLoop.SetPhase resets _phaseStart).
        public bool SpawnDue(float now)
            => !Cleared && _next < _spawnTimes.Count && now >= _spawnTimes[_next];

        public void NotifySpawned()
        {
            _next++;
            _spawned++;
        }

        public void NotifyCreatureDied()
        {
            _dead++;
            UpdateCleared(float.NaN);
        }

        public void Tick(float now) => UpdateCleared(now);

        void UpdateCleared(float now)
        {
            if (Cleared) return;
            if (_spawned >= Total && _dead >= _spawned)
                Cleared = true;
            else if (!float.IsNaN(now) && now >= _failsafeSeconds)
            {
                FailsafeTriggered = true;
                Cleared = true;
            }
        }
    }
}
