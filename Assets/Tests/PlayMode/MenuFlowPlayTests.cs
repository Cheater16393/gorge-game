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
    // Путь игрока через меню в настоящих сценах. Скрипты меню лежат в
    // Assembly-CSharp, тестовая сборка на неё не ссылается — берём по имени,
    // а кнопки жмём через их сохранённые действия.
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
                "ИГРАТЬ не привела к игре с игроком");
            yield return Frames(5);

            AssertOneCameraOneEar();
            Assert.IsNull(GameObject.Find("MenuPanel"), "старое меню осталось поверх игры");
        }

        [UnityTest]
        public IEnumerator Slice_WithoutMenuChoice_KeepsOldMenuClickable()
        {
            yield return Load("Slice");
            yield return Frames(5);

            Assert.NotNull(GameObject.Find("MenuPanel"), "при запуске из Slice нужно старое меню");
            Assert.AreNotEqual(CursorLockMode.Locked, Cursor.lockState,
                "курсор захвачен — кнопки старого меню нечем нажать");
        }

        [UnityTest]
        public IEnumerator Pause_BlocksInput_AndResumeReturnsIt()
        {
            yield return StartSolo();
            Assert.IsFalse(UiGate.InputBlocked);
            var panel = Child("PauseMenuCanvas", "PausePanel");
            Assert.IsFalse(panel.activeSelf, "пауза не должна быть открыта на старте");

            Call(Component("PauseMenuCanvas", "PauseScreen"), "SetOpen", true);
            Assert.IsTrue(panel.activeSelf);
            Assert.IsTrue(UiGate.InputBlocked, "на паузе ввод игрока должен гаситься");
            Assert.AreEqual(1f, Time.timeScale, "мир на паузе не стоит (кооп)");

            Press("PauseMenuCanvas", "BtnResume");
            Assert.IsFalse(panel.activeSelf);
            Assert.IsFalse(UiGate.InputBlocked, "после «Продолжить» ввод должен вернуться");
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
            Assert.IsFalse(list.activeSelf, "надписи паузы проступают сквозь настройки");

            Press("PauseMenuCanvas", "BtnStBack");
            yield return Frames(2);
            Assert.IsFalse(settings.activeSelf);
            Assert.IsTrue(list.activeSelf, "после «Назад» список паузы не вернулся");
            Assert.IsTrue(UiGate.InputBlocked, "пауза ещё открыта");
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
                Assert.NotNull(tuning, "настройка чувствительности не доходит до управления");
                Assert.AreEqual(2.5f, (float)tuning.GetProperty("Sensitivity").GetValue(null), 0.001f);
            }
            finally { slider.value = before; }
        }

        [UnityTest]
        public IEnumerator Restart_AfterDeath_GivesLiveSessionAgain()
        {
            SetBootMode("Solo");
            yield return Load("Slice");
            yield return Until(() => Players() == 1, "автостарт не поднял игрока");

            Object.FindAnyObjectByType<GameLoopRunner>().NotifyPlayerDied();
            var over = Child("GameOverCanvas", "GameOverPanel");
            yield return Until(() => over.activeSelf, "новый экран конца игры не появился");
            Assert.IsTrue(UiGate.InputBlocked);
            var oldRunner = Object.FindAnyObjectByType<GameLoopRunner>();

            Press("GameOverCanvas", "BtnRestart");
            yield return Until(() =>
            {
                var runner = Object.FindAnyObjectByType<GameLoopRunner>();
                return runner != null && runner != oldRunner && Players() == 1;
            }, "после «Заново» нет игрока в сети");
            yield return Frames(10);

            Assert.AreEqual(1, Object.FindObjectsByType<NetworkManager>(FindObjectsSortMode.None).Length);
            Assert.IsTrue(NetworkManager.Singleton.IsListening, "сеть после «Заново» не поднята");
            Assert.AreEqual(GamePhase.Prep, Object.FindAnyObjectByType<GameLoopRunner>().Phase);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsFalse(UiGate.InputBlocked, "после «Заново» управление осталось выключенным");
            AssertOneCameraOneEar();
        }

        [UnityTest]
        public IEnumerator QuitToMenu_FreesCursor_StopsNetwork_AndPlayWorksAgain()
        {
            yield return StartSolo();
            Call(Component("PauseMenuCanvas", "PauseScreen"), "SetOpen", true);
            Press("PauseMenuCanvas", "BtnQuit");

            yield return Until(() => SceneManager.GetActiveScene().name == "MenuScene", "не вышли в меню");
            yield return Frames(5);
            Assert.IsTrue(NetworkManager.Singleton == null, "сеть продолжает жить в меню");
            Assert.AreEqual(CursorLockMode.None, Cursor.lockState, "в меню курсор должен быть свободен");
            Assert.IsTrue(Cursor.visible);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsFalse(UiGate.InputBlocked);

            Press("MenuCanvas", "BtnPlay");
            yield return Until(() => SceneManager.GetActiveScene().name == "Slice" && Players() == 1,
                "повторный вход в игру не работает");
        }

        // --- helpers ---

        static IEnumerator StartSolo()
        {
            SetBootMode("Solo");
            yield return Load("Slice");
            yield return Until(() => Players() == 1, "автостарт не поднял игрока");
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
            Assert.AreEqual(1, cameras.Count, "камеры: " + string.Join(", ", cameras.Select(c => c.name)));
            Assert.AreEqual(1, Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Count(a => a.enabled));
        }

        // Корень сцены по имени, потомок — на любой глубине, включая выключенных.
        static GameObject Child(string root, string name)
        {
            var go = SceneManager.GetActiveScene().GetRootGameObjects().FirstOrDefault(r => r.name == root);
            Assert.NotNull(go, "в сцене нет " + root);
            var found = go.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name);
            Assert.NotNull(found, $"в {root} нет {name}");
            return found.gameObject;
        }

        static MonoBehaviour Component(string root, string type)
        {
            var c = (MonoBehaviour)Child(root, root).GetComponent(type);
            Assert.NotNull(c, $"на {root} нет {type}");
            return c;
        }

        static void Press(string root, string button)
            => Child(root, button).GetComponent<Button>().onClick.Invoke();

        static void Call(object target, string method, params object[] args)
            => target.GetType().GetMethod(method, BindingFlags.Public | BindingFlags.Instance).Invoke(target, args);

        static void SetBootMode(string mode)
        {
            var type = Type.GetType("Gorge.UI.Menu.BootMode, Assembly-CSharp");
            Assert.NotNull(type, "нет BootMode");
            var property = type.GetProperty("Next");
            property.SetValue(null, Enum.Parse(property.PropertyType, mode));
        }
    }
}
