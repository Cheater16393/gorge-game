#if UNITY_EDITOR
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using TMPro;
using Gorge.UI.Menu;

// Строит MenuScene программно: камера, канвас, экраны, кнопки в стиле TLOU.
// Пересоздаёт с нуля — идемпотентно, можно гонять при правках.
public static class MenuSceneBuilder
{
    const string ScenePath = "Assets/Scenes/MenuScene.unity";

    public static string Build()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Камера и свет-заглушка (постановка — задача Claude после мира)
        var camGo = new GameObject("MenuCamera");
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.05f, 0.06f, 0.08f);
        camGo.AddComponent<AudioListener>();
        camGo.transform.position = new Vector3(0, 1.5f, -10);
        var lightGo = new GameObject("MenuLight");
        var lt = lightGo.AddComponent<Light>();
        lt.type = LightType.Directional;
        lt.intensity = 0.5f;
        lightGo.transform.rotation = Quaternion.Euler(50, -30, 0);

        // Настройки приложения
        new GameObject("SettingsApplier").AddComponent<SettingsApplier>();

        // EventSystem
        var es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        AddInputModule(es);

        // Canvas
        var canvasGo = new GameObject("MenuCanvas");
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        canvasGo.AddComponent<GraphicRaycaster>();
        var screens = canvasGo.AddComponent<ScreenManager>();

        // Затемнение поверх всего
        var fadeGo = MakeUIObject("FadeImage", canvasGo.transform);
        Stretch(fadeGo.GetComponent<RectTransform>());
        var fadeImg = fadeGo.AddComponent<Image>();
        fadeImg.color = new Color(0, 0, 0, 0);
        fadeImg.raycastTarget = false;
        fadeGo.SetActive(false);
        var loaderGo = new GameObject("MenuLoader");
        var loader = loaderGo.AddComponent<MenuLoader>();
        SetField(loader, "fadeImage", fadeImg);

        // Шрифт Inter если есть, иначе дефолт TMP
        TMP_FontAsset font = null;
        foreach (var guid in AssetDatabase.FindAssets("t:TMP_FontAsset Inter"))
        {
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(guid));
            if (font != null) break;
        }

        // === Главное меню ===
        var main = MakeUIObject("MainMenu", canvasGo.transform);
        Stretch(main.GetComponent<RectTransform>());
        var mainScreen = main.AddComponent<MainMenuScreen>();
        SetField(mainScreen, "screens", screens);
        SetField(mainScreen, "loader", loader);

        var title = MakeText("Title", main.transform, "GORGE", font, 96, new Vector2(160, -120), TextAlignmentOptions.Left);
        title.color = new Color(1, 1, 1, 0.9f);

        var desc = MakeText("Description", main.transform, "", font, 22, new Vector2(160, -560), TextAlignmentOptions.Left);
        desc.color = new Color(1, 1, 1, 0.55f);
        SetField(mainScreen, "descriptionText", desc);

        MakeMenuButton(main.transform, "BtnPlay", "ИГРАТЬ", font, new Vector2(160, -300),
            mainScreen.OnPlay, mainScreen.DescribePlay, mainScreen.DescribeClear);
        MakeMenuButton(main.transform, "BtnMultiplayer", "МУЛЬТИПЛЕЕР", font, new Vector2(160, -380),
            mainScreen.OnMultiplayer, mainScreen.DescribeMultiplayer, mainScreen.DescribeClear);
        MakeMenuButton(main.transform, "BtnSettings", "НАСТРОЙКИ", font, new Vector2(160, -460),
            mainScreen.OnSettings, mainScreen.DescribeSettings, mainScreen.DescribeClear);
        MakeMenuButton(main.transform, "BtnQuit", "ВЫХОД", font, new Vector2(160, -820),
            mainScreen.OnQuit, mainScreen.DescribeQuit, mainScreen.DescribeClear);

        // === Мультиплеер ===
        var mp = MakeUIObject("Multiplayer", canvasGo.transform);
        Stretch(mp.GetComponent<RectTransform>());
        var mpScreen = mp.AddComponent<MultiplayerScreen>();
        SetField(mpScreen, "screens", screens);
        SetField(mpScreen, "loader", loader);
        MakeText("MpTitle", mp.transform, "МУЛЬТИПЛЕЕР", font, 48, new Vector2(160, -120), TextAlignmentOptions.Left);

        var inputGo = MakeUIObject("JoinCodeInput", mp.transform);
        var inputRect = inputGo.GetComponent<RectTransform>();
        inputRect.anchorMin = new Vector2(0, 1); inputRect.anchorMax = new Vector2(0, 1);
        inputRect.pivot = new Vector2(0, 1);
        inputRect.anchoredPosition = new Vector2(160, -380);
        inputRect.sizeDelta = new Vector2(420, 56);
        var inputImg = inputGo.AddComponent<Image>();
        inputImg.color = new Color(1, 1, 1, 0.08f);
        var input = inputGo.AddComponent<TMP_InputField>();
        var inputText = MakeText("Text", inputGo.transform, "", font, 26, Vector2.zero, TextAlignmentOptions.Left);
        var itr = inputText.GetComponent<RectTransform>();
        Stretch(itr); itr.offsetMin = new Vector2(16, 0); itr.offsetMax = new Vector2(-16, 0);
        var ph = MakeText("Placeholder", inputGo.transform, "код комнаты", font, 26, Vector2.zero, TextAlignmentOptions.Left);
        ph.color = new Color(1, 1, 1, 0.3f);
        var phr = ph.GetComponent<RectTransform>();
        Stretch(phr); phr.offsetMin = new Vector2(16, 0); phr.offsetMax = new Vector2(-16, 0);
        input.textComponent = inputText;
        input.placeholder = ph;
        SetField(mpScreen, "joinCodeInput", input);

        var status = MakeText("Status", mp.transform, "", font, 22, new Vector2(160, -460), TextAlignmentOptions.Left);
        status.color = new Color(1f, 0.6f, 0.5f, 0.9f);
        SetField(mpScreen, "statusText", status);

        MakeMenuButton(mp.transform, "BtnHost", "СОЗДАТЬ ИГРУ", font, new Vector2(160, -240),
            mpScreen.OnHost, null, null);
        MakeMenuButton(mp.transform, "BtnJoin", "ПОДКЛЮЧИТЬСЯ", font, new Vector2(160, -540),
            mpScreen.OnJoin, null, null);
        MakeMenuButton(mp.transform, "BtnMpBack", "НАЗАД", font, new Vector2(160, -820),
            mpScreen.OnBack, null, null);
        mp.SetActive(false);

        // === Настройки ===
        var st = MakeUIObject("Settings", canvasGo.transform);
        Stretch(st.GetComponent<RectTransform>());
        var stScreen = st.AddComponent<SettingsScreen>();
        SetField(stScreen, "screens", screens);
        MakeText("StTitle", st.transform, "НАСТРОЙКИ", font, 48, new Vector2(160, -120), TextAlignmentOptions.Left);

        var volSlider = MakeSliderRow(st.transform, "Volume", "ГРОМКОСТЬ", font, new Vector2(160, -240), 0f, 1f);
        UnityEventTools.AddPersistentListener(volSlider.onValueChanged, stScreen.OnVolumeChanged);
        SetField(stScreen, "volumeSlider", volSlider);
        var sensSlider = MakeSliderRow(st.transform, "Sensitivity", "ЧУВСТВИТЕЛЬНОСТЬ МЫШИ", font, new Vector2(160, -340), 0.2f, 3f);
        UnityEventTools.AddPersistentListener(sensSlider.onValueChanged, stScreen.OnSensitivityChanged);
        SetField(stScreen, "sensitivitySlider", sensSlider);
        var fsToggle = MakeToggleRow(st.transform, "Fullscreen", "ПОЛНЫЙ ЭКРАН", font, new Vector2(160, -440));
        UnityEventTools.AddPersistentListener(fsToggle.onValueChanged, stScreen.OnFullscreenChanged);
        SetField(stScreen, "fullscreenToggle", fsToggle);
        var shToggle = MakeToggleRow(st.transform, "Shadows", "ТЕНИ", font, new Vector2(160, -520));
        UnityEventTools.AddPersistentListener(shToggle.onValueChanged, stScreen.OnShadowsChanged);
        SetField(stScreen, "shadowsToggle", shToggle);

        MakeMenuButton(st.transform, "BtnStBack", "НАЗАД", font, new Vector2(160, -820),
            stScreen.OnBack, null, null);
        st.SetActive(false);

        // Переупорядочить: затемнение последним в канвасе
        fadeGo.transform.SetAsLastSibling();

        EditorSceneManager.SaveScene(scene, ScenePath);
        return "MenuScene built: " + ScenePath;
    }

    // --- helpers ---

    // Проект только на Input System: StandaloneInputModule бросает
    // исключения. Действия — тот же стандартный набор пакета, что в Slice.
    static void AddInputModule(GameObject es)
    {
        var module = es.AddComponent<InputSystemUIInputModule>();
        var path = AssetDatabase.GUIDToAssetPath("ca9f5fa95ffab41fb9a615ab714db018");
        var references = AssetDatabase.LoadAllAssetsAtPath(path).OfType<InputActionReference>().ToArray();
        InputActionReference Ref(string name) => references.First(r =>
            r.action != null && r.action.actionMap.name + "/" + r.action.name == name);
        module.actionsAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(path);
        module.point = Ref("UI/Point");
        module.leftClick = Ref("UI/Click");
        module.rightClick = Ref("UI/RightClick");
        module.middleClick = Ref("UI/MiddleClick");
        module.scrollWheel = Ref("UI/ScrollWheel");
        module.move = Ref("UI/Navigate");
        module.submit = Ref("UI/Submit");
        module.cancel = Ref("UI/Cancel");
        module.trackedDevicePosition = Ref("UI/TrackedDevicePosition");
        module.trackedDeviceOrientation = Ref("UI/TrackedDeviceOrientation");
    }

    static GameObject MakeUIObject(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
    }

    static TextMeshProUGUI MakeText(string name, Transform parent, string content, TMP_FontAsset font,
        float size, Vector2 pos, TextAlignmentOptions align)
    {
        var go = MakeUIObject(name, parent);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0, 1); rt.anchorMax = new Vector2(0, 1);
        rt.pivot = new Vector2(0, 1);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(700, size * 1.6f);
        var t = go.AddComponent<TextMeshProUGUI>();
        t.text = content;
        t.fontSize = size;
        t.alignment = align;
        t.color = new Color(1, 1, 1, 0.85f);
        if (font != null) t.font = font;
        return t;
    }

    // Текстовая кнопка в стиле TLOU: без фона, hover — яркость.
    static void MakeMenuButton(Transform parent, string name, string label, TMP_FontAsset font,
        Vector2 pos, UnityEngine.Events.UnityAction onClick,
        UnityEngine.Events.UnityAction onEnter, UnityEngine.Events.UnityAction onExit)
    {
        var go = MakeUIObject(name, parent);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0, 1); rt.anchorMax = new Vector2(0, 1);
        rt.pivot = new Vector2(0, 1);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(600, 56);
        var t = MakeText("Label", go.transform, label, font, 34, Vector2.zero, TextAlignmentOptions.Left);
        var lrt = t.GetComponent<RectTransform>();
        Stretch(lrt);
        var btn = go.AddComponent<Button>();
        btn.targetGraphic = t;
        btn.transition = Selectable.Transition.ColorTint;
        var colors = btn.colors;
        colors.normalColor = new Color(1, 1, 1, 0.65f);
        colors.highlightedColor = Color.white;
        colors.pressedColor = new Color(1f, 0.85f, 0.6f);
        colors.selectedColor = Color.white;
        colors.fadeDuration = 0.08f;
        btn.colors = colors;
        // AddListener из редактора в файл не сохраняется — только persistent.
        if (onClick != null) UnityEventTools.AddPersistentListener(btn.onClick, onClick);
        if (onEnter != null)
        {
            var trig = go.AddComponent<EventTrigger>();
            var e1 = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            UnityEventTools.AddVoidPersistentListener(e1.callback, onEnter);
            var e2 = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
            if (onExit != null) UnityEventTools.AddVoidPersistentListener(e2.callback, onExit);
            trig.triggers.Add(e1);
            trig.triggers.Add(e2);
        }
    }

    static Slider MakeSliderRow(Transform parent, string name, string label, TMP_FontAsset font, Vector2 pos, float min, float max)
    {
        MakeText(name + "Label", parent, label, font, 24, pos, TextAlignmentOptions.Left);
        var row = MakeUIObject(name, parent);
        var rt = row.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0, 1); rt.anchorMax = new Vector2(0, 1);
        rt.pivot = new Vector2(0, 1);
        rt.anchoredPosition = pos + new Vector2(0, -40);
        rt.sizeDelta = new Vector2(420, 20);
        var bg = MakeUIObject("Background", row.transform);
        Stretch(bg.GetComponent<RectTransform>());
        bg.AddComponent<Image>().color = new Color(1, 1, 1, 0.12f);
        var fillArea = MakeUIObject("Fill Area", row.transform);
        Stretch(fillArea.GetComponent<RectTransform>());
        var fill = MakeUIObject("Fill", fillArea.transform);
        Stretch(fill.GetComponent<RectTransform>());
        fill.AddComponent<Image>().color = new Color(1, 1, 1, 0.75f);
        var handleArea = MakeUIObject("Handle Slide Area", row.transform);
        Stretch(handleArea.GetComponent<RectTransform>());
        var handle = MakeUIObject("Handle", handleArea.transform);
        var hrt = handle.GetComponent<RectTransform>();
        hrt.sizeDelta = new Vector2(14, 28);
        handle.AddComponent<Image>().color = Color.white;
        var slider = row.AddComponent<Slider>();
        slider.fillRect = fill.GetComponent<RectTransform>();
        slider.handleRect = handle.GetComponent<RectTransform>();
        slider.targetGraphic = handle.GetComponent<Image>();
        slider.minValue = min;
        slider.maxValue = max;
        return slider;
    }

    static Toggle MakeToggleRow(Transform parent, string name, string label, TMP_FontAsset font, Vector2 pos)
    {
        MakeText(name + "Label", parent, label, font, 24, pos + new Vector2(48, 0), TextAlignmentOptions.Left);
        var row = MakeUIObject(name, parent);
        var rt = row.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0, 1); rt.anchorMax = new Vector2(0, 1);
        rt.pivot = new Vector2(0, 1);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(32, 32);
        var bg = MakeUIObject("Background", row.transform);
        Stretch(bg.GetComponent<RectTransform>());
        bg.AddComponent<Image>().color = new Color(1, 1, 1, 0.12f);
        var check = MakeUIObject("Checkmark", bg.transform);
        var crt = check.GetComponent<RectTransform>();
        crt.anchorMin = new Vector2(0.15f, 0.15f); crt.anchorMax = new Vector2(0.85f, 0.85f);
        crt.offsetMin = Vector2.zero; crt.offsetMax = Vector2.zero;
        check.AddComponent<Image>().color = Color.white;
        var toggle = row.AddComponent<Toggle>();
        toggle.graphic = check.GetComponent<Image>();
        toggle.targetGraphic = bg.GetComponent<Image>();
        return toggle;
    }

    static void SetField(object target, string field, object value)
    {
        var f = target.GetType().GetField(field,
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (f != null) f.SetValue(target, value);
        else Debug.LogError("MenuSceneBuilder: no field " + field + " on " + target.GetType().Name);
    }
}
#endif
