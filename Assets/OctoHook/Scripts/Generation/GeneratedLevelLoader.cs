using System;
using System.Collections.Generic;
using UnityEngine;

namespace OctoHook.Generation
{
    [DefaultExecutionOrder(-200)]
    public sealed class GeneratedLevelLoader : MonoBehaviour
    {
        [SerializeField] LevelDefinition definition;
        [SerializeField] ChapterDefinition chapter;
        [SerializeField] LevelObjectCatalog catalog;
[SerializeField] OctoPhysicsProfile profile;
        [SerializeField] OctoGame game;
        [SerializeField] Camera view;
        [SerializeField] PortraitFrame frame;
        [SerializeField] Transform bakedRoot;
        [SerializeField] string bakedLayoutHash;
        [SerializeField] TMPro.TMP_Text stageLabel;
        Transform generatedRoot;
        KitchenDressing dressing;
        /// <summary>Which chapter's kitchen theme the next level is dressed in (endless runs change it as they go).</summary>
        public int ThemeChapter { get; set; } = 1;
        public LevelDefinition Definition => definition;
        public OctoGame Game => game;

        void Awake()
        {
            dressing = KitchenDressing.Load();
            // The scene's fixed cupboards were placed for one hand-made level; generated levels bring their own.
            if (dressing != null)
                foreach (var decor in FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                    if (decor.name == "Lower cabinet" && decor.GetComponentInParent<Canvas>() == null) decor.gameObject.SetActive(false);
            // Endless runs use the same scene, UI and kitchen objects as the campaign: a chain of baked segments.
            if (OctoGame.RequestedEndless)
            {
                var library = SegmentLibrary.Load();
                if (library != null && library.Count > 0)
                {
                    catalog = library.catalog;
                    profile = library.physics;
                    if (bakedRoot != null) { bakedRoot.gameObject.SetActive(false); Destroy(bakedRoot.gameObject); bakedRoot = null; }
                    var run = gameObject.AddComponent<EndlessRun>();
                    game.ConfigureEndless(run);
                    run.Begin(this, library);
                    return;
                }
                Debug.LogWarning("No baked endless segment library; loading the campaign level instead.");
                OctoGame.RequestedEndless = false;
            }
            // The menu tells us which chapter was picked; the scene's own chapter is only the default.
            if (chapter != null && OctoGame.RequestedChapter != null) chapter = OctoGame.RequestedChapter;
            if (chapter != null)
            {
                int number = Mathf.Clamp(OctoGame.RequestedGeneratedLevel, 1, chapter.Count);
                definition = chapter.levels[number - 1];
                catalog = chapter.catalog;
                profile = chapter.physics;
                ThemeChapter = Mathf.Max(1, chapter.chapterNumber);
                game.ConfigureChapter(chapter, number);
            }
            else game.ConfigurePreview();
            if (chapter == null && definition != null && bakedRoot != null && bakedLayoutHash == definition.LayoutHash
                && definition.IsValidated(profile))
            {
                var player = bakedRoot.GetComponentInChildren<OctoPlayer>();
                player.ConfigurePhysics(profile, definition.bounds);
                Wire(player, definition.hint);
            }
            else Show(definition, definition != null ? definition.hint : null);
            if (stageLabel != null) stageLabel.text = definition.stage.ToString("00") + " / " + (chapter != null ? chapter.Count.ToString("00") : "04");
        }

        /// <summary>
        /// Builds <paramref name="level"/> in place of whatever is loaded now (no scene reload) and wires player,
        /// camera and HUD. Used for campaign levels and for every endless segment.
        /// </summary>
        public void Show(LevelDefinition level, string hint, string label = null)
        {
            if (level == null || !level.IsValidated(profile))
                throw new InvalidOperationException("Generated level requires current physical validation.");
            definition = level;
            if (bakedRoot != null) { bakedRoot.gameObject.SetActive(false); Destroy(bakedRoot.gameObject); bakedRoot = null; }
            if (generatedRoot != null) { generatedRoot.gameObject.SetActive(false); Destroy(generatedRoot.gameObject); }
            generatedRoot = new GameObject("Generated level").transform;
            generatedRoot.SetParent(transform, false);
            var player = Populate(generatedRoot, level, catalog, profile, game, view, false);
            Furnish(generatedRoot, level, catalog, dressing, ThemeChapter, frame != null ? frame.background : null);
            Wire(player, hint);
            if (label != null && stageLabel != null) stageLabel.text = label;
        }

        /// <summary>Adds the kitchen around a populated level and switches the wall to the chapter's theme.</summary>
        public static void Furnish(Transform root, LevelDefinition level, LevelObjectCatalog objects, KitchenDressing art, int chapter, SpriteRenderer wall)
        {
            if (art == null) return;
            var theme = art.Theme(chapter);
            if (theme == null) return;
            LevelDresser.HidePlatformArt(root, level);
            LevelDresser.Dress(root, level, objects, art, theme);
            var sprite = art.Wall(theme);
            if (wall != null && sprite != null) wall.sprite = sprite;
        }

        void Wire(OctoPlayer player, string hint)
        {
            game.player = player;
            game.controls.player = player;
            frame.follow = player;
            frame.followStart = definition.cameraStart;
            frame.followEnd = definition.cameraEnd;
            view.transform.position = new Vector3(definition.cameraStart, 0, -10);
            if (game.tutorialText != null) game.tutorialText.text = hint;
            game.tutorial = null;
        }

        public static OctoPlayer Populate(Transform root, LevelDefinition level, LevelObjectCatalog objects,
            OctoPhysicsProfile physics, OctoGame game, Camera camera, bool manual)
        {
            var anchors = new List<HookAnchor>();
            var gates = new List<PressureGate>();
            foreach (var placement in level.placements)
            {
                var entry = objects.Entry(placement.kind);
                if (placement.scale.x <= 0 || placement.scale.y <= 0)
                    throw new InvalidOperationException("Invalid object scale: " + placement.id);
                var go = Instantiate(entry.prefab, root);
                go.name = placement.id;
                go.transform.localScale = Vector3.Scale(go.transform.localScale, new Vector3(placement.scale.x, placement.scale.y, 1));
                go.transform.position = placement.point - Vector2.Scale(entry.interactionPoint, placement.scale);
                foreach (var anchor in go.GetComponentsInChildren<HookAnchor>(true)) anchors.Add(anchor);
                foreach (var ladle in go.GetComponentsInChildren<MovingLadle>(true))
                {
                    ladle.ManualSimulation = manual;
                    ladle.SetPhase(0);
                    ladle.swing = Mathf.Lerp(6f, 13f, (level.stage - 1) / 19f);
                }
                foreach (var spoon in go.GetComponentsInChildren<Spoon>(true)) spoon.ManualSimulation = manual;
                foreach (var gate in go.GetComponentsInChildren<PressureGate>(true)) gates.Add(gate);
foreach (var water in go.GetComponentsInChildren<GlassWater>(true)) water.game = game;
                foreach (var drop in go.GetComponentsInChildren<WaterDrop>(true)) drop.game = game;
            }
            var actor = Instantiate(objects.PlayerPrefab, root);
            actor.name = "Octo";
            actor.transform.position = level.spawn;
            var player = actor.GetComponent<OctoPlayer>();
            player.game = game;
            player.view = camera;
            player.anchors = anchors.ToArray();
            player.ManualSimulation = manual;
            player.ConfigurePhysics(physics, level.bounds);
            if (game == null) return player; // previews
            game.player = player;
            game.requiredGates = gates.ToArray();
            game.requiredSpoons = level.requireSpoon ? root.GetComponentsInChildren<Spoon>(true) : Array.Empty<Spoon>();
            game.requiredPads = level.requireRebound ? root.GetComponentsInChildren<ReboundPad>(true) : Array.Empty<ReboundPad>();
            game.requiredAir = level.requireAir ? root.GetComponentsInChildren<AirCurrent>(true) : Array.Empty<AirCurrent>();
            return player;
}
    }
}
