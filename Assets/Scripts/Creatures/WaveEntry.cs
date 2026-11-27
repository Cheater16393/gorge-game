using System;

namespace Gorge.Creatures {

    // Одна строка расписания волны: count тварей с интервалом interval секунд.
    // Поля публичные и структура не readonly — иначе не сериализуется
    // в инспекторе (Count/Interval — удобные алиасы для кода и тестов).
    [Serializable]
    public struct WaveEntry
    {
        public int count;
        public float interval;

        public WaveEntry(int count, float interval)
        {
            this.count = count;
            this.interval = interval;
        }

        public int Count => count;
        public float Interval => interval;
    }
}
