namespace Gorge.Core
{
    // Текущая статистика забега: статический держатель — уровень приложения,
    // живёт через смену сцен нет (DontDestroy не нужен — чистый объект).
    // Reset зовётся при старте сетевой сессии из Assembly-CSharp.
    public static class RunStatsTracker
    {
        public static RunStats Current { get; } = new RunStats();
    }
}
