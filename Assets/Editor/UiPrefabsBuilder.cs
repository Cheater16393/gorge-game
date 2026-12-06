#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.Events;
using TMPro;
using Gorge.UI.Menu;
using Gorge.Core;

// Builds UI prefabs for insertion into the Slice game scene (Claude inserts):
//   Assets/Prefabs/UI/PauseMenuCanvas.prefab
//   Assets/Prefabs/UI/GameOverCanvas.prefab
//   Assets/Prefabs/UI/BootAutoStarter.prefab
// The prefabs are self-sufficient: they find their dependencies themselves, no manual binding.
public static class UiPrefabsBuilder
{
    public static string Build()
    {
        System.IO.Directory.CreateDirectory("Assets/Prefabs/UI");
        BuildBoot();
        BuildPause();
        BuildGameOver();
        AssetDatabase.SaveAssets();
        return "ui prefabs built";
    }

    static void BuildBoot()
    {
        var root = new GameObject("BootAutoStarter");
        root.AddComponent<Gorge.Net.BootAutoStarter>();
        SavePrefab(root, "Assets/Prefabs/UI/BootAutoStarter.prefab");
    }

    static void BuildPause()
    {
        var root = CanvasRoot("PauseMenuCanvas");
        var pause = root.AddComponent<PauseScreen>();
        var panel = Panel(root.transform, "PausePanel", new Color(0, 0, 0, 0.75f));
        Txt(panel.transform, "Title", "PAUSE", 44, new Vector2(0, 140));
        Btn(panel.transform, "BtnResume", "RESUME", new Vector2(0, 40), pause.OnResume);
        Btn(panel.transform, "BtnSettings", "SETTINGS", new Vector2(0, -30), pause.OnSettings);
        Btn(panel.transform, "BtnQuit", "QUIT TO MENU", new Vector2(0, -100), pause.OnQuitToMenu);
        // settings sub-panel: the same four controls as in the main menu;
        // SettingsScreen without a ScreenManager hides the panel itself (screens == null)
        var sp = Panel(root.transform, "SettingsPanel", new Color(0, 0, 0, 0.92f));
        var stScreen = sp.AddComponent<SettingsScreen>();
        Txt(sp.transform, "StTitle", "SETTINGS", 40, new Vector2(0, 220));
        var vol = SliderRow(sp.transform, "Volume", "VOLUME", new Vector2(0, 110), 0f, 1f);
        UnityEventTools.AddPersistentListener(vol.onValueChanged, stScreen.OnVolumeChanged);
        SetF(stScreen, "volumeSlider", vol);
        var sens = SliderRow(sp.transform, "Sensitivity", "MOUSE SENSITIVITY", new Vector2(0, 10), 0.2f, 3f);
        UnityEventTools.AddPersistentListener(sens.onValueChanged, stScreen.OnSensitivityChanged);
        SetF(stScreen, "sensitivitySlider", sens);
        var fs = ToggleRow(sp.transform, "Fullscreen", "FULLSCREEN", new Vector2(0, -70));
        UnityEventTools.AddPersistentListener(fs.onValueChanged, stScreen.OnFullscreenChanged);
        SetF(stScreen, "fullscreenToggle", fs);
        var sh = ToggleRow(sp.transform, "Shadows", "SHADOWS", new Vector2(0, -130));
        UnityEventTools.AddPersistentListener(sh.onValueChanged, stScreen.OnShadowsChanged);
        SetF(stScreen, "shadowsToggle", sh);
        Btn(sp.transform, "BtnStBack", "BACK", new Vector2(0, -230), stScreen.OnBack);
        sp.SetActive(false);
        panel.SetActive(false);
        SetF(pause, "panel", panel);
        SetF(pause, "settingsPanel", sp);
        SavePrefab(root, "Assets/Prefabs/UI/PauseMenuCanvas.prefab");
    }

    static void BuildGameOver()
    {
        var root = CanvasRoot("GameOverCanvas");
        root.GetComponent<Canvas>().sortingOrder = 60; // above pause
        var over = root.AddComponent<GameOverScreen>();
        var hook = root.AddComponent<GameOverHook>();
        var panel = Panel(root.transform, "GameOverPanel", new Color(0, 0, 0, 0.85f));
        var outcome = Txt(panel.transform, "Outcome", "GAME OVER", 52, new Vector2(0, 180));
        var stats = Txt(panel.transform, "Stats", "", 26, new Vector2(0, 60));
        Btn(panel.transform, "BtnRestart", "RESTART", new Vector2(0, -80), over.OnRestart);
        Btn(panel.transform, "BtnQuit", "TO MENU", new Vector2(0, -150), over.OnQuitToMenu);
        panel.SetActive(false);
        SetF(over, "panel", panel);
        SetF(over, "outcomeText", outcome);
        SetF(over, "statsText", stats);
        SetF(hook, "screen", over);
        SavePrefab(root, "Assets/Prefabs/UI/GameOverCanvas.prefab");
    }

    // --- helpers ---
    static GameObject CanvasRoot(string name)
    {
        var go = new GameObject(name);
        var c = go.AddComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 50;
        var sc = go.AddComponent<CanvasScaler>();
        sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sc.referenceResolution = new Vector2(1920, 1080);
        go.AddComponent<GraphicRaycaster>();
        return go;
    }

    static GameObject Panel(Transform parent, string name, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        var img = go.AddComponent<Image>();
        img.color = color;
        return go;
    }

    static TextMeshProUGUI Txt(Transform parent, string name, string content, float size, Vector2 pos)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f); rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(900, size * 1.5f);
        var t = go.AddComponent<TextMeshProUGUI>();
        t.text = content;
        t.fontSize = size;
        t.alignment = TextAlignmentOptions.Center;
        t.color = new Color(1, 1, 1, 0.88f);
        return t;
    }

    static Button Btn(Transform parent, string name, string label, Vector2 pos, UnityEngine.Events.UnityAction onClick)
    {
        var t = Txt(parent, name, label, 30, pos);
        var btn = t.gameObject.AddComponent<Button>();
        btn.targetGraphic = t;
        var colors = btn.colors;
        colors.normalColor = new Color(1, 1, 1, 0.65f);
        colors.highlightedColor = Color.white;
        colors.pressedColor = new Color(1f, 0.85f, 0.6f);
        colors.fadeDuration = 0.08f;
        btn.colors = colors;
        // AddListener from the editor does not persist to file — persistent only.
        if (onClick != null) UnityEventTools.AddPersistentListener(btn.onClick, onClick);
        return btn;
    }

    static GameObject Centered(string name, Transform parent, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f); rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return go;
    }

    static void Fill(GameObject go, Transform parent)
    {
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
    }

    static Slider SliderRow(Transform parent, string name, string label, Vector2 pos, float min, float max)
    {
        var lt = Txt(parent, name + "Label", label, 22, pos + new Vector2(0, 24));
        lt.alignment = TextAlignmentOptions.Center;
        var row = Centered(name, parent, pos + new Vector2(0, -16), new Vector2(420, 20));
        var bg = new GameObject("Background", typeof(RectTransform));
        Fill(bg, row.transform);
        bg.AddComponent<Image>().color = new Color(1, 1, 1, 0.12f);
        var fillArea = new GameObject("Fill Area", typeof(RectTransform));
        Fill(fillArea, row.transform);
        var fill = new GameObject("Fill", typeof(RectTransform));
        Fill(fill, fillArea.transform);
        fill.AddComponent<Image>().color = new Color(1, 1, 1, 0.75f);
        var handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
        Fill(handleArea, row.transform);
        var handle = new GameObject("Handle", typeof(RectTransform));
        handle.transform.SetParent(handleArea.transform, false);
        handle.GetComponent<RectTransform>().sizeDelta = new Vector2(14, 28);
        handle.AddComponent<Image>().color = Color.white;
        var slider = row.AddComponent<Slider>();
        slider.fillRect = fill.GetComponent<RectTransform>();
        slider.handleRect = handle.GetComponent<RectTransform>();
        slider.targetGraphic = handle.GetComponent<Image>();
        slider.minValue = min;
        slider.maxValue = max;
        return slider;
    }

    // pos — centre of the 'box + label' group; box on the left, label centred
    static Toggle ToggleRow(Transform parent, string name, string label, Vector2 pos)
    {
        var row = Centered(name, parent, pos + new Vector2(-120, 0), new Vector2(32, 32));
        var lt = Txt(parent, name + "Label", label, 22, pos + new Vector2(40, 0));
        lt.alignment = TextAlignmentOptions.Center;
        lt.GetComponent<RectTransform>().sizeDelta = new Vector2(400, 40);
        var bg = new GameObject("Background", typeof(RectTransform));
        Fill(bg, row.transform);
        bg.AddComponent<Image>().color = new Color(1, 1, 1, 0.12f);
        var check = new GameObject("Checkmark", typeof(RectTransform));
        check.transform.SetParent(bg.transform, false);
        var crt = check.GetComponent<RectTransform>();
        crt.anchorMin = new Vector2(0.15f, 0.15f); crt.anchorMax = new Vector2(0.85f, 0.85f);
        crt.offsetMin = Vector2.zero; crt.offsetMax = Vector2.zero;
        check.AddComponent<Image>().color = Color.white;
        var toggle = row.AddComponent<Toggle>();
        toggle.graphic = check.GetComponent<Image>();
        toggle.targetGraphic = bg.GetComponent<Image>();
        return toggle;
    }

    static void SetF(object target, string field, object value)
    {
        var f = target.GetType().GetField(field,
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (f != null) f.SetValue(target, value);
        else Debug.LogError("UiPrefabsBuilder: no field " + field);
    }

    static void SavePrefab(GameObject root, string path)
    {
        PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
    }
}
#endif
