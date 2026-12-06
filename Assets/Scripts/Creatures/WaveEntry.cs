using System;

namespace Gorge.Creatures {

    // One row of the wave schedule: count creatures at interval seconds.
    // Fields public and the struct not readonly — otherwise it does not serialize
    // in the inspector (Count/Interval are convenient aliases for code and tests).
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
