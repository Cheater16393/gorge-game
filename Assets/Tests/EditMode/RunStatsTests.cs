using NUnit.Framework;
using Gorge.Core;

namespace Gorge.Tests
{
    public class RunStatsTests
    {
        [Test] public void CreatureDeaths_AndDays_CountUp()
        {
            var r = new RunStats();
            r.NotifyCreatureDied(); r.NotifyCreatureDied();
            r.NotifyDayStarted();
            Assert.AreEqual(2, r.CreaturesKilled);
            Assert.AreEqual(1, r.DaysSurvived);
        }

        [Test] public void Reset_ZeroesEverything()
        {
            var r = new RunStats();
            r.NotifyCreatureDied(); r.NotifyDayStarted();
            r.Reset();
            Assert.AreEqual(0, r.CreaturesKilled);
            Assert.AreEqual(0, r.DaysSurvived);
        }
    }
}
