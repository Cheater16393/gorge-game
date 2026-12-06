namespace Gorge.Core
{
    // Current run stats: static holder — application level,
    // does not live across scene changes (no DontDestroy needed — a pure object).
    // Reset is called at network session start from Assembly-CSharp.
    public static class RunStatsTracker
    {
        public static RunStats Current { get; } = new RunStats();
    }
}
