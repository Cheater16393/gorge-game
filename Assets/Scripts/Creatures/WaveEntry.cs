namespace Gorge.Creatures {

    // Одна строка расписания волны: count тварей с интервалом interval секунд.
    public readonly struct WaveEntry
    {
        public WaveEntry(int count, float interval)
        {
            Count = count;
            Interval = interval;
        }

        public int Count { get; }
        public float Interval { get; }
    }
}
