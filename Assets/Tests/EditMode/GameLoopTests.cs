using NUnit.Framework;
using System.Collections.Generic;
using Gorge.Core;

namespace Gorge.Tests {

    public class GameLoopTests
    {
        GameEvents _events = null!;
        ManualClock _clock = null!;
        GameLoop _loop = null!;
        List<GamePhase> _phases = null!;

        [SetUp]
        public void SetUp()
        {
            _events = new GameEvents();
            _clock = new ManualClock();
            _phases = new List<GamePhase>();
            _events.PhaseChanged += p => _phases.Add(p);
            _loop = new GameLoop(_events, _clock, prepSeconds: 60f);
        }

        [Test]
        public void TestPrepToNight_WhenTimerExpires()
        {
            _clock.Now = 59f;
            _loop.Tick();
            Assert.That(_loop.Phase, Is.EqualTo(GamePhase.Prep));
            _clock.Now = 60f;
            _loop.Tick();
            Assert.That(_loop.Phase, Is.EqualTo(GamePhase.Night));
            Assert.That(_phases, Is.EqualTo(new[] { GamePhase.Night }));
        }

        [Test]
        public void TestNightToDayEnd_WhenWaveCleared()
        {
            _clock.Now = 60f;
            _loop.Tick();
            _loop.NotifyWaveCleared();
            Assert.That(_loop.Phase, Is.EqualTo(GamePhase.DayEnd));
        }

        [Test]
        public void TestWaveCleared_IgnoredDuringPrep()
        {
            _loop.NotifyWaveCleared();
            Assert.That(_loop.Phase, Is.EqualTo(GamePhase.Prep));
        }

        [Test]
        public void TestPlayerDeath_ToGameOver_Once()
        {
            int playerDiedCount = 0;
            _events.PlayerDied += () => playerDiedCount++;
            _loop.NotifyPlayerDied();
            _loop.NotifyPlayerDied();
            _loop.NotifyPostDestroyed();
            Assert.That(_loop.Phase, Is.EqualTo(GamePhase.GameOver));
            Assert.That(playerDiedCount, Is.EqualTo(1));
            Assert.That(_phases, Is.EqualTo(new[] { GamePhase.GameOver }));
        }

        [Test]
        public void TestPostDestroyed_ToGameOver()
        {
            int postDestroyedCount = 0;
            _events.PostDestroyed += () => postDestroyedCount++;
            _loop.NotifyPostDestroyed();
            Assert.That(_loop.Phase, Is.EqualTo(GamePhase.GameOver));
            Assert.That(postDestroyedCount, Is.EqualTo(1));
        }

        [Test]
        public void TestNextDay_PrepStartsAgain()
        {
            _clock.Now = 60f;
            _loop.Tick();
            _loop.NotifyWaveCleared();
            _loop.BeginNextDay();
            Assert.That(_loop.Phase, Is.EqualTo(GamePhase.Prep));
            Assert.That(_loop.Day, Is.EqualTo(2));
            _clock.Now = 120f;
            _loop.Tick();
            Assert.That(_loop.Phase, Is.EqualTo(GamePhase.Night));
        }

        [Test]
        public void TestBeginNextDay_IgnoredUnlessDayEnd()
        {
            _loop.BeginNextDay();
            Assert.That(_loop.Phase, Is.EqualTo(GamePhase.Prep));
            Assert.That(_loop.Day, Is.EqualTo(1));
        }

        [Test]
        public void TestSecondsInPhase_ResetsOnPhaseChange()
        {
            _clock.Now = 30f;
            Assert.That(_loop.SecondsInPhase, Is.EqualTo(30f));
            _clock.Now = 60f;
            _loop.Tick(); // Night
            Assert.That(_loop.SecondsInPhase, Is.EqualTo(0f));
        }
    }
}
