using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Gorge.Combat;
using Gorge.Core;
using Gorge.Player;
using Object = UnityEngine.Object;

namespace Gorge.Tests
{
    // The player's path through the menu in the real scenes. Menu scripts live
    // in Assembly-CSharp, the test assembly does not reference it — we fetch by
    // name and press buttons through their saved actions.
    public class MenuFlowPlayTests
    {
        [UnitySetUp]
        public IEnumerator SetUp()
        {
            SetBootMode("None");
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            SetBootMode("None");
            Time.timeScale = 1f;
            UiGate.InputBlocked = false;
            var nm = NetworkManager.Singleton;
            if (nm != null)
            {
                nm.Shutdown();
                Object.Destroy(nm.gameObject);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator PlayButton_StartsSoloGame_WithOneCameraAndNoOldMenu()
        {
            yield return Load("MenuScene");
            Press("MenuCanvas", "BtnPlay");

            yield return Until(() => SceneManager.GetActiveScene().name == "Slice" && Players() == 1,
                "PLAY did not lead to a game with a player");
            yield return Frames(5);

            AssertOneCameraOneEar();
            Assert.IsNull(GameObject.Find("MenuPanel"), "old menu stayed on top of the game");
        }

        [UnityTest]
        public IEnumerator Slice_WithoutMenuChoice_KeepsOldMenuClickable()
        {
            yield return Load("Slice");
            yield return Frames(5);

            Assert.NotNull(GameObject.Find("MenuPanel"), "launching from Slice needs the old menu");
            Assert.AreNotEqual(CursorLockMode.Locked, Cursor.lockState,
                "cursor captured — no way to click the old menu's buttons");
        }

        [UnityTest]
        public IEnumerator Pause_BlocksInput_AndResumeReturnsIt()
        {
            yield return StartSolo();
            Assert.IsFalse(UiGate.InputBlocked);
            var panel = Child("PauseMenuCanvas", "PausePanel");
            Assert.IsFalse(panel.activeSelf, "pause must not be open at start");

            Call(Component("PauseMenuCanvas", "PauseScreen"), "SetOpen", true);
            Assert.IsTrue(panel.activeSelf);
            Assert.IsTrue(UiGate.InputBlocked, "player input must be suppressed during pause");
            Assert.AreEqual(1f, Time.timeScale, "the world does not freeze on pause (co-op)");

            Press("PauseMenuCanvas", "BtnResume");
            Assert.IsFalse(panel.activeSelf);
            Assert.IsFalse(UiGate.InputBlocked, "input must return after Resume");
        }

        [UnityTest]
        public IEnumerator PauseSettings_HideThePauseList_AndBackRestoresIt()
        {
            yield return StartSolo();
            var list = Child("PauseMenuCanvas", "PausePanel");
            var settings = Child("PauseMenuCanvas", "SettingsPanel");
            Call(Component("PauseMenuCanvas", "PauseScreen"), "SetOpen", true);

            Press("PauseMenuCanvas", "BtnSettings");
            yield return Frames(2);
            Assert.IsTrue(settings.activeSelf);
            Assert.IsFalse(list.activeSelf, "pause labels bleed through the settings");

            Press("PauseMenuCanvas", "BtnStBack");
            yield return Frames(2);
            Assert.IsFalse(settings.activeSelf);
            Assert.IsTrue(list.activeSelf, "the pause list did not return after Back");
            Assert.IsTrue(UiGate.InputBlocked, "pause still open");
        }

        [UnityTest]
        public IEnumerator SensitivitySlider_ReachesPlayerControls()
        {
            yield return StartSolo();
            Press("PauseMenuCanvas", "BtnSettings");
            yield return null;
            var slider = Child("PauseMenuCanvas", "Sensitivity").GetComponent<Slider>();
            var before = slider.value;
            try
            {
                slider.value = 2.5f;
                var tuning = Type.GetType("Gorge.Core.LookTuning, Gorge.Core");
                Assert.NotNull(tuning, "sensitivity setting does not reach the controls");
                Assert.AreEqual(2.5f, (float)tuning.GetProperty("Sensitivity").GetValue(null), 0.001f);
            }
            finally { slider.value = before; }
        }

        [UnityTest]
        public IEnumerator Restart_AfterDeath_GivesLiveSessionAgain()
        {
            SetBootMode("Solo");
            yield return Load("Slice");
            yield return Until(() => Players() == 1, "autostart did not raise the player");

            Object.FindAnyObjectByType<GameLoopRunner>().NotifyPlayerDied();
            var over = Child("GameOverCanvas", "GameOverPanel");
            yield return Until(() => over.activeSelf, "the new game over screen did not appear");
            Assert.IsTrue(UiGate.InputBlocked);
            var oldRunner = Object.FindAnyObjectByType<GameLoopRunner>();

            Press("GameOverCanvas", "BtnRestart");
            yield return Until(() =>
            {
                var runner = Object.FindAnyObjectByType<GameLoopRunner>();
                return runner != null && runner != oldRunner && Players() == 1;
            }, "no player in the network after Restart");
            yield return Frames(10);

            Assert.AreEqual(1, Object.FindObjectsByType<NetworkManager>(FindObjectsSortMode.None).Length);
            Assert.IsTrue(NetworkManager.Singleton.IsListening, "network not up after Restart");
            Assert.AreEqual(GamePhase.Prep, Object.FindAnyObjectByType<GameLoopRunner>().Phase);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsFalse(UiGate.InputBlocked, "controls stayed disabled after Restart");
            AssertOneCameraOneEar();
        }

        [UnityTest]
        public IEnumerator QuitToMenu_FreesCursor_StopsNetwork_AndPlayWorksAgain()
        {
            yield return StartSolo();
            Call(Component("PauseMenuCanvas", "PauseScreen"), "SetOpen", true);
            Press("PauseMenuCanvas", "BtnQuit");

            yield return Until(() => SceneManager.GetActiveScene().name == "MenuScene", "did not exit to menu");
            yield return Frames(5);
            Assert.IsTrue(NetworkManager.Singleton == null, "network keeps living in the menu");
            Assert.AreEqual(CursorLockMode.None, Cursor.lockState, "cursor must be free in the menu");
            Assert.IsTrue(Cursor.visible);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsFalse(UiGate.InputBlocked);

            Press("MenuCanvas", "BtnPlay");
            yield return Until(() => SceneManager.GetActiveScene().name == "Slice" && Players() == 1,
                "re-entering the game does not work");
        }

        // --- helpers ---

        static IEnumerator StartSolo()
        {
            SetBootMode("Solo");
            yield return Load("Slice");
            yield return Until(() => Players() == 1, "autostart did not raise the player");
            yield return Frames(3);
        }

        static IEnumerator Load(string scene)
        {
            SceneManager.LoadScene(scene);
            yield return null;
            yield return null;
        }

        static IEnumerator Frames(int n)
        {
            for (var i = 0; i < n; i++) yield return null;
        }

        static IEnumerator Until(Func<bool> done, string what)
        {
            var deadline = Time.realtimeSinceStartup + 15f;
            while (!done())
            {
                Assert.Less(Time.realtimeSinceStartup, deadline, what);
                yield return null;
            }
        }

        static int Players() => Object.FindObjectsByType<FirstPersonController>(FindObjectsSortMode.None).Length;

        static void AssertOneCameraOneEar()
        {
            var cameras = Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).Where(c => c.enabled).ToList();
            Assert.AreEqual(1, cameras.Count, "cameras: " + string.Join(", ", cameras.Select(c => c.name)));
            Assert.AreEqual(1, Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Count(a => a.enabled));
        }

        // Scene root by name, descendant at any depth, including disabled.
        static GameObject Child(string root, string name)
        {
            var go = SceneManager.GetActiveScene().GetRootGameObjects().FirstOrDefault(r => r.name == root);
            Assert.NotNull(go, "no " + root + " in the scene");
            var found = go.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name);
            Assert.NotNull(found, $"no {name} in {root}");
            return found.gameObject;
        }

        static MonoBehaviour Component(string root, string type)
        {
            var c = (MonoBehaviour)Child(root, root).GetComponent(type);
            Assert.NotNull(c, $"no {type} on {root}");
            return c;
        }

        static void Press(string root, string button)
            => Child(root, button).GetComponent<Button>().onClick.Invoke();

        static void Call(object target, string method, params object[] args)
            => target.GetType().GetMethod(method, BindingFlags.Public | BindingFlags.Instance).Invoke(target, args);

        static void SetBootMode(string mode)
        {
            var type = Type.GetType("Gorge.UI.Menu.BootMode, Assembly-CSharp");
            Assert.NotNull(type, "no BootMode");
            var property = type.GetProperty("Next");
            property.SetValue(null, Enum.Parse(property.PropertyType, mode));
        }
    }
}
