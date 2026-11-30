namespace Gorge.Core
{
    // Статистика забега для экрана конца игры. Чистый класс — кто считает,
    // тот и зовёт Notify; подключение к событиям в Assembly-CSharp.
    public class RunStats
    {
        public int CreaturesKilled { get; private set; }
        public int DaysSurvived { get; private set; }

        public void NotifyCreatureDied() => CreaturesKilled++;
        public void NotifyDayStarted() => DaysSurvived++;
        public void Reset()
        {
            CreaturesKilled = 0;
            DaysSurvived = 0;
        }
    }
}
