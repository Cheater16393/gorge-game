using System.Collections.Generic;
namespace Gorge.Creatures {

    // Чистое расписание волны: когда спавнить, сколько осталось живых,
    // cleared-состояние с failsafe-таймаутом (застрявшая тварь не вечит ночь).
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
                    if (first) first = false;      // самая первая тварь — сразу
                    else t += e.Interval;          // интервал записи идёт перед каждым её членом
                    _spawnTimes.Add(t);
                }
        }

        public int Total => _spawnTimes.Count;
        public int Alive => _spawned - _dead;
        public bool Cleared { get; private set; }
        public bool FailsafeTriggered { get; private set; }

        // now — секунды от начала ночи (GameLoop.SetPhase обнуляет _phaseStart).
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
