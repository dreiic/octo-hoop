using System;
using System.IO;
using System.Linq;
using OctoHook.Production;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace OctoHook.Editor
{
    public static class ProductionSceneAuthoring
    {
        const string Root = "Assets/OctoHook/";
        const string Settings = Root + "Settings/Production/";
        const string Prefabs = Root + "Prefabs/Production/";
        public const string ScenePath = Root + "Scenes/OctoEndless.unity";

        [MenuItem("Octo Hook/Production/Create Endless Scene")]
        public static void CreateScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Create();
        }

        public static string Create()
        {
            if (File.Exists(ScenePath))
            {
                EditorSceneManager.OpenScene(ScenePath);
                return ScenePath;
            }

            Directory.CreateDirectory(Settings);
            Directory.CreateDirectory(Prefabs);
            AssetDatabase.Refresh();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var theme = CreateTheme();
            var camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener), typeof(DynamicCamera2D));
            camera.tag = "MainCamera";
            camera.transform.position = new Vector3(2.1f, 1.2f, -10);
            var view = camera.GetComponent<Camera>();
            view.orthographic = true;
            view.orthographicSize = 11f;
            view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = theme.BackgroundColor;
            var background = Child("Kitchen background", camera.transform, Vector2.zero);
            var paper = Render(background, SpriteAt("Backgrounds/Arcade_Kitchen.png"), Color.white, -100);
            background.AddComponent<ProductionBackdrop>();
            Ref(background.GetComponent<ProductionBackdrop>(), "art", paper);

            var root = new GameObject("Endless Game");
            var services = root.transform;
            var save = root.AddComponent<SaveManager>();
            var game = root.AddComponent<GameManager>();
            var analytics = root.AddComponent<AnalyticsManager>();
            var ads = root.AddComponent<AdManager>();
            var combo = root.AddComponent<ComboManager>();
            var shop = root.AddComponent<ShopManager>();
            var retention = root.AddComponent<RetentionSystem>();
            var sound = root.AddComponent<AudioManager>();
            var generator = Child("Level Generator", services, Vector2.zero).AddComponent<Production.LevelGenerator>();
            Ref(generator, "theme", theme);

            var avatar = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Prefabs/Octo.prefab");
            var player = ((GameObject)PrefabUtility.InstantiatePrefab(avatar, scene)).GetComponent<OctoPlayer>();
            player.transform.SetParent(services, false);
            player.transform.position = new Vector2(0, .6f);
            player.gameObject.tag = "Player";
            player.anchors = Array.Empty<HookAnchor>();
            player.view = view;
            PrefabUtility.RecordPrefabInstancePropertyModifications(player);
            var bridge = player.gameObject.AddComponent<PlayerBridge>();
            var control = player.gameObject.AddComponent<OctoControl>();
            control.player = player;
            var motor = player.gameObject.AddComponent<OctoMotorBridge>();
            Ref(bridge, "body", player.body);
            Ref(bridge, "motorComponent", motor);
            Ref(motor, "generator", generator);
            Ref(motor, "physicsProfile", AssetDatabase.LoadAssetAtPath<OctoPhysicsProfile>(Root + "Settings/Generation/Physics.asset"));
            Ref(camera.GetComponent<DynamicCamera2D>(), "target", player.body);

            var events = Child("Event System", services, Vector2.zero).AddComponent<UnityEngine.EventSystems.EventSystem>();
#if ENABLE_INPUT_SYSTEM
            events.gameObject.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>().AssignDefaultActions();
#else
            events.gameObject.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
#endif
            control.events = events;
            var ui = Child("Interface", services, Vector2.zero).AddComponent<UIManager>();
            Ref(ui, "game", game);
            Ref(ui, "retention", retention);
            Ref(ui, "kit", OctoPolishAuthoring.CreateKit());
            Ref(ui, "font", AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Root + "Art/Fonts/DM-Sans SDF.asset"));
            Ref(game, "generator", generator);
            var modeConfig = new SerializedObject(game);
            modeConfig.FindProperty("persistAcrossScenes").boolValue = false;
            modeConfig.ApplyModifiedPropertiesWithoutUndo();
            Ref(game, "player", bridge);
            Ref(game, "uiComponent", ui);
            Ref(shop, "octoPoses", player.poses);
            Ref(shop, "ropeRenderer", player.tentacle.outer);
            WireCatalog(shop);
            WireSound(root, sound);

            var juice = root.AddComponent<JuiceAndHaptics>();
            Ref(juice, "cameraEffects", camera.GetComponent<DynamicCamera2D>());
            Ref(juice, "hookBurst", Particles(services, "Hook spark", new Color(.62f, 1, .87f), .3f));
            Ref(juice, "releaseBurst", Particles(services, "Release trail", Color.white, .24f));
            Ref(juice, "bounceBurst", Particles(services, "Bumper burst", new Color(1, .64f, .46f), .45f));
            Ref(juice, "finishConfetti", Particles(services, "Finish confetti", new Color(.35f, .86f, .74f), .65f));

            EditorSceneManager.SaveScene(scene, ScenePath);
            if (!EditorBuildSettings.scenes.Any(entry => entry.path == ScenePath))
                EditorBuildSettings.scenes = EditorBuildSettings.scenes.Concat(new[] { new EditorBuildSettingsScene(ScenePath, true) }).ToArray();
            AssetDatabase.SaveAssets();
            AddEndlessEntry();
            EditorSceneManager.OpenScene(ScenePath);
            return ScenePath;
        }

        public static void AddEndlessEntry()
        {
            var scene = EditorSceneManager.OpenScene(Root + "Scenes/OctoHook.unity");
            var game = UnityEngine.Object.FindAnyObjectByType<OctoGame>();
            var levels = game.homePanel.transform.Find("Home actions/Levels");
            if (levels == null) throw new InvalidOperationException("The campaign home is missing the Levels action.");
            var existing = levels.parent.Find("Endless");
            if (existing != null) return;

            var layout = (RectTransform)levels;
            float y = layout.anchoredPosition.y;
            layout.anchoredPosition = new Vector2(0, y);
            var copy = UnityEngine.Object.Instantiate(levels.gameObject, levels.parent);
            copy.name = "Endless";
            var endlessRect = (RectTransform)copy.transform;
            endlessRect.anchoredPosition = new Vector2(((RectTransform)levels.parent).rect.width - layout.rect.width, y);
            copy.GetComponentInChildren<TMP_Text>(true).text = "Endless";
            var button = copy.GetComponent<UnityEngine.UI.Button>();
            while (button.onClick.GetPersistentEventCount() > 0)
                UnityEventTools.RemovePersistentListener(button.onClick, 0);
            UnityEventTools.AddPersistentListener(button.onClick, game.UiClick);
            UnityEventTools.AddPersistentListener(button.onClick, game.OpenEndless);
            EditorSceneManager.SaveScene(scene);
        }

        static LevelThemeData CreateTheme()
        {
            string themePath = Settings + "CopperKitchen.asset";
            var theme = AssetDatabase.LoadAssetAtPath<LevelThemeData>(themePath);
            if (theme != null && theme.IsComplete) return theme;
            if (theme == null)
            {
                theme = ScriptableObject.CreateInstance<LevelThemeData>();
                AssetDatabase.CreateAsset(theme, themePath);
            }
            var hook = new GameObject("Hook", typeof(HookAnchor), typeof(SwingHook2D));
            Render(Child("Wall hook", hook.transform, new Vector2(.04f, .29f)), Prop("WallHook"), Color.white, 4).transform.localScale = Vector3.one * .79f;
            var cue = Render(Child("Latch cue", hook.transform, Vector2.zero), SpriteAt("Interface/Ring.png"), Color.white, 5);
            hook.GetComponent<HookAnchor>().cue = cue;
            Ref(theme, "hookPrefab", Prefab(hook));

            var platform = new GameObject("Start Platform");
            var platformBox = platform.AddComponent<BoxCollider2D>();
            platformBox.size = new Vector2(2.65f, .36f);
            platformBox.offset = new Vector2(-1.72f, 0);
            RenderTiled(Child("Platform art", platform.transform, new Vector2(-1.43f, 0)),
                Prop("KitchenPlatform"), new Vector2(2.8f, .78f), Color.white, 2);
            Ref(theme, "startPlatformPrefab", Prefab(platform));

            var hazard = new GameObject("Hazard");
            hazard.AddComponent<BoxCollider2D>().isTrigger = true;
            hazard.AddComponent<DeathZone2D>();
            RenderTiled(hazard, SpriteAt("Interface/Rounded.png"), Vector2.one, theme.HazardColor, 3);
            Ref(theme, "obstaclePrefab", Prefab(hazard));

            var bumper = new GameObject("Speed Bumper");
            var bumperBox = bumper.AddComponent<BoxCollider2D>();
            bumperBox.size = new Vector2(3.6f, .54f);
            bumperBox.isTrigger = true;
            bumper.AddComponent<Bumper2D>();
            RenderTiled(bumper, SpriteAt("Interface/Rounded.png"), new Vector2(3.6f, .37f), new Color(1, .52f, .43f), 4);
            Ref(theme, "bumperPrefab", Prefab(bumper));

            var coin = new GameObject("Coin");
            var coinBox = coin.AddComponent<CircleCollider2D>();
            coinBox.radius = .28f;
            coinBox.isTrigger = true;
            coin.AddComponent<CoinPickup2D>();
            RenderTiled(coin, Prop("WaterDrop"), new Vector2(.46f, .46f), theme.CoinColor, 5);
            Ref(theme, "coinPrefab", Prefab(coin));

            var finish = new GameObject("Finish Line");
            finish.AddComponent<BoxCollider2D>().isTrigger = true;
            AddFinishGuide(finish);
            var marker = RenderTiled(finish, Prop("EmptyGlass"), new Vector2(1.9f, 1.72f), new Color(.76f, 1, .92f), 5);
            marker.name = "Water finish";
            Ref(theme, "finishLinePrefab", Prefab(finish));

            var death = new GameObject("Death Zone");
            death.AddComponent<BoxCollider2D>().isTrigger = true;
            death.AddComponent<DeathZone2D>();
            Ref(theme, "deathZonePrefab", Prefab(death));
            return theme;
        }

        static void WireCatalog(ShopManager shop)
        {
            Color mint = new Color(.62f, 1f, .81f), violet = new Color(.79f, .68f, 1f), gold = new Color(1f, .82f, .39f);
            var items = new[] {
                Item("skin_default", "Classic Coral", CosmeticKind.Skin, CosmeticUnlock.Coins, Color.white),
                Item("skin_mint", "Mint Splash", CosmeticKind.Skin, CosmeticUnlock.Coins, mint),
                Item("skin_jam", "Blackberry Jam", CosmeticKind.Skin, CosmeticUnlock.RewardedAds, violet),
                Item("skin_daily_7", "Golden Hour", CosmeticKind.Skin, CosmeticUnlock.DailyReward, gold),
                Item("trail_default", "Classic Rope", CosmeticKind.Trail, CosmeticUnlock.Coins, Color.white),
                Item("trail_mint", "Seafoam Rope", CosmeticKind.Trail, CosmeticUnlock.LevelMilestone, mint, 5),
                Item("trail_gold", "Honey Rope", CosmeticKind.Trail, CosmeticUnlock.RewardedAds, gold)
            };
            var config = new SerializedObject(shop);
            var list = config.FindProperty("catalog");
            list.arraySize = items.Length;
            for (int i = 0; i < items.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
            config.ApplyModifiedPropertiesWithoutUndo();
        }

        static CosmeticItemSO Item(string id, string label, CosmeticKind kind, CosmeticUnlock unlock, Color color, int level = 5)
        {
            string path = Settings + id + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<CosmeticItemSO>(path);
            if (existing != null) return existing;
            var item = ScriptableObject.CreateInstance<CosmeticItemSO>();
            var data = new SerializedObject(item);
            data.FindProperty("id").stringValue = id;
            data.FindProperty("displayName").stringValue = label;
            data.FindProperty("kind").enumValueIndex = (int)kind;
            data.FindProperty("unlock").enumValueIndex = (int)unlock;
            data.FindProperty("color").colorValue = color;
            data.FindProperty("requiredLevel").intValue = level;
            data.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(item, path);
            return item;
        }

        static void WireSound(GameObject root, AudioManager audio)
        {
            var source = root.AddComponent<AudioSource>();
            source.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/8Bit Music - 062022/9. Track 9.wav");
            source.loop = true;
            source.playOnAwake = false;
            source.volume = .21f;
            Ref(audio, "music", source);
            Ref(audio, "menuMusic", AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/8Bit Music - 062022/1. Track 1.wav"));
            var numbers = new[] { "18", "05", "08", "28", "17", "42", "31", "21" };
            var data = new SerializedObject(audio);
            var list = data.FindProperty("sounds");
            list.arraySize = numbers.Length;
            for (int i = 0; i < numbers.Length; i++)
            {
                var entry = list.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("Cue").enumValueIndex = i;
                entry.FindPropertyRelative("Clip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(
                    "Assets/Casual Game Sounds U6/CasualGameSounds/DM-CGS-" + numbers[i] + ".wav");
            }
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        static ParticleSystem Particles(Transform parent, string label, Color color, float lifetime)
        {
            var burst = Child(label, parent, Vector2.zero).AddComponent<ParticleSystem>();
            var main = burst.main;
            main.playOnAwake = false;
            main.loop = false;
            main.startColor = color;
            main.startSpeed = new ParticleSystem.MinMaxCurve(1f, 3f);
            main.startSize = new ParticleSystem.MinMaxCurve(.1f, .22f);
            main.startLifetime = lifetime;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = burst.emission;
            emission.enabled = false;
            var renderer = burst.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(Root + "Materials/Splash.mat");
            renderer.sortingOrder = 12;
            return burst;
        }

        static GameObject Child(string name, Transform parent, Vector2 location)
        {
            var child = new GameObject(name);
            child.transform.SetParent(parent, false);
            child.transform.localPosition = location;
            return child;
        }

        static SpriteRenderer Render(GameObject target, Sprite sprite, Color color, int order)
        {
            var renderer = target.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sortingOrder = order;
            return renderer;
        }

        static SpriteRenderer RenderTiled(GameObject target, Sprite sprite, Vector2 size, Color color, int order)
        {
            var renderer = Render(target, sprite, color, order);
            renderer.drawMode = SpriteDrawMode.Sliced;
            renderer.size = size;
            return renderer;
        }

        static Sprite Prop(string name) => AssetDatabase.LoadAllAssetsAtPath(Root + "Art/Props/Arcade_Props.png")
            .OfType<Sprite>().Single(sprite => sprite.name == name);
        static Sprite SpriteAt(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(Root + "Art/" + path);

        public static void AddFinishGuide(GameObject finish)
        {
            var receiver = finish.GetComponent<FinishLine2D>();
            if (receiver == null) receiver = finish.AddComponent<FinishLine2D>();
            var line = finish.GetComponent<LineRenderer>();
            if (line == null) line = finish.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.positionCount = 2;
            line.startWidth = .13f;
            line.endWidth = .07f;
            line.startColor = new Color(.20f, .75f, .69f, .76f);
            line.endColor = new Color(.20f, .75f, .69f, .45f);
            line.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(Root + "Materials/Splash.mat");
            line.sortingOrder = 1;
            Ref(receiver, "guide", line);
            receiver.Configure(7.5f);
        }

        static GameObject Prefab(GameObject root)
        {
            string path = Prefabs + root.name.Replace(" ", "") + ".prefab";
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null) asset = PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return asset;
        }

        static void Ref(UnityEngine.Object target, string field, UnityEngine.Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
