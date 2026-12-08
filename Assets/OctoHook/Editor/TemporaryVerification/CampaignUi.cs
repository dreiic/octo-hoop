using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using OctoHook;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

public static class CampaignUi
{
    static OctoGame Game => UnityEngine.Object.FindAnyObjectByType<OctoGame>();
    static Button Find(GameObject root, string name) => root.GetComponentsInChildren<Button>(true).Single(b => b.name == name);

    static void Check(bool condition, string label)
    {
        if (!condition)
            throw new Exception(label);
    }

    static async Task Until(Func<bool> condition, string label)
    {
        var end = Time.realtimeSinceStartup + 4;
        while (!condition() && Time.realtimeSinceStartup < end)
            await Awaitable.NextFrameAsync();
        Check(condition(), label);
    }

    static async Task LoadScene(int level)
    {
        await EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/OctoHook/Scenes/" + OctoGame.Scenes[level] + ".unity",
            new LoadSceneParameters(LoadSceneMode.Single));
        await Awaitable.NextFrameAsync();
        await Awaitable.NextFrameAsync();
    }

    static Vector2 At(Button button) => RectTransformUtility.WorldToScreenPoint(null,button.transform.position);

    static async Task Frames(int n = 3)
    {
        for (int i=0; i<n; i++)
            await Awaitable.NextFrameAsync();
    }

    static async Task MouseTo(Mouse mouse, Vector2 at, bool down)
    {
        InputSystem.QueueStateEvent(mouse,new MouseState { position = at }.WithButton(MouseButton.Left,down));
        await Task.Delay(55);
        await Frames();
    }

    static async Task Click(Mouse mouse, Button button)
    {
        Canvas.ForceUpdateCanvases();
        var at = At(button);
        await MouseTo(mouse,at,false);
        await MouseTo(mouse,at,true);
        await MouseTo(mouse,at,false);
    }

    static async Task Finger(Touchscreen touch, int id, Vector2 at, TouchPhase phase)
    {
        InputSystem.QueueStateEvent(touch,new TouchState {touchId=id,position=at,phase=phase,pressure=1});
        await Task.Delay(55);
        await Frames();
    }

    public static async Task<string[]> Run()
    {
        var results = new List<string>();
        string[] keys = { "OctoHook.Course.unlocked", "OctoHook.Course.best1", "OctoHook.Course.best10", "OctoHook.sound" };
        var old = Array.ConvertAll(keys,k=>PlayerPrefs.GetInt(k,-1));
        var input = InputSystem.settings;
        var oldFocus = input.editorInputBehaviorInPlayMode;
        var oldBackground = input.backgroundBehavior;
        input.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        input.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        var nativePointers = InputSystem.devices
            .Where(device => device.enabled && (device is Mouse || device is Touchscreen || device is Pen))
            .ToArray();
        foreach (var device in nativePointers)
            InputSystem.DisableDevice(device);
        var mouse = InputSystem.AddDevice<Mouse>("OctoCampaignMouse");
        var touch = InputSystem.AddDevice<Touchscreen>("OctoCampaignTouch");
        try
        {
            foreach (var key in keys)
                PlayerPrefs.DeleteKey(key);
            await LoadScene(0);
            await Frames(6);
            await Click(mouse,Find(Game.homePanel,"Levels"));
            Check(Game.levelPanel.activeSelf,"Level picker didn't open");
            Check(Game.levelButtons.Length == 10 && Game.levelButtons[0].interactable &&
                !Game.levelButtons[9].interactable,"Fresh selector not correct");
            await Click(mouse,Find(Game.levelPanel,"Back"));
            Check(Game.homePanel.activeSelf, "Back from level selection failed");
            await Frames(6);
            await Click(mouse,Find(Game.homePanel,"Settings"));
            Check(Game.settingsPanel.activeSelf,"Settings didn't open");
            await Click(mouse,Find(Game.settingsPanel,"Sound"));
            Check(Game.effects.mute,"Sound wasn't muted");
            await Click(mouse,Find(Game.settingsPanel,"Back"));
            await Click(mouse,Find(Game.homePanel,"Play"));
            await Until(()=>Game.level == 1,"Play didn't start first level");
            await Frames();
            Check(Game.effects.mute && Game.player.Attached == null,"Play leaked into gameplay or sound save missing");
            results.Add("Title, ten-slot selector, locked levels, sound setting and Play through mouse");

            var p = Game.player;
            var pause = Find(Game.hud,"Pause");
            await Finger(touch,14,At(pause),TouchPhase.Began);
            Check(p.Attached == null,"Touch on Pause attached the arm");
            await Finger(touch,14,At(pause),TouchPhase.Ended);
            Check(Game.pausePanel.activeSelf && Time.timeScale == 0,"Pause did not stop simulation");
            await Click(mouse,Find(Game.pausePanel,"Settings"));
            Check(Game.settingsPanel.activeSelf && Time.timeScale == 0, "Settings lost the paused state");
            await Click(mouse,Find(Game.settingsPanel,"Back"));
            Check(Game.pausePanel.activeSelf && Time.timeScale == 0, "Back did not return to pause");
            await Click(mouse,Find(Game.pausePanel,"Resume"));
            Check(Game.Playing && p.Attached == null,"Resume did not need a fresh touch");
            var play = new Vector2(Screen.width*.5f,Screen.height*.52f);
            await Finger(touch,15,play,TouchPhase.Began);
            Check(p.Attached != null && p.joint.enabled,"First touch didn't attach");
            var anchor = p.Attached;
            await Finger(touch,16,play+Vector2.right*30,TouchPhase.Began);
            await Finger(touch,16,play+Vector2.right*30,TouchPhase.Ended);
            Check(p.Attached == anchor,"Second finger changed the anchor");
            await Finger(touch,15,play,TouchPhase.Canceled);
            Check(p.Attached == null && !p.joint.enabled,"Cancelled touch didn't detach");
            results.Add("Pause touch excluded, resume, two-finger isolation, cancellation");

            await LoadScene(1);
            p = Game.player;
            await Finger(touch, 21, play, TouchPhase.Began);
            await Until(() => Game.tutorialText.text == "Release to splash!", "Release cue did not appear");
            await Finger(touch, 21, play, TouchPhase.Ended);
            await Until(() => Game.resultPanel.activeSelf, "Following first-level cue did not clear it");
            Check(Game.Won, "Result appeared without a win");
            await Click(mouse, Game.nextButton);
            await Until(() => Game.level == 2, "Next did not load the second lesson");
            results.Add("First splash from the in-game cue with touch, followed by Next to level 2");

            await LoadScene(5);
            p = Game.player;
            var gate = UnityEngine.Object.FindAnyObjectByType<PressureGate>();
            Check(gate != null && Game.Collected == 0,"Switch lesson doesn't have authored state");
            p.body.position = Vector2.down*8;
            float began = Time.realtimeSinceStartup;
            await Until(()=>Game.failPanel.activeSelf,"Fall did not show the retry panel");
            while (Time.realtimeSinceStartup - began < .75f)
                await Awaitable.NextFrameAsync();
            Check(Game.player == p && Time.timeScale == 0, "Fall must wait for Try Again");
            await Click(mouse,Find(Game.failPanel,"Try Again"));
            await Until(()=>Game.player != p,"Try Again did not restart the current level");
            Check(Game.Playing && Time.timeScale == 1, "Retry did not resume gameplay");
            var next = UnityEngine.Object.FindAnyObjectByType<PressureGate>();
            Check(next != gate && !next.Open && next.barrier.enabled &&
                Game.Collected == 0 && UnityEngine.Object.FindObjectsByType<WaterDrop>().Length == 3,
                "Fresh attempt kept old object state");
            results.Add("Try Again reset the current level, restored time, closed the gate, and reset drops");

            PlayerPrefs.SetInt("OctoHook.Course.unlocked",10);
            PlayerPrefs.SetInt("OctoHook.Course.best1",2);
            PlayerPrefs.Save();
            await LoadScene(0);
            await Frames(6);
            await Click(mouse,Find(Game.homePanel,"Levels"));
            Check(Game.levelButtons[9].interactable && Game.levelRecords[0].text.Contains("2"),"Stored score or unlock didn't display");
            await Click(mouse,Game.levelButtons[9]);
            await Until(()=>Game.level==10,"Tenth level card didn't open");
            results.Add("Stored best drops display and tenth level opens through selector");
            Game.Win(Game.player.body.position);
            await Until(()=>Game.resultPanel.activeSelf, "Final result panel did not open");
            Check(!Game.nextButton.gameObject.activeSelf && Game.resultTitle.text == "Kitchen complete!",
                "Finale had the wrong title or Next action");
            await Click(mouse,Find(Game.resultPanel,"Home"));
            await Until(()=>Game.level == 0, "Result Home did not load title scene");
            Check(Game.playLabel.text == "Continue", "Returning progress did not show Continue");
            await Click(mouse,Find(Game.homePanel,"Play"));
            await Until(()=>Game.level == 10, "Continue did not load the unlocked level");
            results.Add("Finale, Home, and Continue work through the new UI");
            return results.ToArray();
        }
        catch(Exception e)
        {
            results.Add("FAIL: "+e.Message);
            return results.ToArray();
        }
        finally
        {
            input.editorInputBehaviorInPlayMode = oldFocus;
            input.backgroundBehavior = oldBackground;
            InputSystem.RemoveDevice(touch);
            InputSystem.RemoveDevice(mouse);
            foreach (var device in nativePointers)
                InputSystem.EnableDevice(device);
            for(int i=0;i<keys.Length;i++)
                if(old[i]>=0) PlayerPrefs.SetInt(keys[i],old[i]); else PlayerPrefs.DeleteKey(keys[i]);
            PlayerPrefs.Save();
            Time.timeScale=1;
        }
    }

    public static async Task<string> Show(string view)
    {
        await LoadScene(view is "title" or "levels" or "settings" ? 0 : 1);
        if (view == "levels") Game.Levels();
        if (view == "settings") Game.Settings();
        if (view == "pause") Game.Pause();
        if (view == "fall") Game.Fall();
        if (view == "result")
        {
            string[] keys = {"OctoHook.Course.unlocked", "OctoHook.Course.best1"};
            var values = Array.ConvertAll(keys, key => PlayerPrefs.GetInt(key, -1));
            Game.Collect(Game.player.body.position);
            Game.Collect(Game.player.body.position);
            Game.Win(Game.player.body.position);
            await Until(()=>Game.resultPanel.activeSelf,"Result panel failed");
            for (int i = 0; i < keys.Length; i++)
                if (values[i] >= 0) PlayerPrefs.SetInt(keys[i], values[i]); else PlayerPrefs.DeleteKey(keys[i]);
            PlayerPrefs.Save();
        }
        await Frames(3);
        Canvas.ForceUpdateCanvases();
        var root = view switch
        {
            "title" => Game.homePanel, "levels" => Game.levelPanel, "settings" => Game.settingsPanel,
            "pause" => Game.pausePanel, "fall" => Game.failPanel, "result" => Game.resultPanel, _ => Game.hud
        };
        var buttons = root.GetComponentsInChildren<Button>().Where(b => b.interactable).ToArray();
        Check(buttons.All(b => ((RectTransform)b.transform).rect.width > 0 && ((RectTransform)b.transform).rect.height > 0),"Invalid button dimensions");
        Check(UnityEngine.Object.FindObjectsByType<UnityEngine.EventSystems.EventSystem>().Length == 1,"Wrong EventSystem count");
        return $"{view}, frame {Time.frameCount}, {Screen.width}x{Screen.height}, {buttons.Length} active actions";
    }

    public static async Task<string> View(int level, bool picker)
    {
        await LoadScene(level);
        if (picker)
            Game.Levels();
        return $"{SceneManager.GetActiveScene().name}; {Screen.width}x{Screen.height}";
    }

    public static async Task<string> Action(int level, string steps)
    {
        await LoadScene(level);
        var p = Game.player;
        var all = steps.Split(',').Select(int.Parse).ToArray();
        for (int i = 0; i < all.Length && p.AcceptsInput; i++)
        {
            if (i%2==0)
            {
                await Awaitable.NextFrameAsync();
                p.Attach();
            }
            for (int f=0; f<all[i] && p.AcceptsInput; f++)
                await Awaitable.FixedUpdateAsync();
            if (i%2==0 && i<all.Length-1)
                p.Release();
        }
        await Awaitable.NextFrameAsync();
        Time.timeScale=0;
        var camera=Camera.main;
        var actor = camera.WorldToViewportPoint(p.body.position);
        var visible = p.anchors.Count(a=>{
            var pt = camera.WorldToViewportPoint(a.Point);
            return pt.x>.02f&&pt.x<.98f&&pt.y>.05f&&pt.y<.92f;
        });
        return $"stage={level}, aspect={Screen.width}x{Screen.height}, cameraX={camera.transform.position.x:F2}, actor={actor}, visible hooks={visible}, held={p.Attached?.name}";
    }

    public static async Task<string> Audio()
    {
        var keys = new[] {"OctoHook.sound","OctoHook.music"};
        var old = Array.ConvertAll(keys,k=>PlayerPrefs.GetInt(k,-1));
        try
        {
            foreach(var key in keys)
                PlayerPrefs.SetInt(key,1);
            await LoadScene(0);
            await Task.Delay(250);
            var home=Game;
            Check(home.music.clip.name.Contains("Track 1") && home.music.isPlaying,"New title music didn't play");
            home.Cue(OctoGame.Sound.Bounce);
            await Task.Delay(60);
            Check(home.effects.isPlaying && home.clips.Length == 8 && home.clips.All(c=>c.name.StartsWith("DM-CGS")),
                "Dustyroom clip didn't play or an older clip was still assigned");
            home.ToggleSound();
            Check(home.effects.mute && !home.music.mute,"Sound toggle affected the music");
            home.ToggleMusic();
            Check(home.music.mute,"Music didn't mute");
            home.ToggleSound();
            home.ToggleMusic();
            await LoadScene(1);
            await Task.Delay(550);
            var stage=Game;
            Check(stage.music.clip.name.Contains("Track 9") && stage.music.isPlaying
                && stage.music.timeSamples>0,"New level music didn't start");
            var sampleBefore = stage.music.timeSamples;
            stage.Retry();
            await Until(()=>Game!=stage && Game.level==1,"Retry didn't reload");
            await Task.Delay(210);
            Check(Game.music.isPlaying && Game.music.timeSamples>=sampleBefore,"Stage music reset on Retry");
            return $"Title Track 1, level Track 9, 8 Dustyroom cues; independent toggles and music continuity passed ({sampleBefore} to {Game.music.timeSamples}).";
        }
        finally
        {
            for(int i=0;i<keys.Length;i++)
                if(old[i]>=0) PlayerPrefs.SetInt(keys[i],old[i]); else PlayerPrefs.DeleteKey(keys[i]);
            PlayerPrefs.Save();
        }
    }
}