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
    // Task 8: smoke — the Slice scene loads, key components in place,
    // player death and post death end the run.
    public class SliceSmokeTest
    {
        const string ScenePath = "Assets/Scenes/Slice.unity";

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            // NM goes to DontDestroyOnLoad and outlives the test — shut it down,
            // otherwise the next scene load gets a second manager.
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

            Assert.NotNull(Object.FindAnyObjectByType<WaveRunner>(), "WaveRunner not found");
            Assert.NotNull(Object.FindAnyObjectByType<PostObjective>(), "PostObjective not found");
            Assert.NotNull(Object.FindAnyObjectByType<FirstPersonController>(), "FirstPersonController not found");
            Assert.AreEqual(GamePhase.Prep, runner.Loop.Phase);

            runner.Loop.NotifyPlayerDied();
            Assert.AreEqual(GamePhase.GameOver, runner.Loop.Phase);
            Assert.AreEqual(0f, Time.timeScale, "Simulation must be halted after GameOver");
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

        // A full night in isolation: speed up time, kill creatures by script,
        // await DayEnd and rollback into next day's Prep.
        [UnityTest]
        public IEnumerator Slice_FullNight_Spawns_Clears_And_Rolls_Day()
        {
            GameLoopRunner runner = null;
            yield return LoadSlice(r => runner = r);

            // Prep 60s -> ~3s real time at x20.
            Time.timeScale = 20f;

            float deadline = Time.realtimeSinceStartup + 60f;
            while (runner.Loop.Phase != GamePhase.Night)
            {
                Assert.Less(Time.realtimeSinceStartup, deadline, "Night never came");
                yield return null;
            }

            int killed = 0;
            while (runner.Loop.Phase == GamePhase.Night)
            {
                Assert.Less(Time.realtimeSinceStartup, deadline, "Night never ended");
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

            Assert.Greater(killed, 0, "No creatures spawned during the night");
            Assert.AreEqual(GamePhase.DayEnd, runner.Loop.Phase);

            // Auto-rollback into day 2 Prep (dayEndSeconds in the runner).
            while (runner.Loop.Phase == GamePhase.DayEnd)
            {
                Assert.Less(Time.realtimeSinceStartup, deadline, "Day 2 never started");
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
            Assert.NotNull(runner, "GameLoopRunner not found in the scene");

            // The scene has a menu: the loop waits for session start. Solo() =
            // StartHost without Relay — the test runs as a local host.
            // NetworkBootstrap lives in Assembly-CSharp: the test assembly cannot
            // reference it, so the component is fetched by name.
            var boot = runner.GetComponent("NetworkBootstrap");
            if (boot != null)
            {
                boot.SendMessage("Solo");
                // The rig spawns after StartHost — give it frames.
                float deadline = Time.realtimeSinceStartup + 10f;
                while (Object.FindAnyObjectByType<FirstPersonController>() == null)
                {
                    Assert.Less(Time.realtimeSinceStartup, deadline,
                        "Player did not spawn after Solo()");
                    yield return null;
                }
            }
            loaded(runner);
        }
    }
}
