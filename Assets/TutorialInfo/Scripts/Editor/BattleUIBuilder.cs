// Must be inside a folder named "Editor"
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public static class BattleUIBuilder
{
    static readonly Color Navy = new Color(0.04f, 0.10f, 0.22f, 0.92f);
    static readonly Color Maroon = new Color(0.25f, 0.04f, 0.06f, 0.92f);
    static readonly Color Blue = new Color(0.1f, 0.65f, 1f);
    static readonly Color Red = new Color(0.95f, 0.2f, 0.2f);
    static readonly Color Gold = new Color(0.85f, 0.65f, 0.25f);

    [MenuItem("Tools/Build Battle UI")]
    static void Build()
    {
        var old = GameObject.Find("BattleHUD");
        if (old != null) Undo.DestroyObjectImmediate(old);
        var oldMenu = GameObject.Find("MenuCanvas");
        if (oldMenu != null) Undo.DestroyObjectImmediate(oldMenu);

        var root = NewCanvas("BattleHUD", -1);
        var ui = root.AddComponent<BattleUI>();

        // Everything sits inside the safe area, away from notches
        var safe = Stretch(root.transform, "SafeArea", Color.clear);
        safe.gameObject.AddComponent<SafeArea>();
        Transform c = safe;

        Team(c, "Blue", new Vector2(0, 1), 1, "panel_team_blue", "portrait_player",
             Navy, Blue, out ui.blueSmallBar);
        Team(c, "Red", new Vector2(1, 1), -1, "panel_team_red", "portrait_enemy",
             Maroon, Red, out ui.redSmallBar);

        Vector2 top = new Vector2(0.5f, 1);
        var middle = Box(c, "RoundPanel", top, new Vector2(0, -260), new Vector2(320, 140), Navy);
        Skin(middle, "panel_round");
        ui.roundText = Label(middle, "Round", new Vector2(0, 30), "ROUND 01", 36, Color.white);
        ui.timeText = Label(middle, "Time", new Vector2(0, -28), "00:00", 52, Color.white);
        var blue = Box(c, "BlueScore", top, new Vector2(-260, -290), new Vector2(150, 80), Navy);
        ui.blueScoreText = Label(blue, "Value", Vector2.zero, "0", 52, Blue);
        var red = Box(c, "RedScore", top, new Vector2(260, -290), new Vector2(150, 80), Maroon);
        ui.redScoreText = Label(red, "Value", Vector2.zero, "0", 52, Red);

        var combo = Box(c, "Combo", new Vector2(0.5f, 0.7f), Vector2.zero,
                        new Vector2(500, 100), Color.clear);
        ui.comboText = Label(combo, "Value", Vector2.zero, "", 72, Gold);

        Weapon(c, "Blue", new Vector2(0, 0), 1, "panel_weapon_blue", Navy, Blue,
               out ui.blueBigBar, out ui.blueHealthText);
        Weapon(c, "Red", new Vector2(1, 0), -1, "panel_weapon_red", Maroon, Red,
               out ui.redBigBar, out ui.redHealthText);

        ui.menuButton = RoundButton(c, "M", "btn_menu", -500);
        ui.pauseButton = RoundButton(c, "P", "btn_pause", -640);

        BuildMenus();

        if (Object.FindAnyObjectByType<EventSystem>() == null)
        {
            var events = new GameObject("EventSystem", typeof(EventSystem),
                                        typeof(InputSystemUIInputModule));
            Undo.RegisterCreatedObjectUndo(events, "EventSystem");
        }

        EditorUtility.SetDirty(ui);
        EditorSceneManager.MarkSceneDirty(root.scene);
        Selection.activeGameObject = root;
    }

    static GameObject NewCanvas(string name, int order)
    {
        var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler),
                                typeof(GraphicRaycaster));
        Undo.RegisterCreatedObjectUndo(go, "Build UI");

        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = order;

        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);   // portrait
        scaler.matchWidthOrHeight = 0f;
        return go;
    }

    // Home screen, M menu, settings and game over, all connected to GameMenu
    static void BuildMenus()
    {
        var root = NewCanvas("MenuCanvas", 10);
        var menu = root.AddComponent<GameMenu>();
        Transform c = root.transform;

        var home = Popup(c, "MainMenuPanel", "BOW BATTLE");
        var play = WideButton(home, "PLAY", 180);
        var homeSettings = WideButton(home, "SETTINGS", 20);
        var homeQuit = WideButton(home, "QUIT", -140);

        var pause = Popup(c, "PausePanel", "MENU");
        var resume = WideButton(pause, "RESUME", 260);
        var retry = WideButton(pause, "RETRY", 110);
        var pauseSettings = WideButton(pause, "SETTINGS", -40);
        var pauseHome = WideButton(pause, "HOME", -190);
        var pauseQuit = WideButton(pause, "QUIT", -340);

        var over = Popup(c, "GameOverPanel", "ROUND OVER");
        var next = WideButton(over, "NEXT ROUND", 140);
        var overHome = WideButton(over, "HOME", -20);
        var overQuit = WideButton(over, "QUIT", -180);

        var settings = Popup(c, "SettingsPanel", "SETTINGS");   // last = on top
        var sensitivity = SliderRow(settings, "SENSITIVITY", 180);
        var volume = SliderRow(settings, "VOLUME", -20);
        var back = WideButton(settings, "BACK", -260);

        var data = new SerializedObject(menu);
        Set(data, "mainMenuPanel", home.parent.gameObject);
        Set(data, "pausePanel", pause.parent.gameObject);
        Set(data, "gameOverPanel", over.parent.gameObject);
        Set(data, "settingsPanel", settings.parent.gameObject);
        Set(data, "playButton", play);
        Set(data, "resumeButton", resume);
        Set(data, "closeSettingsButton", back);
        SetList(data, "retryButtons", retry, next);
        SetList(data, "homeButtons", pauseHome, overHome);
        SetList(data, "settingsButtons", homeSettings, pauseSettings);
        SetList(data, "quitButtons", homeQuit, pauseQuit, overQuit);
        Set(data, "sensitivitySlider", sensitivity);
        Set(data, "volumeSlider", volume);
        Set(data, "playerAim", Object.FindAnyObjectByType<BowmasterAnimationController>());
        Set(data, "playerHealth", TaggedHealth("Player"));
        Set(data, "enemyHealth", TaggedHealth("Enemy"));
        data.ApplyModifiedProperties();

        // Hidden in the editor; GameMenu shows them when needed
        foreach (var panel in new[] { pause, over, settings })
            panel.parent.gameObject.SetActive(false);
    }

    static Health TaggedHealth(string tag)
    {
        var found = GameObject.FindWithTag(tag);
        return found != null ? found.GetComponentInChildren<Health>() : null;
    }

    static void Set(SerializedObject data, string field, Object value) =>
        data.FindProperty(field).objectReferenceValue = value;

    static void SetList(SerializedObject data, string field, params Object[] values)
    {
        var list = data.FindProperty(field);
        list.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++)
            list.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
    }

    // Dark full screen with a box in the middle; returns the box
    static RectTransform Popup(Transform canvas, string name, string title)
    {
        var shade = Stretch(canvas, name, new Color(0, 0, 0, 0.75f));
        shade.GetComponent<Image>().raycastTarget = true;

        var box = Box(shade, "Box", new Vector2(0.5f, 0.5f), Vector2.zero,
                      new Vector2(860, 1060), Navy);
        Skin(box, "panel_popup");
        Label(box, "Title", new Vector2(0, 420), title, 72, Gold);
        return box;
    }

    static Button WideButton(RectTransform parent, string text, float y)
    {
        var box = Box(parent, text + "Button", new Vector2(0.5f, 0.5f), new Vector2(0, y),
                      new Vector2(520, 130), Blue * 0.6f + Color.black * 0.4f);
        Skin(box, "button_wide");
        box.GetComponent<Image>().raycastTarget = true;
        Label(box, "Text", Vector2.zero, text, 48, Color.white);
        return box.gameObject.AddComponent<Button>();
    }

    static Slider SliderRow(RectTransform parent, string title, float y)
    {
        Label(parent, title + "Title", new Vector2(0, y + 70), title, 40, Color.white);

        var go = DefaultControls.CreateSlider(new DefaultControls.Resources());
        go.name = title + "Slider";
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchoredPosition = new Vector2(0, y);
        rect.sizeDelta = new Vector2(600, 40);

        var slider = go.GetComponent<Slider>();
        slider.fillRect.GetComponent<Image>().color = Gold;
        slider.handleRect.sizeDelta = new Vector2(60, 20);
        return slider;
    }

    static void Team(Transform c, string name, Vector2 anchor, int side, string titleArt,
                     string face, Color back, Color bar, out RectTransform fill)
    {
        var title = Box(c, name + "Title", anchor, new Vector2(30 * side, -30),
                        new Vector2(480, 75), back);
        Skin(title, titleArt);
        Label(title, "Name", Vector2.zero, name.ToUpper() + " TEAM", 34, Color.white);

        var portrait = Box(c, name + "Portrait1", anchor, new Vector2(30 * side, -120),
                           new Vector2(120, 120), Gold);
        Skin(portrait, face);
        var holder = Box(c, name + "SmallBar1", anchor, new Vector2(170 * side, -165),
                         new Vector2(300, 28), Color.black);
        fill = Fill(holder, bar);
    }

    static void Weapon(Transform c, string name, Vector2 anchor, int side, string art,
                       Color back, Color bar, out RectTransform fill, out TMP_Text value)
    {
        var panel = Box(c, name + "Weapon", anchor, new Vector2(15 * side, 30),
                        new Vector2(515, 180), back);
        Skin(panel, art);
        Label(panel, "Title", new Vector2(0, 48), name.ToUpper() + " WEAPON", 32, Color.white);
        var holder = Box(panel, "BarBack", new Vector2(0.5f, 0.5f), Vector2.zero,
                         new Vector2(390, 30), Color.black);
        fill = Fill(holder, bar);
        value = Label(panel, "Value", new Vector2(0, -48), "100 / 100", 32, Color.white);
    }

    static Button RoundButton(Transform c, string letter, string art, float y)
    {
        var box = Box(c, letter + "Button", new Vector2(0, 0.5f), new Vector2(30, y),
                      new Vector2(130, 130), Navy);
        Skin(box, art);
        box.GetComponent<Image>().raycastTarget = true;
        if (box.GetComponent<Image>().sprite == null)
            Label(box, "Letter", Vector2.zero, letter, 60, Color.white);
        return box.gameObject.AddComponent<Button>();
    }

    // Puts your picture on a box if it is found in the project
    static void Skin(RectTransform box, string spriteName)
    {
        foreach (var guid in AssetDatabase.FindAssets(spriteName + " t:Texture2D"))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            if (System.IO.Path.GetFileNameWithoutExtension(path) != spriteName) continue;

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer.textureType != TextureImporterType.Sprite ||
                importer.spriteImportMode != SpriteImportMode.Single)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.SaveAndReimport();
            }

            var image = box.GetComponent<Image>();
            image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            image.color = Color.white;
            return;
        }
    }

    static RectTransform Stretch(Transform parent, string name, Color color)
    {
        var rect = Box(parent, name, Vector2.zero, Vector2.zero, Vector2.zero, color);
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }

    // Anchor and pivot are the same point, so offsets are measured from that corner
    static RectTransform Box(Transform parent, string name, Vector2 anchor,
                             Vector2 position, Vector2 size, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        var image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return rect;
    }

    static RectTransform Fill(RectTransform parent, Color color)
    {
        var rect = Box(parent, "Fill", Vector2.zero, Vector2.zero, Vector2.zero, color);
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }

    static TMP_Text Label(Transform parent, string name, Vector2 position,
                          string text, float size, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(500, size * 1.4f);
        var label = go.GetComponent<TextMeshProUGUI>();
        label.text = text;
        label.fontSize = size;
        label.color = color;
        label.fontStyle = FontStyles.Bold;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        return label;
    }
}