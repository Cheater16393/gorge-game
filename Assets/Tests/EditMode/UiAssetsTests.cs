using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Gorge.Tests
{
    // Меню как файлы: то, что молча ломается при сборке кодом. Обработчик,
    // добавленный через AddListener из редакторского скрипта, в файл не
    // сохраняется — кнопка выглядит живой и ничего не делает.
    public class UiAssetsTests
    {
        const string MenuScenePath = "Assets/Scenes/MenuScene.unity";
        const string SlicePath = "Assets/Scenes/Slice.unity";
        static readonly string[] UiPrefabs =
        {
            "Assets/Prefabs/UI/PauseMenuCanvas.prefab",
            "Assets/Prefabs/UI/GameOverCanvas.prefab",
        };

        [TestCaseSource(nameof(UiPrefabs))]
        public void PrefabControls_HaveSavedActions(string path)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.NotNull(prefab, path);
            AssertControlsWired(new[] { prefab });
        }

        [Test]
        public void MenuSceneControls_HaveSavedActions()
            => InScene(MenuScenePath, roots => AssertControlsWired(roots));

        [Test]
        public void MenuSceneHover_HasSavedActions()
            => InScene(MenuScenePath, roots =>
            {
                var entries = All<EventTrigger>(roots)
                    .SelectMany(t => t.triggers.Select(e => (t.name, e))).ToList();
                Assert.IsNotEmpty(entries, "подсказки при наведении пропали");
                var dead = entries.Where(x => !Saved(x.e.callback)).Select(x => x.name).Distinct();
                Assert.IsEmpty(dead, "наведение без действия");
            });

        [Test]
        public void MenuScene_UsesNewInputSystemModule()
            => InScene(MenuScenePath, roots =>
            {
                Assert.IsEmpty(All<StandaloneInputModule>(roots),
                    "старый модуль ввода бросает исключения: проект только на Input System");
                var module = All<InputSystemUIInputModule>(roots).SingleOrDefault();
                Assert.NotNull(module, "нет InputSystemUIInputModule");
                Assert.NotNull(module.actionsAsset, "модулю ввода не назначены действия");
                Assert.NotNull(module.leftClick, "нет действия клика");
                Assert.NotNull(module.point, "нет действия указателя");
            });

        [Test]
        public void Scripts_DoNotReadLegacyInput()
        {
            var offenders = Directory.GetFiles("Assets/Scripts", "*.cs", SearchOption.AllDirectories)
                .Where(f => Regex.IsMatch(File.ReadAllText(f), @"(?<![\w.])Input\.(Get|mouse|anyKey)"));
            Assert.IsEmpty(offenders, "UnityEngine.Input выключен в настройках проекта");
        }

        [Test]
        public void Slice_HasMenuPrefabs_AndOldGameOverIsUnlinked()
            => InScene(SlicePath, roots =>
            {
                var sources = roots.Where(PrefabUtility.IsAnyPrefabInstanceRoot)
                    .Select(r => PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(r)).ToList();
                foreach (var path in UiPrefabs.Append("Assets/Prefabs/UI/BootAutoStarter.prefab"))
                    Assert.AreEqual(1, sources.Count(s => s == path), "в Slice нужен ровно один " + path);

                // HudBinder каждый кадр сам включает эту панель, пока ссылка задана.
                var hud = All<MonoBehaviour>(roots).Single(m => m != null && m.GetType().Name == "HudBinder");
                Assert.IsNull(new SerializedObject(hud).FindProperty("gameOverPanel").objectReferenceValue,
                    "старый экран конца игры будет всплывать поверх нового");
            });

        static void AssertControlsWired(IEnumerable<GameObject> roots)
        {
            var controls = All<Button>(roots).Select(b => ((Component)b, (UnityEventBase)b.onClick))
                .Concat(All<Slider>(roots).Select(s => ((Component)s, (UnityEventBase)s.onValueChanged)))
                .Concat(All<Toggle>(roots).Select(t => ((Component)t, (UnityEventBase)t.onValueChanged)))
                .ToList();
            Assert.IsNotEmpty(controls);
            var dead = controls.Where(c => !Saved(c.Item2)).Select(c => c.Item1.name).ToList();
            Assert.IsEmpty(dead, $"без сохранённого действия: {string.Join(", ", dead)}");
        }

        static bool Saved(UnityEventBase e)
        {
            for (var i = 0; i < e.GetPersistentEventCount(); i++)
            {
                var target = e.GetPersistentTarget(i);
                var method = e.GetPersistentMethodName(i);
                if (target != null && e.GetPersistentListenerState(i) != UnityEventCallState.Off
                    && target.GetType().GetMethods().Any(m => m.Name == method))
                    return true;
            }
            return false;
        }

        static IEnumerable<T> All<T>(IEnumerable<GameObject> roots) where T : Component
            => roots.SelectMany(r => r.GetComponentsInChildren<T>(true));

        // Preview-сцена не трогает то, что открыто в редакторе.
        static void InScene(string path, Action<GameObject[]> check)
        {
            var scene = EditorSceneManager.OpenPreviewScene(path);
            try { check(scene.GetRootGameObjects()); }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
    }
}
