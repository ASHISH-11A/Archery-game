// Place in Assets/Editor/. Menu: Tools > Bow Battle > Build Home Scene
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.Networking;
using UnityEngine.UI;

public static class HomeSceneBuilder
{
    const string Root = "Assets/BowBattle";
    const string Fonts = "https://raw.githubusercontent.com/google/fonts/main/ofl/";
    const string BackdropUrl = "https://lh3.googleusercontent.com/aida/ALJJyrCZHY7qMkZu8LX77O4o84SCndcVXPfGKLC5R7X3fmzbuDXWm7UW50dAuIvtUY10CIQwwNXs-iSa3jqI5_UEEaKZEoKkLeH9kykmk0kN20M2Ojly1QBSOBPZVlaoDkgSeSqcSxlyGnFeVHQ7LLT61HeqIJIWr2FOqEE6eesLHYspOEYZefw7AOuPpGGfSKUSiDaWMIpTme1XvHaRU0nz_pX-1sJVNZnEPtn8nXJkhRJGg3fh8q4RbCwtIA";
    const string AvatarUrl = "https://lh3.googleusercontent.com/aida/ALJJyrCaBpvF2MLvT921XWTYSGBgAY1F_FLH6uUdYwovlrsuBTBD6EmEkZsP-m5YEuRawA_bu55qjP296ZkbN0hDOejTNM17Uhj3HbS3RzWWduONnK6INHV1ffxK_RtL9hLei_UDpOKuY5HWFndnLlM2i6nAy-UdZn3wvY9L_JfauPZeTRmf-UwtugkBl8dFqPtQ5DPTySIwl_hGRK6Iqf1ZfcesXudt0yOX-TM1G96kKgLJkNTlkSd5F8m3";

    static readonly Color Gold = Hex("FFD165"), GoldDark = Hex("EAB308"), OnGold = Hex("3F2E00"),
        TextCol = Hex("E4E1E7"), Soft = Hex("D3C5AC"), Line = Hex("4F4633"),
        Blue = Hex("005AC2"), Low = Hex("1B1B1F"), Card = Hex("1F1F23"), High = Hex("2A292E"), Darkest = Hex("0E0E12");
    static readonly Vector2 C = new Vector2(.5f, .5f), T = new Vector2(.5f, 1), B = new Vector2(.5f, 0),
        TL = new Vector2(0, 1), TR = new Vector2(1, 1), L = new Vector2(0, .5f), R = new Vector2(1, .5f);

    static Font display, body, mono;
    static HomeMenu menu;

    [MenuItem("Tools/Home Screen/Build Home Scene")]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        // Remember which scene PLAY should open
        var current = EditorSceneManager.GetActiveScene();
        string gamePath = current.path;
        if (string.IsNullOrEmpty(gamePath) || IsHome(gamePath))
        {
            gamePath = null;
            foreach (var s in EditorBuildSettings.scenes)
                if (s.enabled && !IsHome(s.path) && File.Exists(s.path)) { gamePath = s.path; break; }
        }
        if (gamePath == null)
        {
            EditorUtility.DisplayDialog("Home Screen",
                "Open and save your game scene first, then run this again.", "OK");
            return;
        }

        Directory.CreateDirectory(Root + "/Sprites");
        Directory.CreateDirectory(Root + "/Scenes");
        Directory.CreateDirectory(Root + "/Fonts");
        display = LoadFont("Ranchers.ttf", Fonts + "ranchers/Ranchers-Regular.ttf");
        body = LoadFont("Truculenta.ttf", Fonts + "truculenta/Truculenta%5Bopsz,wdth,wght%5D.ttf");
        mono = LoadFont("DMMono.ttf", Fonts + "dmmono/DMMono-Medium.ttf");

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var cam = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
        cam.tag = "MainCamera";
        cam.orthographic = true;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Darkest;

        var go = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        go.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(412, 892);   // 1 unit = 1 CSS px of the design
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        var es = new GameObject("EventSystem", typeof(EventSystem));
        es.AddComponent(Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem")
                        ?? typeof(StandaloneInputModule));
        menu = go.AddComponent<HomeMenu>();
        menu.gameSceneName = Path.GetFileNameWithoutExtension(gamePath);

        Backdrop(go.transform);
        var safe = Node(go.transform, "SafeArea", C, Vector2.zero, Vector2.zero);
        Stretch(safe);
        menu.safeArea = safe;
        Header(safe);
        Crest(safe);
        PlayButton(safe);
        ProfileModal(go.transform);
        SettingsModal(go.transform);
        NoticeModal(go.transform);

        string path = Root + "/Scenes/Home.unity";
        EditorSceneManager.SaveScene(scene, path);
        var list = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        list.RemoveAll(s => IsHome(s.path) || s.path == gamePath);
        list.Insert(0, new EditorBuildSettingsScene(path, true));
        list.Insert(1, new EditorBuildSettingsScene(gamePath, true));
        EditorBuildSettings.scenes = list.ToArray();
        Debug.Log("Bow Battle home scene built: " + path);
    }

    static bool IsHome(string path)
    {
        string name = Path.GetFileNameWithoutExtension(path);
        return name == "Home" || name == "HomeScreen";
    }

    // ---------- Screen sections ----------
    static void Backdrop(Transform root)
    {
        var bg = Img(root, "Backdrop", C, Vector2.zero, new Vector2(412, 892), Color.white);
        bg.sprite = Remote("backdrop", BackdropUrl);
        if (bg.sprite)
        {
            var fit = bg.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = bg.sprite.rect.width / bg.sprite.rect.height;
        }
        else { Stretch(bg.rectTransform); bg.color = Hex("2B1F47"); }

        var shade = Img(root, "Shade", C, Vector2.zero, Vector2.zero, Color.white);
        Stretch(shade.rectTransform);
        shade.sprite = Make("shade", 4, 256, (u, v) =>
        {
            var c = Darkest;
            c.a = v > .5f ? Mathf.Lerp(.25f, .8f, (v - .5f) * 2) : Mathf.Lerp(.95f, .25f, v * 2);
            return c;
        }, 0);
    }

    static void Header(Transform safe)
    {
        var profile = Pill(safe, "Btn_Profile", TL, new Vector2(16, -16), new Vector2(132, 46), Blue, 23, Gold);
        var ring = Img(profile.transform, "Ring", L, new Vector2(4, 0), new Vector2(38, 38), Gold);
        ring.sprite = Circle();
        var mask = Img(ring.transform, "Mask", C, Vector2.zero, new Vector2(35, 35), High);
        mask.sprite = Circle();
        mask.gameObject.AddComponent<Mask>().showMaskGraphic = true;
        var face = Remote("avatar", AvatarUrl);
        if (face) Img(mask.transform, "Avatar", C, Vector2.zero, new Vector2(35, 35), Color.white).sprite = face;
        menu.nameLabel = Txt(profile.transform, "Name", "Hawkeye", body, 16, TextCol, L, new Vector2(48, 8), new Vector2(80, 20), TextAnchor.MiddleLeft);
        menu.rankLabel = Txt(profile.transform, "Rank", "Lv. 1 • Bronze", body, 12, Gold, L, new Vector2(48, -9), new Vector2(80, 16), TextAnchor.MiddleLeft);
        Click(profile, menu.OpenProfile);

        var gear = Pill(safe, "Btn_Settings", TR, new Vector2(-16, -19), new Vector2(40, 40), Blue, 20, Gold);
        Icon(gear.transform, "gear", 22, TextCol, Vector2.zero);
        Click(gear, menu.OpenSettings);

        var coins = Pill(safe, "GoldBalance", TR, new Vector2(-64, -24), new Vector2(86, 30), Low, 15, Gold);
        Icon(coins.transform, "coin", 18, Gold, new Vector2(-24, 0));
        menu.goldLabel = Txt(coins.transform, "Value", "0", mono, 12, TextCol, C, new Vector2(12, 0), new Vector2(50, 20));
    }

    static void Crest(Transform safe)
    {
        var badge = Pill(safe, "SeasonBadge", T, new Vector2(0, -88), new Vector2(206, 26), Low, 13);
        Icon(badge.transform, "medal", 15, Gold, new Vector2(-87, 0));
        Txt(badge.transform, "Text", "SEASON 4 • ROOFTOP FORTRESS", body, 12, Soft, C, new Vector2(9, 0), new Vector2(180, 20));
        var versus = Pill(safe, "Teams", T, new Vector2(0, -122), new Vector2(196, 26), Low, 13);
        Txt(versus.transform, "Text", "<color=#C7D7FF>BLUE ORDER</color>   <color=#FFD165>VS</color>   <color=#FFB3AD>CRIMSON CLAN</color>",
            body, 12, TextCol, C, Vector2.zero, new Vector2(190, 20));
    }

    static void PlayButton(Transform safe)
    {
        var tray = Pill(safe, "PlayTray", B, new Vector2(0, 32), new Vector2(320, 82), Low, 24);
        tray.raycastTarget = false;
        var play = Pill(tray.transform, "Btn_Play", C, Vector2.zero, new Vector2(310, 72), Blue, 20, Gold);
        var disc = Img(play.transform, "Disc", L, new Vector2(16, 0), new Vector2(44, 44), Gold);
        disc.sprite = Circle();
        disc.raycastTarget = false;
        Icon(disc.transform, "play", 24, OnGold, new Vector2(1, 0));
        Txt(play.transform, "Label", "PLAY", display, 32, TextCol, C, Vector2.zero, new Vector2(160, 44));
        Icon(play.transform, "chevrons", 22, Gold, new Vector2(117, 0));
        menu.playButton = play.rectTransform;
        Click(play, menu.Play);
    }

    static Image Modal(Transform root, string name, string header, float height, out GameObject panel)
    {
        var dim = Img(root, name, C, Vector2.zero, Vector2.zero, new Color(Darkest.r, Darkest.g, Darkest.b, .85f));
        Stretch(dim.rectTransform);
        var card = Pill(dim.transform, "Card", C, Vector2.zero, new Vector2(360, height), Card, 20);
        Txt(card.transform, "Header", header, display, 24, Gold, TL, new Vector2(24, -26), new Vector2(240, 34), TextAnchor.MiddleLeft);
        var close = Pill(card.transform, "Btn_Close", TR, new Vector2(-24, -24), new Vector2(36, 36), High, 18);
        Icon(close.transform, "close", 16, TextCol, Vector2.zero);
        Click(close, menu.CloseAll);
        panel = dim.gameObject;
        panel.SetActive(false);
        return card;
    }

    static void SettingsModal(Transform root)
    {
        var card = Modal(root, "SettingsModal", "Settings", 268, out menu.settingsPanel);
        menu.sfxToggle = Row(card.transform, "Sound Effects", -76, menu.SetSfx);
        menu.musicToggle = Row(card.transform, "Twilight Music", -136, menu.SetMusic);
        menu.hapticToggle = Row(card.transform, "Haptic Drawback", -196, menu.SetHaptic);
    }

    static Toggle Row(Transform card, string label, float y, UnityAction<bool> action)
    {
        var row = Pill(card, label, T, new Vector2(0, y), new Vector2(312, 50), Low, 12);
        Txt(row.transform, "Label", label, body, 16, TextCol, L, new Vector2(14, 0), new Vector2(220, 24), TextAnchor.MiddleLeft);
        var box = Img(row.transform, "Box", R, new Vector2(-14, 0), new Vector2(24, 24), High);
        Round(box, 6);
        var check = Img(box.transform, "Check", C, Vector2.zero, new Vector2(24, 24), Gold);
        Round(check, 6);
        Icon(check.transform, "check", 18, OnGold, Vector2.zero);
        var toggle = row.gameObject.AddComponent<Toggle>();
        toggle.targetGraphic = row;
        toggle.graphic = check;
        toggle.isOn = true;
        UnityEventTools.AddPersistentListener(toggle.onValueChanged, action);
        return toggle;
    }

    static void ProfileModal(Transform root)
    {
        var card = Modal(root, "ProfileModal", "Profile", 250, out menu.profilePanel);
        var box = Pill(card.transform, "NameInput", T, new Vector2(0, -78), new Vector2(312, 46), Low, 12);
        var value = Txt(box.transform, "Text", "", body, 18, TextCol, C, Vector2.zero, new Vector2(284, 28), TextAnchor.MiddleLeft);
        value.supportRichText = false;
        var input = box.gameObject.AddComponent<InputField>();
        input.textComponent = value;
        input.characterLimit = 12;
        input.text = "Hawkeye";
        menu.nameInput = input;
        UnityEventTools.AddPersistentListener(input.onEndEdit, new UnityAction<string>(menu.Rename));
        Txt(card.transform, "Hint", "Tap the name to change it", body, 12, Soft, T, new Vector2(0, -128), new Vector2(312, 18));
        menu.statsLabel = Txt(card.transform, "Stats", "", body, 16, TextCol, T, new Vector2(0, -158), new Vector2(312, 70));
    }

    static void NoticeModal(Transform root)
    {
        var card = Modal(root, "NoticeModal", "Arena", 160, out menu.noticePanel);
        Txt(card.transform, "Message", "The duel arena is still being built.", body, 16, TextCol, C, new Vector2(0, -20), new Vector2(312, 50));
    }

    // ---------- UI helpers ----------
    static RectTransform Node(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var rt = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    static Image Img(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, Color color)
    {
        var img = Node(parent, name, anchor, pos, size).gameObject.AddComponent<Image>();
        img.color = color;
        return img;
    }

    // rounded box with a 1px outline
    static Image Pill(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, Color fill, int radius,
                      Color? outline = null)
    {
        var edge = Img(parent, name, anchor, pos, size, outline ?? Line);
        Round(edge, radius);
        var inner = Img(edge.transform, "Fill", C, Vector2.zero, Vector2.zero, fill);
        Stretch(inner.rectTransform);
        inner.rectTransform.offsetMin = Vector2.one;
        inner.rectTransform.offsetMax = -Vector2.one;
        Round(inner, radius - 1);
        inner.raycastTarget = false;
        return edge;
    }

    static void Round(Image img, int radius)
    {
        int r = radius * 3, s = r * 2 + 6;   // 3x resolution for smooth edges
        img.sprite = Make("round_" + radius, s, s, (u, v) => RoundMask(u, v, s, s, r, Color.white), r);
        img.type = Image.Type.Sliced;
    }

    static Color RoundMask(float u, float v, int w, int h, float r, Color c)
    {
        float x = u * w, y = v * h;
        float dx = x - Mathf.Clamp(x, r, w - r), dy = y - Mathf.Clamp(y, r, h - r);
        c.a *= Mathf.Clamp01(r - Mathf.Sqrt(dx * dx + dy * dy) + .5f);
        return c;
    }

    static Text Txt(Transform parent, string name, string value, Font font, int size, Color color,
                    Vector2 anchor, Vector2 pos, Vector2 box, TextAnchor align = TextAnchor.MiddleCenter)
    {
        var t = Node(parent, name, anchor, pos, box).gameObject.AddComponent<Text>();
        t.font = font; t.text = value; t.fontSize = size; t.color = color; t.alignment = align;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        return t;
    }

    static void Click(Image img, UnityAction action)
    {
        var button = img.gameObject.AddComponent<Button>();
        button.targetGraphic = img;
        if (img.transform.Find("Fill")) button.targetGraphic = img.transform.Find("Fill").GetComponent<Image>();
        button.targetGraphic.raycastTarget = true;
        UnityEventTools.AddPersistentListener(button.onClick, action);
    }

    static void Icon(Transform parent, string kind, float size, Color color, Vector2 pos)
    {
        var img = Img(parent, "Icon_" + kind, C, pos, new Vector2(size, size), color);
        img.raycastTarget = false;
        img.sprite = Make("icon_" + kind, 96, 96, (u, v) =>
        {
            var p = new Vector2(u * 2 - 1, v * 2 - 1);   // -1..1, y up
            float d = p.magnitude;
            bool on = false;
            switch (kind)
            {
                case "gear": on = d > .3f && d < (Mathf.Cos(Mathf.Atan2(p.y, p.x) * 8) > .2f ? .95f : .72f); break;
                case "coin": on = d < .92f && !(Mathf.Abs(p.x) < .12f && Mathf.Abs(p.y) < .48f); break;
                case "medal": on = d < .6f || (p.y < 0 && p.y > -.95f && Mathf.Abs(Mathf.Abs(p.x) - .3f) < .17f); break;
                case "play": on = p.x > -.45f && Mathf.Abs(p.y) < (.7f - p.x) * .6f; break;
                case "close": on = Seg(p, -.7f, -.7f, .7f, .7f) || Seg(p, -.7f, .7f, .7f, -.7f); break;
                case "check": on = Seg(p, -.7f, 0, -.2f, -.5f) || Seg(p, -.2f, -.5f, .7f, .45f); break;
                case "chevrons":
                    foreach (float x in new[] { -.55f, .1f })
                        on |= Seg(p, x, .55f, x + .45f, 0) || Seg(p, x + .45f, 0, x, -.55f);
                    break;
            }
            return new Color(1, 1, 1, on ? 1 : 0);
        }, 0);
    }

    static bool Seg(Vector2 p, float ax, float ay, float bx, float by)
    {
        var a = new Vector2(ax, ay); var d = new Vector2(bx, by) - a;
        return (p - a - d * Mathf.Clamp01(Vector2.Dot(p - a, d) / d.sqrMagnitude)).magnitude < .13f;
    }

    static Sprite Circle() => Make("circle", 144, 144, (u, v) => RoundMask(u, v, 144, 144, 72, Color.white), 0);

    static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }

    // ---------- Assets ----------
    static Sprite Make(string name, int w, int h, Func<float, float, Color> pixel, int border)
    {
        string path = Root + "/Sprites/ui_" + name + ".png";
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                Color sum = Color.clear; float alpha = 0;
                for (int i = 0; i < 4; i++)
                {
                    var c = pixel((x + .25f + .5f * (i % 2)) / w, (y + .25f + .5f * (i / 2)) / h);
                    sum += c * c.a; alpha += c.a;
                }
                Color result = alpha > 0 ? sum / alpha : Color.white;
                result.a = alpha / 4;
                tex.SetPixel(x, y, result);
            }
        File.WriteAllBytes(path, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
        return Import(path, border);
    }

    static Sprite Import(string path, int border)
    {
        AssetDatabase.ImportAsset(path);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.spriteBorder = Vector4.one * border;
        imp.spritePixelsPerUnit = border > 0 ? 300 : 100;
        imp.mipmapEnabled = false;
        imp.alphaIsTransparency = true;
        imp.wrapMode = TextureWrapMode.Clamp;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static byte[] Download(string url)
    {
        using (var req = UnityWebRequest.Get(url))
        {
            req.timeout = 20;
            var op = req.SendWebRequest();
            while (!op.isDone) System.Threading.Thread.Sleep(20);
            if (req.result == UnityWebRequest.Result.Success) return req.downloadHandler.data;
            Debug.LogWarning("Download failed (" + req.error + "): " + url);
            return null;
        }
    }

    // Uses your own Sprites/backdrop or Sprites/avatar (.png/.jpg) if present, else downloads it
    static Sprite Remote(string name, string url)
    {
        foreach (var ext in new[] { ".png", ".jpg" })
            if (File.Exists(Root + "/Sprites/" + name + ext)) return Import(Root + "/Sprites/" + name + ext, 0);
        var data = Download(url);
        if (data == null || data.Length < 4 || (data[0] != 0x89 && data[0] != 0xFF))
        {
            Debug.LogWarning("Add " + Root + "/Sprites/" + name + ".png yourself, then rebuild.");
            return null;
        }
        string path = Root + "/Sprites/" + name + (data[0] == 0x89 ? ".png" : ".jpg");
        File.WriteAllBytes(path, data);
        return Import(path, 0);
    }

    static Font LoadFont(string file, string url)
    {
        string path = Root + "/Fonts/" + file;
        if (!File.Exists(path))
        {
            var data = Download(url);
            if (data != null) { File.WriteAllBytes(path, data); AssetDatabase.ImportAsset(path); }
        }
        var font = AssetDatabase.LoadAssetAtPath<Font>(path);
#if UNITY_2022_2_OR_NEWER
        return font ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
#else
        return font ? font : Resources.GetBuiltinResource<Font>("Arial.ttf");
#endif
    }
}