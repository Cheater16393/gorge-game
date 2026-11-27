using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif
using UnityEngine.TestTools;
using Gorge.Base;
using Gorge.Combat;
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
        public void TearDown()
        {
            Time.timeScale = 1f;
            // NM уходит в DontDestroyOnLoad и переживает тест — гасим,
            // иначе следующая загрузка сцены получит второй менеджер.
            var nm = Unity.Netcode.NetworkManager.Singleton;
            if (nm != null)
            {
                nm.Shutdown();
                Object.Destroy(nm.gameObject);
            }
        }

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

        // Полная ночь изолированно: ускоряем время, убиваем тварей скриптом,
        // ждём DayEnd и откат в Prep следующего дня.
        [UnityTest]
        public IEnumerator Slice_FullNight_Spawns_Clears_And_Rolls_Day()
        {
            GameLoopRunner runner = null;
            yield return LoadSlice(r => runner = r);

            // Prep 60с -> ~3с реального времени при x20.
            Time.timeScale = 20f;

            float deadline = Time.realtimeSinceStartup + 60f;
            while (runner.Loop.Phase != GamePhase.Night)
            {
                Assert.Less(Time.realtimeSinceStartup, deadline, "Ночь не наступила");
                yield return null;
            }

            int killed = 0;
            while (runner.Loop.Phase == GamePhase.Night)
            {
                Assert.Less(Time.realtimeSinceStartup, deadline, "Ночь не закончилась");
                foreach (var c in Object.FindObjectsByType<Creature>(FindObjectsSortMode.None))
                {
                    if (!c.GetComponent<IDamageable>().Dead)
                    {
                        c.GetComponent<IDamageable>().Damage(9999f);
                        killed++;
                    }
                }
                yield return null;
            }

            Assert.Greater(killed, 0, "Твари не спавнились за ночь");
            Assert.AreEqual(GamePhase.DayEnd, runner.Loop.Phase);

            // Авто-откат в Prep дня 2 (dayEndSeconds в раннере).
            while (runner.Loop.Phase == GamePhase.DayEnd)
            {
                Assert.Less(Time.realtimeSinceStartup, deadline, "День 2 не начался");
                yield return null;
            }
            Assert.AreEqual(GamePhase.Prep, runner.Loop.Phase);
            Assert.AreEqual(2, runner.Loop.Day);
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

            // В сцене есть меню: цикл ждёт старта сессии. Solo() =
            // StartHost без Relay — тест ходит как локальный хост.
            // NetworkBootstrap лежит в Assembly-CSharp: сборка тестов не может
            // на неё ссылаться, поэтому берём компонент по имени.
            var boot = runner.GetComponent("NetworkBootstrap");
            if (boot != null)
            {
                boot.SendMessage("Solo");
                // Риг спавнится после StartHost — даём кадры.
                float deadline = Time.realtimeSinceStartup + 10f;
                while (Object.FindAnyObjectByType<FirstPersonController>() == null)
                {
                    Assert.Less(Time.realtimeSinceStartup, deadline,
                        "Игрок не заспавнился после Solo()");
                    yield return null;
                }
            }
            loaded(runner);
        }
    }
}
