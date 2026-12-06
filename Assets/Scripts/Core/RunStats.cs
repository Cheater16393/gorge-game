namespace Gorge.Core
{
    // Run stats for the game over screen. Pure class — whoever counts
    // calls Notify; event wiring in Assembly-CSharp.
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
