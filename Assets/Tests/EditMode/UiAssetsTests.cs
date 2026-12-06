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
    // The menu as files: what silently breaks when assembled in code. A handler
    // added via AddListener from an editor script is not saved to file — the
    // button looks alive and does nothing.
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
                Assert.IsNotEmpty(entries, "hover hints are gone");
                var dead = entries.Where(x => !Saved(x.e.callback)).Select(x => x.name).Distinct();
                Assert.IsEmpty(dead, "hover without action");
            });

        [Test]
        public void MenuScene_UsesNewInputSystemModule()
            => InScene(MenuScenePath, roots =>
            {
                Assert.IsEmpty(All<StandaloneInputModule>(roots),
                    "the old input module throws exceptions: the project is Input System only");
                var module = All<InputSystemUIInputModule>(roots).SingleOrDefault();
                Assert.NotNull(module, "no InputSystemUIInputModule");
                Assert.NotNull(module.actionsAsset, "input module has no actions assigned");
                Assert.NotNull(module.leftClick, "no click action");
                Assert.NotNull(module.point, "no pointer action");
            });

        [Test]
        public void Scripts_DoNotReadLegacyInput()
        {
            var offenders = Directory.GetFiles("Assets/Scripts", "*.cs", SearchOption.AllDirectories)
                .Where(f => Regex.IsMatch(File.ReadAllText(f), @"(?<![\w.])Input\.(Get|mouse|anyKey)"));
            Assert.IsEmpty(offenders, "UnityEngine.Input is disabled in project settings");
        }

        [Test]
        public void Slice_HasMenuPrefabs_AndOldGameOverIsUnlinked()
            => InScene(SlicePath, roots =>
            {
                var sources = roots.Where(PrefabUtility.IsAnyPrefabInstanceRoot)
                    .Select(r => PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(r)).ToList();
                foreach (var path in UiPrefabs.Append("Assets/Prefabs/UI/BootAutoStarter.prefab"))
                    Assert.AreEqual(1, sources.Count(s => s == path), "Slice needs exactly one " + path);

                // HudBinder enables this panel itself every frame while the reference is set.
                var hud = All<MonoBehaviour>(roots).Single(m => m != null && m.GetType().Name == "HudBinder");
                Assert.IsNull(new SerializedObject(hud).FindProperty("gameOverPanel").objectReferenceValue,
                    "the old game over screen would pop over the new one");
            });

        static void AssertControlsWired(IEnumerable<GameObject> roots)
        {
            var controls = All<Button>(roots).Select(b => ((Component)b, (UnityEventBase)b.onClick))
                .Concat(All<Slider>(roots).Select(s => ((Component)s, (UnityEventBase)s.onValueChanged)))
                .Concat(All<Toggle>(roots).Select(t => ((Component)t, (UnityEventBase)t.onValueChanged)))
                .ToList();
            Assert.IsNotEmpty(controls);
            var dead = controls.Where(c => !Saved(c.Item2)).Select(c => c.Item1.name).ToList();
            Assert.IsEmpty(dead, $"without a saved action: {string.Join(", ", dead)}");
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

        // The preview scene does not touch what is open in the editor.
        static void InScene(string path, Action<GameObject[]> check)
        {
            var scene = EditorSceneManager.OpenPreviewScene(path);
            try { check(scene.GetRootGameObjects()); }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
    }
}
