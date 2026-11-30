#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using TMPro;
using Gorge.UI.Menu;
using Gorge.Core;

// Строит UI-префабы для вставки в игровую сцену Slice (вставляет Claude):
//   Assets/Prefabs/UI/PauseMenuCanvas.prefab
//   Assets/Prefabs/UI/GameOverCanvas.prefab
//   Assets/Prefabs/UI/BootAutoStarter.prefab
// Префабы самодостаточны: ищут зависимости сами, ручного связывания нет.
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
        Txt(panel.transform, "Title", "ПАУЗА", 44, new Vector2(0, 140));
        Btn(panel.transform, "BtnResume", "ПРОДОЛЖИТЬ", new Vector2(0, 40), pause.OnResume);
        Btn(panel.transform, "BtnSettings", "НАСТРОЙКИ", new Vector2(0, -30), pause.OnSettings);
        Btn(panel.transform, "BtnQuit", "ВЫЙТИ В МЕНЮ", new Vector2(0, -100), pause.OnQuitToMenu);
        // подпанель настроек: заглушка-указание (полная — в MenuScene); здесь минимум
        var sp = Panel(root.transform, "SettingsPanel", new Color(0, 0, 0, 0.9f));
        Txt(sp.transform, "StTitle", "НАСТРОЙКИ", 40, new Vector2(0, 140));
        Txt(sp.transform, "StNote", "громкость и экран — в главном меню", 20, new Vector2(0, 80));
        var back = Btn(sp.transform, "BtnStBack", "НАЗАД", new Vector2(0, -60), null);
        back.onClick.AddListener(() => sp.SetActive(false));
        sp.SetActive(false);
        panel.SetActive(false);
        SetF(pause, "panel", panel);
        SetF(pause, "settingsPanel", sp);
        SavePrefab(root, "Assets/Prefabs/UI/PauseMenuCanvas.prefab");
    }

    static void BuildGameOver()
    {
        var root = CanvasRoot("GameOverCanvas");
        var over = root.AddComponent<GameOverScreen>();
        var hook = root.AddComponent<GameOverHook>();
        var panel = Panel(root.transform, "GameOverPanel", new Color(0, 0, 0, 0.85f));
        var outcome = Txt(panel.transform, "Outcome", "ИГРА ОКОНЧЕНА", 52, new Vector2(0, 180));
        var stats = Txt(panel.transform, "Stats", "", 26, new Vector2(0, 60));
        Btn(panel.transform, "BtnRestart", "ЗАНОВО", new Vector2(0, -80), over.OnRestart);
        Btn(panel.transform, "BtnQuit", "В МЕНЮ", new Vector2(0, -150), over.OnQuitToMenu);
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
        if (onClick != null) btn.onClick.AddListener(onClick);
        return btn;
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
