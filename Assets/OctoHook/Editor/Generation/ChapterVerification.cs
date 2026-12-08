using System;
using System.Linq;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using OctoHook.Generation;

namespace OctoHook.EditorGeneration
{
    [InitializeOnLoad]
    public static class ChapterVerification
    {
        const string StateKey = "OctoChapter.VerifyState";
        static ChapterDefinition chapter;
        static OctoGame game;
        static ChapterIntentDriver driver;
        static int expected = 1, phase, frames;
        static bool retried;
        static double deadline, wonAt;
        static int originalUnlocked;
        static string originalId, testPrefix;
        static string report = "";
        static ChapterVerification()
        {
            string state = SessionState.GetString(StateKey, "Idle");
            if (state == "Waiting") EditorApplication.delayCall += () =>
            {
                SessionState.SetString(StateKey, "Entering");
                EditorApplication.playModeStateChanged += Entered;
                EditorApplication.isPlaying = true;
            };
            if (state == "Entering") EditorApplication.playModeStateChanged += Entered;
        }
        static void Entered(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredPlayMode) return;
            EditorApplication.playModeStateChanged -= Entered;
            SessionState.SetString(StateKey, "Running");
            deadline = EditorApplication.timeSinceStartup + 900;
            EditorApplication.update += Tick;
        }
        [MenuItem("Octo Hook/Generator/Verify full chapter")]
        public static void Begin()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play Mode first.");
            AssetDatabase.Refresh();
            SessionState.SetBool("OctoChapter.VerifyUIOnly", false);
            SessionState.SetString(StateKey, "Waiting");
SessionState.SetString("OctoChapter.VerifyReport", "");
            EditorUtility.RequestScriptReload();
        }
        public static void BeginUIOnly()
        {
            Begin();
            SessionState.SetBool("OctoChapter.VerifyUIOnly", true);
        }
        static void Tick()
        {
            if (!EditorApplication.isPlaying) return;
try
            {
                if (EditorApplication.timeSinceStartup > deadline) throw new Exception("Full chapter test timed out at stage " + expected + " phase " + phase);
                if (phase == 0)
                {
                    chapter = AssetDatabase.LoadAssetAtPath<ChapterDefinition>(ChapterGenerationAuthoring.ChapterPath);
                    if (chapter.Count != 20) throw new Exception("Chapter does not contain twenty levels");
                    int pairs = 0, replays = 0;
                    var random = UnityEngine.Random.state;
                    foreach (var level in chapter.levels)
                    {
                        if (!level.IsValidated(chapter.physics)) throw new Exception("Stale layout or profile at level " + level.stage);
                        if (level.placements.Count(p => p.kind == LevelObjectKind.Drop) != 3) throw new Exception("Wrong pickup count");
                        for (int seed = 0; seed < 100; seed++)
                        {
                            var a = LevelGenerator.Candidate(seed, level.stage, chapter.catalog, chapter.physics, chapter.patterns[level.stage - 1]);
                            var b = LevelGenerator.Candidate(seed, level.stage, chapter.catalog, chapter.physics, chapter.patterns[level.stage - 1]);
                            if (a.LayoutHash != b.LayoutHash || a.validation.accepted) throw new Exception("Seed generation is not deterministic or published an unvalidated candidate");
                            UnityEngine.Object.DestroyImmediate(a); UnityEngine.Object.DestroyImmediate(b); pairs++;
                        }
                        foreach (float aspect in new[] { 9f / 16f, 9f / 19.5f, 9f / 20f, 3f / 4f })
                        {
                            var replay = LevelPhysicsValidator.Replay(level, chapter.catalog, chapter.physics, level.validation.holdTicks, level.validation.catchDelayTicks, aspect);
                            if (!replay.won || replay.collected != 3) throw new Exception("Aspect replay failed at " + level.stage + ": " + replay.reason + " drops=" + replay.collected);
                            replays++;
                        }
                    }
                    if (!UnityEngine.Random.state.Equals(random)) throw new Exception("Generator modified Unity's global random state");
                    report += "PASS " + pairs + " deterministic seed pairs and " + replays + " all-drop aspect replays.\n";
                    Debug.Log("[ChapterVerify] " + report);
                    originalId = chapter.chapterId;
                    originalUnlocked = chapter.Unlocked;
                    SessionState.SetString("OctoChapter.OriginalId", originalId);
                    chapter.chapterId = "verification-" + Guid.NewGuid().ToString("N");
                    testPrefix = chapter.SaveKey;
                    SceneManager.LoadScene("OctoHook");
                    phase = 1; frames = 0; return;
                }
                if (++frames < 6) return;
                game = SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<OctoGame>(true)).FirstOrDefault();
                if (game == null) return;
                if (phase == 1)
                {
                    if (game.level != 0) return;
                    game.Levels();
                    Canvas.ForceUpdateCanvases();
                    if (game.levelButtons.Length != 20 || game.levelButtons.Count(b => b.interactable) != 1) throw new Exception("Fresh chapter selector locks are incorrect");
                    var scroll = game.levelPanel.GetComponentInChildren<UnityEngine.UI.ScrollRect>(true);
                    if (scroll == null || scroll.content.rect.height <= scroll.viewport.rect.height) throw new Exception("Twenty-level selector cannot scroll");
                    Directory.CreateDirectory("Assets/OctoHook/Documentation/Verification");
                    var canvas = game.levelPanel.GetComponentInParent<Canvas>();
                    PrefabUtility.SaveAsPrefabAsset(canvas.gameObject, "Assets/OctoHook/Documentation/Verification/SelectorSnapshot.prefab");
                    ScreenCapture.CaptureScreenshot("Assets/OctoHook/Documentation/Verification/Selector.png");
                    if (SessionState.GetBool("OctoChapter.VerifyUIOnly", false))
                    {
                        if (scroll.viewport.GetComponent<UnityEngine.UI.Image>().color.a < .5f) throw new Exception("Stencil mask alpha hides its children");
                        scroll.verticalNormalizedPosition = 0;
                        Canvas.ForceUpdateCanvases();
                        var last = (RectTransform)game.levelButtons[19].transform;
                        Vector2 point = RectTransformUtility.WorldToScreenPoint(null, last.TransformPoint(last.rect.center));
                        if (!RectTransformUtility.RectangleContainsScreenPoint(scroll.viewport, point, null)) throw new Exception("Stage twenty is not visible after scrolling to the bottom");
                        PrefabUtility.SaveAsPrefabAsset(canvas.gameObject, "Assets/OctoHook/Documentation/Verification/SelectorBottomSnapshot.prefab");
                        phase = 6;
                    }
                    else phase = 2;
                    frames = 0; return;
                }
                if (phase == 6)
                {
                    Finish(true, report + "PASS fresh locks, opaque hidden stencil mask, scroll range and visible stage-twenty card. Runtime UI snapshots saved.");
                    return;
                }
                if (phase == 2)
{
                    game.levelButtons[0].onClick.Invoke();
                    phase = 3; frames = 0; return;
                }
                if (phase == 3)
                {
                    if (!game.Playing || game.level != expected) return;
                    var loader = game.GetComponent<GeneratedLevelLoader>();
                    if (loader == null || loader.Definition != chapter.levels[expected - 1]) throw new Exception("Wrong definition loaded for " + expected);
                    if (expected == 9 && !retried)
                    {
                        retried = true; game.Retry(); frames = 0; return;
                    }
                    if (game.Collected != 0 || game.requiredGates.Any(g => g.Open) || game.requiredSpoons.Any(s => s.LaunchCount != 0)) throw new Exception("Retry or level load kept stale state");
                    if (expected == 1)
                    {
                        game.Pause();
                        if (game.player.Attached != null || Time.timeScale != 0) throw new Exception("Pause did not cancel cleanly");
                        game.Resume();
                    }
                    driver = game.gameObject.AddComponent<ChapterIntentDriver>();
                    driver.Initialize(game, loader.Definition);
                    phase = 4; wonAt = 0; return;
                }
                if (phase == 4)
                {
                    if (driver != null && driver.Error != null) throw new Exception("Stage " + expected + ": " + driver.Error);
                    if (game.Lost) throw new Exception("Runtime scene replay lost at " + expected + "; position=" + game.player.body.position + " velocity=" + game.player.body.linearVelocity);
                    if (!game.Won) return;
                    if (wonAt == 0) wonAt = EditorApplication.timeSinceStartup;
                    if (EditorApplication.timeSinceStartup - wonAt < .5) return;
                    if (chapter.Best(expected) != game.Collected || chapter.Unlocked != Mathf.Min(20, expected + 1)) throw new Exception("Score or unlock save failed");
                    report += "Runtime level " + expected + " completed, drops=" + game.Collected + ", next=" + game.nextButton.gameObject.activeSelf + "\n";
                    Debug.Log("[ChapterVerify] Runtime level " + expected + " complete");
                    if (expected == 20)
                    {
                        // With a later chapter baked, the finale offers Next into it; otherwise Next is hidden.
                        bool expectNext = game.Campaign != null && game.Campaign.NextAfter(chapter) != null;
                        if (game.nextButton.gameObject.activeSelf != expectNext || game.resultTitle.text != chapter.title + " complete!") throw new Exception("Chapter finale flow is wrong");
                        game.Home(); phase = 5; frames = 0; return;
                    }
                    expected++;
                    game.Next(); phase = 3; frames = 0; driver = null; return;
                }
                if (phase == 5)
                {
                    if (game.level != 0) return;
                    game.Levels(); Canvas.ForceUpdateCanvases();
                    // With a later chapter baked, the selector moves on to it; chapter one must still be fully unlocked.
                    bool movedOn = game.Campaign != null && game.Campaign.NextAfter(chapter) != null;
                    if (movedOn ? chapter.Unlocked != 20 : game.levelButtons.Count(b => b.interactable) != 20)
                        throw new Exception("Completed chapter did not unlock all selector cards");
                    report += "PASS actual Play/Next across all twenty scenes, stage-9 Retry, pause/resume, score persistence, selector locks, Home and finale.\n";
                    Finish(true, report);
                }
            }
            catch (Exception exception) { Finish(false, report + "FAIL " + exception); }
        }
        static void Finish(bool success, string value)
        {
            EditorApplication.update -= Tick;
            if (chapter != null && originalId != null)
            {
                for (int i = 1; i <= 20; i++) PlayerPrefs.DeleteKey(testPrefix + "best" + i);
                PlayerPrefs.DeleteKey(testPrefix + "unlocked");
                chapter.chapterId = originalId;
                if (chapter.Unlocked != originalUnlocked) { success = false; value += "\nOriginal progress was not preserved"; }
                PlayerPrefs.Save();
            }
            SessionState.SetString("OctoChapter.VerifyReport", value);
            SessionState.SetString(StateKey, success ? "Done" : "Failed");
            Debug.Log("[ChapterVerify] " + (success ? "DONE " : "FAILED ") + value);
            System.IO.File.WriteAllText(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath), "Documentation", "VerifyReport.txt"),
                (success ? "DONE " : "FAILED ") + value);
            EditorApplication.isPlaying = false;
        }
    }
}
