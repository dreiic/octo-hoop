using System;
using System.Collections.Generic;
using System.Linq;
using OctoHook;
using OctoHook.Production;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class OctoPolishAuthoring
{
    const string Root = "Assets/OctoHook/";
    const string KitRoot = "Assets/300Mind/2D Game UI Kit/";
    const string KitAsset = Root + "Settings/Production/OctoUiKit.asset";

    [MenuItem("Octo Hook/Production/Apply Imported UI Kit")]
    public static void ApplyFromMenu()
    {
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            Debug.Log(Apply());
    }

    public static string Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Exit Play Mode before applying the UI kit.");
        for (int i = 0; i < SceneManager.sceneCount; i++)
            if (SceneManager.GetSceneAt(i).isDirty)
                throw new InvalidOperationException("Save the open scenes before updating the UI kit.");

        CreateKit();
        AssetDatabase.SaveAssets();
        var setup = EditorSceneManager.GetSceneManagerSetup();
        int count = 0;
        try
        {
            foreach (var name in OctoGame.Scenes.Concat(new[] { "GeneratedKitchen", "OctoEndless" }).Distinct())
            {
                var scene = EditorSceneManager.OpenScene(Root + "Scenes/" + name + ".unity");
                foreach (var root in scene.GetRootGameObjects())
                {
                    foreach (var campaign in root.GetComponentsInChildren<OctoGame>(true))
                        StyleCampaign(campaign);
                    foreach (var liveUi in root.GetComponentsInChildren<UIManager>(true))
                        WireEndless(liveUi, AssetDatabase.LoadAssetAtPath<OctoUiKit>(KitAsset));
                }
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene))
                    throw new InvalidOperationException("Could not save " + scene.name);
                count++;
            }
        }
        finally { EditorSceneManager.RestoreSceneManagerSetup(setup); }
        AssetDatabase.SaveAssets();
        return $"Wired the 300Mind kit in {count} Octo Hook scenes.";
    }

    public static void StyleCampaign(OctoGame campaign)
    {
        var kit = AssetDatabase.LoadAssetAtPath<OctoUiKit>(KitAsset);
        if (kit == null || campaign == null) return;
        if (campaign.homePanel != null && campaign.homePanel.GetComponent<ArcadeHomeMotion>() == null)
            campaign.homePanel.AddComponent<ArcadeHomeMotion>();
        foreach (var panel in new[] { campaign.homePanel, campaign.levelPanel, campaign.hud, campaign.pausePanel,
            campaign.settingsPanel, campaign.resultPanel, campaign.failPanel })
        {
            if (panel == null) continue;
            if (panel != campaign.hud && panel.GetComponent<ArcadePanelMotion>() == null)
                panel.AddComponent<ArcadePanelMotion>();
            foreach (var button in panel.GetComponentsInChildren<Button>(true))
                StyleButton(button, kit);
        }
        if (campaign.dropCount != null && kit.numbers != null)
            campaign.dropCount.font = kit.numbers;
        if (campaign.tutorial != null)
        {
            var target = campaign.tutorial.transform;
            var cue = target.Find("Kit Icon");
            if (cue == null && kit.hand != null)
            {
                var image = Icon(target, kit.hand);
                image.rectTransform.anchorMin = image.rectTransform.anchorMax = new Vector2(0, .5f);
                image.rectTransform.anchoredPosition = new Vector2(19, 0);
                image.rectTransform.sizeDelta = new Vector2(20, 20);
            }
        }
    }

    static void StyleButton(Button button, OctoUiKit kit)
    {
        var motion = button.GetComponent<ArcadeButtonMotion>();
        if (motion == null || motion.face == null) return;
        string name = button.name;
        if (name == "Play" || name == "Next level" || name == "Resume" || name == "Try Again")
        {
            var face = button.targetGraphic as Image;
            if (face != null && kit.primary != null)
            {
                face.sprite = kit.primary;
                face.type = Image.Type.Simple;
                face.color = Color.white;
            }
        }
        Sprite sprite = name switch
        {
            "Levels" => kit.levels,
            "Endless" => kit.endless,
            "Settings" => kit.settings,
            "Home" => kit.home,
            _ => null
        };
        if (sprite == null) return;
        var label = motion.face.GetComponentInChildren<TMP_Text>(true);
        if (label == null || !label.enabled || string.IsNullOrWhiteSpace(label.text))
        {
            var originalIcon = motion.face.Find("Icon")?.GetComponent<Image>();
            if (originalIcon != null)
            {
                originalIcon.sprite = sprite;
                originalIcon.preserveAspect = true;
            }
            return;
        }
        if (motion.face.Find("Kit Icon") != null) return;
        var icon = Icon(motion.face, sprite);
        icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0,.5f);
        icon.rectTransform.anchoredPosition = new Vector2(22, 0);
        icon.rectTransform.sizeDelta = new Vector2(25, 25);
        var textRect = label.rectTransform;
        textRect.offsetMin += new Vector2(26, 0);
    }

    static Image Icon(Transform parent, Sprite sprite)
    {
        var icon = new GameObject("Kit Icon", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        icon.transform.SetParent(parent, false);
        icon.sprite = sprite;
        icon.preserveAspect = true;
        icon.raycastTarget = false;
        return icon;
    }

    static void WireEndless(UIManager view, OctoUiKit kit)
    {
        var serialized = new SerializedObject(view);
        serialized.FindProperty("kit").objectReferenceValue = kit;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        var mode = view.GetComponentInParent<GameManager>();
        if (mode != null)
        {
            var modeConfig = new SerializedObject(mode);
            modeConfig.FindProperty("persistAcrossScenes").boolValue = false;
            modeConfig.ApplyModifiedPropertiesWithoutUndo();
        }
        var audio = view.GetComponentInParent<AudioManager>();
        if (audio == null) return;
        var config = new SerializedObject(audio);
        var music = config.FindProperty("music").objectReferenceValue as AudioSource;
        if (music != null)
        {
            music.playOnAwake = false;
            config.FindProperty("menuMusic").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(
                "Assets/8Bit Music - 062022/1. Track 1.wav");
        }
        var entries = config.FindProperty("sounds");
        for (int i = 0; i < entries.arraySize; i++)
            if (entries.GetArrayElementAtIndex(i).FindPropertyRelative("Cue").intValue == (int)SoundCue.UiClick)
            {
                config.ApplyModifiedPropertiesWithoutUndo();
                return;
            }
        int index = entries.arraySize;
        entries.InsertArrayElementAtIndex(index);
        var entry = entries.GetArrayElementAtIndex(index);
        entry.FindPropertyRelative("Cue").intValue = (int)SoundCue.UiClick;
        entry.FindPropertyRelative("Clip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(
            "Assets/Casual Game Sounds U6/CasualGameSounds/DM-CGS-21.wav");
        config.ApplyModifiedPropertiesWithoutUndo();
    }

    public static OctoUiKit CreateKit()
    {
        var kit = AssetDatabase.LoadAssetAtPath<OctoUiKit>(KitAsset);
        if (kit == null)
        {
            kit = ScriptableObject.CreateInstance<OctoUiKit>();
            AssetDatabase.CreateAsset(kit, KitAsset);
        }
        kit.primary = Sheet(2, 9);
        kit.ink = Sheet(2, 10);
        kit.coin = Sheet(1, 16);
        kit.shop = Sheet(1, 0);
        kit.calendar = Sheet(1, 3);
        kit.wheel = Sheet(1, 68);
        kit.settings = Sheet(1, 4);
        kit.home = Sheet(1, 2);
        kit.hand = Sheet(2, 14);
        kit.ad = Sheet(1, 39);
        kit.levels = Sheet(1, 28);
        kit.endless = Sheet(2, 8);
        kit.panel = AssetDatabase.LoadAssetAtPath<Sprite>(Root + "Art/Interface/Rounded.png");
        kit.pause = AssetDatabase.LoadAssetAtPath<Sprite>(Root + "Art/Interface/ArcadePause.png");
        kit.hero = AssetDatabase.LoadAllAssetsAtPath(Root + "Art/Characters/Octo_Arcade_Poses.png")
            .OfType<Sprite>().Single(s => s.name == "Cheer");
        kit.display = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Root + "Art/Fonts/LilitaOne-Regular SDF.asset");
        kit.numbers = Oswald();
        EditorUtility.SetDirty(kit);
        return kit;
    }

    static Sprite Sheet(int sheet, int index)
    {
        string name = $"UI-pack_Sprite_{sheet}";
        return AssetDatabase.LoadAllAssetsAtPath(KitRoot + "Sprites/" + name + ".png").OfType<Sprite>()
            .Single(sprite => sprite.name == name + "_" + index);
    }

    static TMP_FontAsset Oswald()
    {
        const string path = Root + "Art/Fonts/Oswald-HUD SDF.asset";
        var asset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
        if (asset != null) return asset;
        var source = AssetDatabase.LoadAssetAtPath<Font>(KitRoot + "Fonts/Oswald-SemiBold.ttf");
        asset = TMP_FontAsset.CreateFontAsset(source, 48, 6, GlyphRenderMode.SDFAA, 512, 512);
        asset.name = "Oswald-HUD SDF";
        asset.TryAddCharacters("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789/×·- .");
        asset.atlasPopulationMode = AtlasPopulationMode.Static;
        AssetDatabase.CreateAsset(asset, path);
        AssetDatabase.AddObjectToAsset(asset.material, asset);
        foreach (Texture2D atlas in asset.atlasTextures)
            AssetDatabase.AddObjectToAsset(atlas, asset);
        return asset;
    }
}
