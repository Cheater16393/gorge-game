using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif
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
            GameLoopRunner runner = null;
            yield return LoadSlice(r => runner = r);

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
            GameLoopRunner runner = null;
            yield return LoadSlice(r => runner = r);

            runner.Loop.NotifyPostDestroyed();
            Assert.AreEqual(GamePhase.GameOver, runner.Loop.Phase);
            Assert.AreEqual(0f, Time.timeScale);
        }

        static IEnumerator LoadSlice(System.Action<GameLoopRunner> loaded)
        {
#if UNITY_EDITOR
            EditorSceneManager.LoadSceneInPlayMode(ScenePath,
                new LoadSceneParameters(LoadSceneMode.Single));
#else
            SceneManager.LoadScene(ScenePath);
#endif
            yield return null;
            yield return null;

            var runner = Object.FindAnyObjectByType<GameLoopRunner>();
            Assert.NotNull(runner, "GameLoopRunner не найден в сцене");
            loaded(runner);
        }
    }
}
