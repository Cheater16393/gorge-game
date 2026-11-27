using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor.SceneManagement;
using UnityEngine.TestTools;
using Gorge.Base;
using Gorge.Core;
using Gorge.Creatures;
using Gorge.Player;

namespace Gorge.Tests
{
    // Task 8: смоук — сцена Slice грузится, ключевые компоненты на месте,
    // смерть игрока и гибель поста завершают забег.
    public class SliceSmokeTest
    {
        const string ScenePath = "Assets/Scenes/Slice.unity";

        [TearDown]
        public void TearDown() => Time.timeScale = 1f;

        [UnityTest]
        public IEnumerator Slice_Loads_And_PlayerDied_Ends_Run()
        {
            var runner = yield return LoadSlice();

            Assert.NotNull(Object.FindAnyObjectByType<WaveRunner>(), "WaveRunner не найден");
            Assert.NotNull(Object.FindAnyObjectByType<PostObjective>(), "PostObjective не найден");
            Assert.NotNull(Object.FindAnyObjectByType<FirstPersonController>(), "FirstPersonController не найден");
            Assert.AreEqual(GamePhase.Prep, runner.Loop.Phase);

            runner.Loop.NotifyPlayerDied();
            Assert.AreEqual(GamePhase.GameOver, runner.Loop.Phase);
            Assert.AreEqual(0f, Time.timeScale, "Симуляция должна стоять после GameOver");
        }

        [UnityTest]
        public IEnumerator Slice_Loads_And_PostDestroyed_Ends_Run()
        {
            var runner = yield return LoadSlice();

            runner.Loop.NotifyPostDestroyed();
            Assert.AreEqual(GamePhase.GameOver, runner.Loop.Phase);
            Assert.AreEqual(0f, Time.timeScale);
        }

        IEnumerator LoadSlice()
        {
            EditorSceneManager.LoadSceneInPlayMode(ScenePath,
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            yield return null;

            var runner = Object.FindAnyObjectByType<GameLoopRunner>();
            Assert.NotNull(runner, "GameLoopRunner не найден в сцене");
            yield return runner;
        }
    }
}
