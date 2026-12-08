using System;
using System.Linq;
using OctoHook;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class OctoInterfaceAuthoring
{
    const string Root = "Assets/OctoHook/";
    const string Art = Root + "Art/";
    const float Unit = 540f / 390f;
    const float DesignHeight = 960f / Unit;
    static readonly Color Ink = ColorHex("182E30");
    static readonly Color Deep = ColorHex("152D2C");
    static readonly Color Teal = ColorHex("245652");
    static readonly Color Cream = ColorHex("FFF2D9");
    static readonly Color Paper = ColorHex("FFF8E8");
    static readonly Color Amber = ColorHex("FFAF59");
    static readonly Color AmberEdge = ColorHex("A84D29");
    static readonly Color Mint = ColorHex("86D6C3");
    static readonly Color Mist = ColorHex("E0EEE0");
    static readonly Color Sand = ColorHex("B89F7A");
    static readonly Color Sage = ColorHex("A1ACA0");
    static readonly Vector2 Top = new(.5f, 1f);
    static readonly Vector2 Center = new(.5f, .5f);
    static readonly Vector2 TopLeft = new(0, 1);
    static readonly Vector2 Bottom = new(.5f, 0f);

    static readonly string[] Levels =
    {
        "First Splash", "Catch and Release", "Spoon Spring", "Swinging Ladle", "Open Sesame",
        "High Road", "Updraft", "Under the Tray", "Spoon Relay", "Kitchen Finale"
    };

    static readonly string[] Tips =
    {
        "", "Hold to grab", "Release, then grab the next ring", "Land on the spoon handle",
        "Grab when the ladle ring lights up", "Swing through the amber switch", "Take the high ring for the upper drop",
        "Release into the updraft", "Swing low under the tray", "Bounce, then grab the ladle", "Follow the rings. Use the mitt if needed."
    };

    static Sprite rounded, circle, drop, grip, flight, cheer, glass, counter, hook, lockIcon, pause, settings, kitchen;
    static TMP_FontAsset display, body;
    static Material wordmarkOutline;
    static Texture2D fade;

    [MenuItem("Octo Hook/Rebuild interface")]
    public static string Rebuild()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Exit Play Mode before rebuilding the Octo Hook interface.");
        for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
            if (UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty)
                throw new InvalidOperationException("Save the open scene changes before rebuilding the Octo Hook interface.");

        LoadArtwork();
        var previous = EditorSceneManager.GetSceneManagerSetup();
        int updated = 0;
        try
        {
            foreach (var name in OctoGame.Scenes)
            {
                var scene = EditorSceneManager.OpenScene(Root + "Scenes/" + name + ".unity", OpenSceneMode.Single);
                var chapterGame = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<OctoGame>(true)).FirstOrDefault();
                if (chapterGame != null && chapterGame.Chapter != null)
                    continue;
                RebuildScene();
if (!EditorSceneManager.SaveScene(scene))
                    throw new InvalidOperationException("Could not save " + scene.path);
                updated++;
            }
        }
        finally
        {
            EditorSceneManager.RestoreSceneManagerSetup(previous);
        }
        AssetDatabase.SaveAssets();
        return $"Saved the redesigned interface in {updated} scenes.";
    }

    static void LoadArtwork()
    {
        rounded = SpriteAt("Interface/Rounded.png");
        circle = SpriteAt("Interface/Dot.png");
        pause = SpriteAt("Interface/ArcadePause.png");
        settings = SpriteAt("Interface/ArcadeSettings.png");
        lockIcon = SpriteAt("Interface/ArcadeLock.png");
        kitchen = SpriteAt("Backgrounds/Arcade_Kitchen.png");
        drop = SpriteAt("Props/Arcade_Props.png", "WaterDrop");
        glass = SpriteAt("Props/Arcade_Props.png", "EmptyGlass");
        counter = SpriteAt("Props/Arcade_Props.png", "KitchenPlatform");
        hook = SpriteAt("Props/Arcade_Props.png", "WallHook");
        grip = SpriteAt("Characters/Octo_Arcade_Poses.png", "Grip");
        flight = SpriteAt("Characters/Octo_Arcade_Poses.png", "Flight");
        cheer = SpriteAt("Characters/Octo_Arcade_Poses.png", "Cheer");
        fade = AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "Interface/MenuFade.png");
        if (fade == null)
            throw new InvalidOperationException("Missing menu fade texture.");
        display = FontAsset("LilitaOne-Regular");
        body = FontAsset("DM-Sans");
        const string outlinePath = Art + "Fonts/Wordmark Outline.mat";
        wordmarkOutline = AssetDatabase.LoadAssetAtPath<Material>(outlinePath);
        if (wordmarkOutline == null)
        {
            wordmarkOutline = new Material(display.material);
            wordmarkOutline.SetColor(ShaderUtilities.ID_OutlineColor, Ink);
            wordmarkOutline.SetFloat(ShaderUtilities.ID_OutlineWidth, .13f);
            wordmarkOutline.EnableKeyword("OUTLINE_ON");
            AssetDatabase.CreateAsset(wordmarkOutline, outlinePath);
        }
    }

    static Sprite SpriteAt(string path, string sprite = null)
    {
        var asset = sprite == null ? AssetDatabase.LoadAssetAtPath<Sprite>(Art + path) :
            AssetDatabase.LoadAllAssetsAtPath(Art + path).OfType<Sprite>().FirstOrDefault(item => item.name == sprite);
        return asset != null ? asset : throw new InvalidOperationException($"Missing UI art {path} {sprite}");
    }

    static TMP_FontAsset FontAsset(string name)
    {
        string path = Art + "Fonts/" + name;
        var asset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path + " SDF.asset");
        if (asset != null)
            return asset;

        var font = AssetDatabase.LoadAssetAtPath<Font>(path + ".ttf");
        asset = TMP_FontAsset.CreateFontAsset(font, 72, 8, GlyphRenderMode.SDFAA, 1024, 1024);
        if (asset == null || asset.material == null || asset.material.shader == null)
            throw new InvalidOperationException("Could not create font asset " + name);
        var characters = new string(Enumerable.Range(32, 95).Select(value => (char)value).ToArray());
        asset.TryAddCharacters(characters + "…");
        AssetDatabase.CreateAsset(asset, path + " SDF.asset");
        asset.material.name = name + " Material";
        asset.atlasTexture.name = name + " Atlas";
        AssetDatabase.AddObjectToAsset(asset.material, asset);
        AssetDatabase.AddObjectToAsset(asset.atlasTexture, asset);
        return asset;
    }

    static void RebuildScene()
    {
        var game = Object.FindAnyObjectByType<OctoGame>();
        var frame = Object.FindAnyObjectByType<PortraitFrame>();
        var events = Object.FindAnyObjectByType<EventSystem>();
        if (game == null || frame == null || frame.safe == null || events == null)
            throw new InvalidOperationException("Scene must have a game, safe area, and EventSystem.");

        var safe = frame.safe;
        var canvas = safe.GetComponentInParent<Canvas>();
        var scaler = canvas.GetComponent<CanvasScaler>();
        scaler.referenceResolution = new Vector2(540, 960);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        foreach (var panel in new[] { game.homePanel, game.levelPanel, game.hud, game.pausePanel,
            game.settingsPanel, game.resultPanel, game.failPanel })
            if (panel != null)
                Object.DestroyImmediate(panel);
        var previousBackdrop = canvas.transform.Find("Menu Backdrop");
        if (previousBackdrop != null)
            Object.DestroyImmediate(previousBackdrop.gameObject);

        game.tutorial = null;
        game.tutorialText = null;
        game.tutorialFade = null;
        if (game.level == 0)
        {
            var backdrop = Stretch("Menu Backdrop", canvas.transform);
            backdrop.SetAsFirstSibling();
            Paint(backdrop, Color.white, kitchen);
            var cover = backdrop.gameObject.AddComponent<AspectRatioFitter>();
            cover.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            cover.aspectRatio = kitchen.rect.width / kitchen.rect.height;
            Home(game, safe);
            LevelSelect(game, safe);
        }
        else
        {
            Gameplay(game, safe);
            Pause(game, safe);
            Results(game, safe);
            Failure(game, safe);
        }
        Settings(game, safe);
        OctoPolishAuthoring.StyleCampaign(game);
        events.firstSelectedGameObject = game.level == 0 ? game.playLabel.GetComponentInParent<Button>().gameObject : null;
        foreach (var panel in new[] { game.levelPanel, game.pausePanel, game.settingsPanel, game.resultPanel, game.failPanel })
            if (panel != null)
                panel.SetActive(false);
    }

    static void Home(OctoGame game, RectTransform safe)
    {
        var root = Stretch("Home", safe);
        game.homePanel = root.gameObject;
        Paint(Relative("Wall glaze", root, Vector2.up, Vector2.one, new Vector2(0, -270), Vector2.zero),
            new Color(1f, .94f, .79f, .24f));

        var vignette = Relative("Lower vignette", root, Vector2.zero, Vector2.right, Vector2.zero, new Vector2(0, 244));
        var gradient = vignette.gameObject.AddComponent<RawImage>();
        gradient.texture = fade;
        gradient.color = Deep;
        gradient.raycastTarget = false;

        var logo = Place("Wordmark", root, Top, -171, 59, 342, 163);
        logo.localRotation = Quaternion.Euler(0, 0, 4);
        Label("OCTO", Box("Upper shadow", logo, 2, 5, 338, 96), 88, ColorHex("9B542C"));
        Label("OCTO", Box("Upper title", logo, 0, 0, 338, 96), 88, Ink);
        Label("HOOK", Box("Lower shadow", logo, 3, 81, 339, 88), 82, ColorHex("9A4429"));
        var word = Label("HOOK", Box("Lower title", logo, 0, 75, 339, 88), 82, ColorHex("F07D3D"));
        word.fontSharedMaterial = wordmarkOutline;

        var vignetteCenter = SceneArtRoot(root, "Illustration", .62f);
        Ellipse("Hero halo", vignetteCenter, 61, 208, 267, 257, Alpha(ColorHex("FFEBC3"), .62f));
        Ellipse("Hero highlight", vignetteCenter, 94, 230, 201, 197, Alpha(ColorHex("FFF3D6"), .37f));
        VisibleArt(vignetteCenter, hook, 296, 226, 43, 63, new Rect(121, 92, 169, 249));
        VisibleArt(vignetteCenter, grip, 48, 251, 271, 199, new Rect(18, 106, 470, 345));

        var goal = SceneArtRoot(root, "Kitchen counter and glass", .42f);
        VisibleArt(goal, counter, 208, 480, 192, 101, new Rect(13, 109, 391, 204));
        Ellipse("Water", goal, 263, 472, 69, 19, Alpha(ColorHex("53BBB2"), .91f));
        VisibleArt(goal, glass, 243, 404, 110, 126, new Rect(94, 75, 234, 267));
        VisibleArt(goal, drop, 220, 424, 14, 19, new Rect(142, 113, 136, 189));
        VisibleArt(goal, drop, 354, 447, 11, 15, new Rect(142, 113, 136, 189));

        var actions = Place("Home actions", root, Bottom, -167, -153, 334, 120);
        var main = Action(game, "Play", actions, 0, 0, 334, 62, game.StartUnlocked, Amber, AmberEdge);
        game.playLabel = main.GetComponentInChildren<TMP_Text>();
        Action(game, "Levels", actions, 0, 72, 161, 49, game.Levels, Paper, Sand);
        Action(game, "Endless", actions, 173, 72, 161, 49, game.OpenEndless, Paper, Sand);
        var icon = Place("Settings action", root, Vector2.one, -68, 26, 45, 45);
        IconButton(game, "Settings", icon, settings, game.Settings);
    }

    static void LevelSelect(OctoGame game, RectTransform safe)
    {
        var root = Stretch("Levels", safe);
        game.levelPanel = root.gameObject;
        Paint(root, Alpha(ColorHex("FFF1D0"), .87f));
        var content = Place("Level selector", root, Top, -172, 24, 344, 613);
        Action(game, "Back", content, 0, 3, 103, 45, game.CloseLevels, Teal, Deep, Cream);
        Label("Levels", Box("Heading", content, 0, 63, 344, 58), 49, Ink, false, TextAlignmentOptions.MidlineLeft);
        var grid = Box("Level grid", content, 0, 135, 344, 447);
        var layout = grid.gameObject.AddComponent<GridLayoutGroup>();
        layout.cellSize = new Vector2(167, 83) * Unit;
        layout.spacing = new Vector2(10, 8) * Unit;
        layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        layout.constraintCount = 2;
        game.levelButtons = new Button[Levels.Length];
        game.levelRecords = new TMP_Text[Levels.Length];
        game.levelBadges = new Image[Levels.Length];
        game.lockedBadge = lockIcon;
        game.dropBadge = drop;
        for (int index = 0; index < Levels.Length; index++)
        {
            var tile = Box((index + 1).ToString("00"), grid, 0, 0, 167, 83);
            Paint(Box("Tile edge", tile, 0, 0, 167, 83), ColorHex("C0BBAB"), rounded, 15);
            var fill = Paint(Box("Tile surface", tile, 1.2f, 1.2f, 164.6f, 80.6f), Paper, rounded, 14);
            game.levelButtons[index] = Interactive(tile, fill);
            Label((index + 1).ToString("00"), Box("Number", tile, 12, 7, 42, 27), 21, Teal, false, TextAlignmentOptions.MidlineLeft);
            Label(Levels[index], Box("Level name", tile, 12, 31, 146, 25), 15, Ink, true, TextAlignmentOptions.MidlineLeft);
            game.levelRecords[index] = Label("0 / 3", Box("Best drops", tile, 12, 56, 125, 19), 13, Teal, true, TextAlignmentOptions.MidlineLeft);
            game.levelBadges[index] = Paint(Box("Level status", tile, 128, 3, 35, 35), Color.white, drop);
        }
    }

    static void Gameplay(OctoGame game, RectTransform safe)
    {
        var root = Stretch("HUD", safe);
        game.hud = root.gameObject;
        var scrim = Relative("HUD scrim", root, Vector2.up, Vector2.one, new Vector2(0, -110), Vector2.zero);
        var gradient = scrim.gameObject.AddComponent<RawImage>();
        gradient.texture = fade;
        gradient.uvRect = new Rect(0, 1, 1, -1);
        gradient.color = Alpha(Deep, .58f);
        gradient.raycastTarget = false;

        var step = Place("Level progress", root, Vector2.up, 20, 26, 101, 45);
        Paint(step, Paper, rounded, 14);
        Label($"{game.level:00} / {OctoGame.LevelCount}", Stretch("Level number", step), 21, Ink);

        var count = Place("Drop counter", root, Vector2.up, 132, 26, 112, 45);
        Paint(count, Paper, rounded, 14);
        VisibleArt(count, drop, 11, 10, 17, 24, new Rect(142, 113, 136, 189));
        game.dropCount = Label("0 / 3", Box("Total", count, 33, 0, 70, 45), 21, Ink);
        var pauseAction = Place("Pause action", root, Vector2.one, -65, 26, 45, 45);
        IconButton(game, "Pause", pauseAction, pause, game.Pause);

        var tip = Place("Level tip", root, Bottom, -173, -90, 346, 56);
        Paint(tip, Alpha(Deep, .94f), rounded, 16);
        var label = Label(Tips[game.level], Box("Tip", tip, 12, 1, 322, 54), game.level == 1 ? 22 : 16,
            Cream, game.level != 1);
        if (game.level == 1)
        {
            game.tutorial = tip.gameObject;
            game.tutorialFade = tip.gameObject.AddComponent<CanvasGroup>();
            game.tutorialFade.blocksRaycasts = false;
            game.tutorialText = label;
        }
    }

    static void Pause(OctoGame game, RectTransform safe)
    {
        var panel = Modal(safe, "Pause", 315, Amber, out game.pausePanel);
        Label("Paused", Box("Heading", panel, 14, 23, 314, 53), 43, Ink);
        Action(game, "Resume", panel, 24, 100, 294, 62, game.Resume, Amber, AmberEdge);
        Action(game, "Retry", panel, 24, 176, 142, 49, game.Retry, Paper, Sand);
        Action(game, "Settings", panel, 176, 176, 142, 49, game.Settings, Paper, Sand);
        Action(game, "Home", panel, 105, 239, 132, 49, game.Home, Mist, Sage);
    }

    static void Results(OctoGame game, RectTransform safe)
    {
        bool finale = game.level == OctoGame.LevelCount;
        var panel = Modal(safe, "Result", finale ? 325 : 397, Mint, out game.resultPanel);
        Ellipse("Cheer backdrop", panel, 128, 18, 86, 86, ColorHex("BCE3D4"));
        VisibleArt(panel, cheer, 128, 19, 86, 84, new Rect(80, 50, 351, 342));
        game.resultTitle = Label(finale ? "Kitchen complete!" : "Splash!",
            Box("Heading", panel, 14, 108, 314, 57), finale ? 35 : 49, Ink);
        game.reward = Box("Drop rewards", panel, 115, 178, 111, 39);
        game.rewardDrops = new Image[3];
        for (int i = 0; i < 3; i++)
            game.rewardDrops[i] = VisibleArt(game.reward, drop, i * 41, 0, 29, 39, new Rect(142, 113, 136, 189));
        game.nextButton = Action(game, "Next level", panel, 24, 241, 294, 62, game.Next, Amber, AmberEdge);
        game.nextButton.gameObject.SetActive(!finale);
        float secondaryY = finale ? 241 : 315;
        Action(game, "Retry", panel, 24, secondaryY, 150, 49, game.Retry, Paper, Sand);
        Action(game, "Home", panel, 186, secondaryY, 132, 49, game.Home, Mist, Sage);
    }

    static void Failure(OctoGame game, RectTransform safe)
    {
        var panel = Modal(safe, "Fall", 245, Amber, out game.failPanel);
        Ellipse("Character highlight", panel, 128, 19, 86, 80, ColorHex("FFE4B4"));
        VisibleArt(panel, flight, 120, 26, 102, 68, new Rect(51, 142, 402, 267));
        VisibleArt(panel, drop, 225, 42, 15, 21, new Rect(142, 113, 136, 189));
        Action(game, "Try Again", panel, 24, 101, 294, 62, game.Retry, Amber, AmberEdge);
        Action(game, "Home", panel, 105, 176, 132, 49, game.Home, Mist, Sage);
    }

    static void Settings(OctoGame game, RectTransform safe)
    {
        var panel = Modal(safe, "Settings", 350, Amber, out game.settingsPanel);
        Label("Settings", Box("Heading", panel, 14, 23, 314, 53), 43, Ink);
        game.soundSwitch = Toggle(game, "Sound", panel, 100, game.ToggleSound);
        game.musicSwitch = Toggle(game, "Music", panel, 155, game.ToggleMusic);
        game.hapticsSwitch = Toggle(game, "Haptics", panel, 210, game.ToggleHaptics);
        Action(game, "Back", panel, 90.5f, 277, 161, 49, game.CloseSettings, Paper, Sand);
    }

    static OctoSettingSwitch Toggle(OctoGame game, string name, RectTransform panel, float y, UnityAction change)
    {
        var row = Box(name, panel, 22, y, 298, 46);
        var button = Interactive(row, Paint(row, Mist, rounded, 13));
        Connect(game, button, change);
        var label = Label(name, Box("Label", row, 12, 0, 176, 46), 18, Ink, true, TextAlignmentOptions.MidlineLeft);
        var track = Paint(Box("Switch track", row, 207, 5, 75, 36), Teal, rounded, 18);
        var knob = Paint(Place("Switch knob", track.rectTransform, new Vector2(1, .5f), -32, -13, 26, 26),
            Paper, rounded, 13).rectTransform;
        // Keep the knob centered at its point anchor so the runtime switch can move between the two ends.
        knob.pivot = Center;
        knob.anchoredPosition = new Vector2(-19 * Unit, 0);
        var view = row.gameObject.AddComponent<OctoSettingSwitch>();
        var data = new SerializedObject(view);
        data.FindProperty("button").objectReferenceValue = button;
        data.FindProperty("track").objectReferenceValue = track;
        data.FindProperty("knob").objectReferenceValue = knob;
        data.FindProperty("label").objectReferenceValue = label;
        data.ApplyModifiedPropertiesWithoutUndo();
        return view;
    }

    static RectTransform Modal(RectTransform safe, string name, float height, Color accent, out GameObject panel)
    {
        var overlay = Stretch(name + " Overlay", safe);
        panel = overlay.gameObject;
        var backdrop = Relative("Dimmer", overlay, Vector2.zero, Vector2.one, new Vector2(-300, -300), new Vector2(300, 300));
        Paint(backdrop, Alpha(Deep, .74f)).raycastTarget = true;
        var card = Place(name + " Panel", overlay, Center, -171, -height * .5f, 342, height);
        Paint(Box("Shadow", card, 0, 9, 342, height), Alpha(Deep, .23f), rounded, 27);
        Paint(Box("Warm border", card, 0, 0, 342, height), ColorHex("D6AD73"), rounded, 28);
        var inside = Box("Panel surface", card, 1.6f, 1.6f, 338.8f, height - 3.2f);
        Paint(inside, Paper, rounded, 26);
        inside.gameObject.AddComponent<Mask>();
        Paint(Box("Accent", inside, 0, 0, 338.8f, 6.5f), accent);
        return card;
    }

    static Button IconButton(OctoGame game, string name, RectTransform parent, Sprite icon, UnityAction action)
    {
        var button = Action(game, name, parent, 0, 0, 45, 45, action, Teal, Deep, Cream, false);
        var face = button.GetComponent<ArcadeButtonMotion>().face;
        Paint(Box("Icon", face, 9.5f, 7.5f, 26, 26), Color.white, icon);
        return button;
    }

    static Button Action(OctoGame game, string title, Transform parent, float x, float y, float w, float h,
        UnityAction action, Color surface, Color edge, Color? labelColor = null, bool withLabel = true)
    {
        var root = Box(title, parent, x, y, w, h);
        var baseLayer = Box("Pressed edge", root, 0, 0, w, h - 5);
        Paint(baseLayer, edge, rounded, 17);
        var face = Box("Button face", root, 0, 0, w, h - 5);
        Paint(face, edge, rounded, 17);
        var fill = Paint(Box("Button surface", face, 1, 1, w - 2, h - 7), surface, rounded, 16);
        if (withLabel)
            Label(title, Stretch("Label", face), h >= 57 ? 24 : 20, labelColor ?? Ink);
        var button = Interactive(root, fill);
        fill.raycastTarget = false;
        Paint(root, Color.clear).raycastTarget = true;
        var motion = root.gameObject.AddComponent<ArcadeButtonMotion>();
        motion.face = face;
        motion.shadow = baseLayer;
        motion.pressDepth = 5 * Unit;
        baseLayer.anchoredPosition = Vector2.down * motion.pressDepth;
        Connect(game, button, action);
        return button;
    }

    static Button Interactive(RectTransform root, Image target)
    {
        target.raycastTarget = true;
        var button = root.gameObject.AddComponent<Button>();
        button.targetGraphic = target;
        var colors = button.colors;
        colors.highlightedColor = ColorHex("FFF5DF");
        colors.pressedColor = ColorHex("E9CEAF");
        colors.selectedColor = ColorHex("FFF3D5");
        colors.disabledColor = Color.white;
        colors.fadeDuration = .1f;
        button.colors = colors;
        return button;
    }

    static void Connect(OctoGame game, Button button, UnityAction action)
    {
        UnityEventTools.AddPersistentListener(button.onClick, game.UiClick);
        UnityEventTools.AddPersistentListener(button.onClick, action);
    }

    static RectTransform SceneArtRoot(RectTransform root, string name, float anchorY) =>
        Place(name, root, new Vector2(.5f, anchorY), -195, -DesignHeight * (1 - anchorY), 390, DesignHeight);

    static Image VisibleArt(RectTransform parent, Sprite sprite, float x, float y, float w, float h, Rect visible)
    {
        float scale = Mathf.Min(w / visible.width, h / visible.height);
        float left = x + (w - visible.width * scale) * .5f - visible.x * scale;
        float top = y + (h - visible.height * scale) * .5f - visible.y * scale;
        return Paint(Box(sprite.name, parent, left, top, sprite.rect.width * scale, sprite.rect.height * scale), Color.white, sprite);
    }

    static Image Ellipse(string name, RectTransform parent, float x, float y, float w, float h, Color color)
    {
        var rect = Box(name, parent, x, y, w, h);
        return Paint(rect, color, circle);
    }

    static Image Paint(RectTransform rect, Color color, Sprite sprite = null, float radius = 0)
    {
        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = false;
        if (radius > 0)
        {
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 28 / (sprite.pixelsPerUnit / 100f * radius * Unit);
        }
        return image;
    }

    static TMP_Text Label(string value, RectTransform rect, float size, Color tint, bool useBody = false,
        TextAlignmentOptions alignment = TextAlignmentOptions.Midline)
    {
        var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        label.font = useBody ? body : display;
        label.fontSize = size * Unit;
        label.fontStyle = useBody ? FontStyles.Bold : FontStyles.Normal;
        label.color = tint;
        label.alignment = alignment;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.raycastTarget = false;
        label.text = value;
        return label;
    }

    static RectTransform Box(string name, Transform parent, float x, float y, float w, float h) =>
        Place(name, parent, TopLeft, x, y, w, h);

    static RectTransform Place(string name, Transform parent, Vector2 anchor, float x, float y, float w, float h)
    {
        var rect = Node(name, parent);
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = TopLeft;
        rect.sizeDelta = new Vector2(w, h) * Unit;
        rect.anchoredPosition = new Vector2(x, -y) * Unit;
        return rect;
    }

    static RectTransform Stretch(string name, Transform parent) =>
        Relative(name, parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

    static RectTransform Relative(string name, Transform parent, Vector2 min, Vector2 max, Vector2 low, Vector2 high)
    {
        var rect = Node(name, parent);
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = low * Unit;
        rect.offsetMax = high * Unit;
        return rect;
    }

    static RectTransform Node(string name, Transform parent)
    {
        var node = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        node.SetParent(parent, false);
        return node;
    }

    static Color Alpha(Color value, float opacity)
    {
        value.a = opacity;
        return value;
    }

    static Color ColorHex(string value) =>
        ColorUtility.TryParseHtmlString("#" + value, out var color) ? color : Color.magenta;
}
