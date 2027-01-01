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
        var root = new GameObject("BattleHUD", typeof(Canvas), typeof(CanvasScaler),
                                  typeof(GraphicRaycaster), typeof(BattleUI));
        Undo.RegisterCreatedObjectUndo(root, "Build Battle UI");

        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = -1;                 // menu panels stay on top

        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        var ui = root.GetComponent<BattleUI>();
        Transform c = root.transform;

        // Top corners: team name, portraits and small health bar
        Team(c, "Blue", new Vector2(0, 1), 1, Navy, Blue, out ui.blueSmallBar);
        Team(c, "Red", new Vector2(1, 1), -1, Maroon, Red, out ui.redSmallBar);

        // Top centre: score, round and time
        Vector2 top = new Vector2(0.5f, 1);
        var middle = Box(c, "RoundPanel", top, new Vector2(0, -20), new Vector2(280, 120), Navy);
        ui.roundText = Label(middle, "Round", new Vector2(0, 28), "ROUND 01", 32, Color.white);
        ui.timeText = Label(middle, "Time", new Vector2(0, -20), "00:00", 48, Color.white);
        var blue = Box(c, "BlueScore", top, new Vector2(-220, -30), new Vector2(140, 70), Navy);
        ui.blueScoreText = Label(blue, "Value", Vector2.zero, "0", 44, Blue);
        var red = Box(c, "RedScore", top, new Vector2(220, -30), new Vector2(140, 70), Maroon);
        ui.redScoreText = Label(red, "Value", Vector2.zero, "0", 44, Red);

        var combo = Box(c, "Combo", new Vector2(0.75f, 0.72f), Vector2.zero,
                        new Vector2(400, 90), Color.clear);
        ui.comboText = Label(combo, "Value", Vector2.zero, "COMBO x3", 64, Gold);

        // Bottom: large weapon / health panels
        Weapon(c, "Blue", new Vector2(0, 0), 1, Navy, Blue,
               out ui.blueBigBar, out ui.blueHealthText);
        Weapon(c, "Red", new Vector2(1, 0), -1, Maroon, Red,
               out ui.redBigBar, out ui.redHealthText);

        // Left side: M = menu, P = pause
        ui.menuButton = RoundButton(c, "M", 45);
        ui.pauseButton = RoundButton(c, "P", -75);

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

    static void Team(Transform c, string name, Vector2 anchor, int side,
                     Color back, Color bar, out RectTransform fill)
    {
        var title = Box(c, name + "Title", anchor, new Vector2(40 * side, -20),
                        new Vector2(330, 55), back);
        Label(title, "Name", Vector2.zero, name.ToUpper() + " TEAM", 32, Color.white);

        fill = null;
        for (int i = 0; i < 3; i++)
        {
            var portrait = Box(c, $"{name}Portrait{i + 1}", anchor,
                new Vector2((55 + i * 105) * side, -90), new Vector2(90, 90),
                i == 0 ? Gold : new Color(0.3f, 0.3f, 0.3f, 0.8f));
            var back2 = Box(c, $"{name}SmallBar{i + 1}", anchor,
                new Vector2((55 + i * 105) * side, -188), new Vector2(90, 14), Color.black);
            var f = Fill(back2, bar);
            if (i == 0) fill = f;
        }
    }

    static void Weapon(Transform c, string name, Vector2 anchor, int side, Color back,
                       Color bar, out RectTransform fill, out TMP_Text value)
    {
        var panel = Box(c, name + "Weapon", anchor, new Vector2(40 * side, 30),
                        new Vector2(820, 130), back);
        Label(panel, "Title", new Vector2(0, 30), name.ToUpper() + " TEAM WEAPON",
              30, Color.white);
        var holder = Box(panel, "BarBack", new Vector2(0.5f, 0.5f), new Vector2(-70, -25),
                         new Vector2(520, 28), Color.black);
        fill = Fill(holder, bar);
        value = Label(panel, "Value", new Vector2(300, -25), "100 / 100", 30, Color.white);
    }

    static Button RoundButton(Transform c, string letter, float y)
    {
        var box = Box(c, letter + "Button", new Vector2(0, 0.5f), new Vector2(30, y),
                      new Vector2(100, 100), Navy);
        box.GetComponent<Image>().raycastTarget = true;
        box.gameObject.AddComponent<Outline>().effectColor = Gold;
        Label(box, "Letter", Vector2.zero, letter, 56, Color.white);
        return box.gameObject.AddComponent<Button>();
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