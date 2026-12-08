using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using OctoHook.Generation;
using OctoHook.Generation.Chunks;

namespace OctoHook.EditorGeneration
{
    [InitializeOnLoad]
    public static class ChapterGenerationAuthoring
    {
        const string State = "OctoChapter.State";
        const string PathKey = "OctoChapter.Path";
        const string FolderKey = "OctoChapter.Folder";
        const string SettingsFolder = "Assets/OctoHook/Settings/Generation/";
        public const string ChapterPath = SettingsFolder + "Chapter01.asset";
        /// <summary>Seed of the whole campaign plan; chapter one's seed, so later chapters follow on from it.</summary>
        const int CampaignSeed = 1931;
        const int CandidatesPerLevel = 8;

        public const string CampaignPath = SettingsFolder + "Resources/" + CampaignDefinition.ResourceName + ".asset";

        /// <summary>Lists Chapter01, Chapter02, ... (consecutive) in the campaign asset the menus load.</summary>
        [MenuItem("Octo Hook/Generator/Refresh chapter list")]
        public static void RefreshCampaign()
        {
            Directory.CreateDirectory(SettingsFolder + "Resources");
            AssetDatabase.Refresh();
            var campaign = AssetDatabase.LoadAssetAtPath<CampaignDefinition>(CampaignPath);
            if (campaign == null) { campaign = ScriptableObject.CreateInstance<CampaignDefinition>(); AssetDatabase.CreateAsset(campaign, CampaignPath); }
            var list = new System.Collections.Generic.List<ChapterDefinition>();
            for (int number = 1; ; number++)
            {
                var chapter = AssetDatabase.LoadAssetAtPath<ChapterDefinition>(ChapterAssetPath(number));
                if (chapter == null) break;
                list.Add(chapter);
            }
            campaign.chapters = list.ToArray();
            EditorUtility.SetDirty(campaign);
            AssetDatabase.SaveAssets();
            Debug.Log("[Campaign] " + list.Count + " chapter(s) listed in " + CampaignPath + ". Each unlocks after the previous chapter's final level.");
        }

        public static string ChapterAssetPath(int number) => number == 1 ? ChapterPath : SettingsFolder + "Chapter" + number.ToString("00") + ".asset";
        static string LevelFolder(int number) => "Assets/OctoHook/Levels/Chapter" + number.ToString("00") + "/";
        static string PatternFolder(int number) => number == 1 ? SettingsFolder + "Patterns/" : SettingsFolder + "Patterns/Chapter" + number.ToString("00") + "/";

        static ChapterGenerationAuthoring()
        {
            string state = SessionState.GetString(State, "Idle");
            if (state == "Waiting") EditorApplication.delayCall += () =>
            {
                SessionState.SetString(State, "Entering");
                EditorApplication.playModeStateChanged += Entered;
                EditorApplication.isPlaying = true;
            };
            if (state == "Entering") EditorApplication.playModeStateChanged += Entered;
            if (state == "Running" && EditorApplication.isPlaying) EditorApplication.update += Tick;
        }
        static void Entered(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredPlayMode) return;
            EditorApplication.playModeStateChanged -= Entered;
            SessionState.SetString(State, "Running");
            EditorApplication.update += Tick;
        }

        [MenuItem("Octo Hook/Generator/Bake twenty-level chapter")]
        public static void Begin() => Begin(1);

        /// <summary>Bakes chapter 1, then chapter 2, then renders previews; the report goes to Documentation/BakeReport.txt.</summary>
        [MenuItem("Octo Hook/Generator/Bake chapters 1+2 and render previews")]
        public static void BeginFirstTwo()
        {
            SessionState.SetInt("OctoChapter.Then", 2);
            SessionState.SetString("OctoChapter.Log", "");
            Begin(1);
        }

        [MenuItem("Octo Hook/Generator/Bake chapter 2")]
        public static void BeginSecond()
        {
            SessionState.SetInt("OctoChapter.Then", -1); // render previews afterwards
            Begin(2);
        }

        [MenuItem("Octo Hook/Generator/Bake next chapter")]
        public static void BeginNext()
        {
            int number = 2;
            while (AssetDatabase.LoadAssetAtPath<ChapterDefinition>(ChapterAssetPath(number)) != null) number++;
            Begin(number);
        }

        [MenuItem("Octo Hook/Generator/Log campaign plan (chapters 1-4)")]
        public static void LogPlan()
        {
            var text = new StringBuilder("[ChapterPlan] Planned content (geometry is generated and validated during bake):\n");
            for (int chapter = 1; chapter <= 4; chapter++)
            {
                text.AppendLine("Chapter " + chapter + " - " + CampaignPlanner.ChapterName(chapter));
                foreach (var plan in CampaignPlanner.PlanChapter(chapter, CampaignSeed))
                    text.AppendLine("  " + plan.stage.ToString("00") + "  d=" + plan.difficulty.ToString("0.00") + "  " + plan.role.ToString().PadRight(12)
                        + plan.motifId.PadRight(15) + " hooks=" + plan.hookCount + " window=" + plan.minimumWindow.ToString("0.00")
                        + "  \"" + CampaignPlanner.Title(plan) + "\"");
            }
            Debug.Log(text.ToString());
        }

        /// <summary>Bakes chapter <paramref name="number"/>: plans every level, generates candidates and keeps only physically validated ones.</summary>
        public static void Begin(int number)
        {
            if (number < 1) throw new ArgumentOutOfRangeException(nameof(number));
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play Mode before baking.");
            if (EditorSceneManager.GetActiveScene().isDirty) throw new InvalidOperationException("Save scene changes before baking.");
            EditorSceneManager.OpenScene("Assets/OctoHook/Scenes/OctoHook.unity", OpenSceneMode.Single);
            string chapterPath = ChapterAssetPath(number), levelFolder = LevelFolder(number), patternFolder = PatternFolder(number);
            Directory.CreateDirectory(levelFolder);
            Directory.CreateDirectory(patternFolder);
            AssetDatabase.Refresh();
            var chapter = AssetDatabase.LoadAssetAtPath<ChapterDefinition>(chapterPath);
            if (chapter == null)
            {
                chapter = ScriptableObject.CreateInstance<ChapterDefinition>();
                chapter.chapterNumber = number;
                chapter.chapterId = number == 1 ? "kitchen-v1" : "kitchen-ch" + number.ToString("00");
                chapter.title = CampaignPlanner.ChapterName(number);
                chapter.generationSeed = number == 1 ? CampaignSeed : CampaignPlanner.ChapterSeed(CampaignSeed, number) % 100000 + 1;
                AssetDatabase.CreateAsset(chapter, chapterPath);
            }
            chapter.catalog = AssetDatabase.LoadAssetAtPath<LevelObjectCatalog>(SettingsFolder + "KitchenCatalog.asset");
            chapter.physics = AssetDatabase.LoadAssetAtPath<OctoPhysicsProfile>(SettingsFolder + "Physics.asset");
            int count = CampaignPlanner.DefaultLevelsPerChapter;
            // Every chapter, the first included, is planned by sequencer + difficulty curve.
            var plans = CampaignPlanner.PlanChapter(chapter.chapterNumber, CampaignSeed, count);
            chapter.levels = new LevelDefinition[count];
            chapter.patterns = new LevelPattern[count];
            for (int i = 0; i < count; i++)
            {
                string path = patternFolder + "Stage" + (i + 1).ToString("00") + ".asset";
                var pattern = AssetDatabase.LoadAssetAtPath<LevelPattern>(path);
                var planned = LevelPattern.FromPlan(plans[i]);
                if (pattern == null) { pattern = planned; AssetDatabase.CreateAsset(pattern, path); }
                else
                {
                    // The plan is the source of truth: a changed plan replaces the stored pattern.
                    if (JsonUtility.ToJson(pattern) != JsonUtility.ToJson(planned)) { EditorUtility.CopySerialized(planned, pattern); EditorUtility.SetDirty(pattern); }
                    UnityEngine.Object.DestroyImmediate(planned);
                }
                chapter.patterns[i] = pattern;
                chapter.levels[i] = AssetDatabase.LoadAssetAtPath<LevelDefinition>(levelFolder + "Level" + (i + 1).ToString("00") + ".asset");
            }
            EditorUtility.SetDirty(chapter); AssetDatabase.SaveAssets();
            SessionState.SetString(PathKey, chapterPath);
            SessionState.SetString(FolderKey, levelFolder);
            SessionState.SetInt("OctoChapter.Stage", SessionState.GetInt("OctoChapter.StartStage", 1));
            SessionState.SetString("OctoChapter.Report", "Chapter " + number + " (" + chapter.title + ")\n");
            SessionState.SetString(State, "Waiting");
            EditorUtility.RequestScriptReload();
        }

        static void Tick()
        {
            if (!EditorApplication.isPlaying) return;
            try
            {
                var chapter = AssetDatabase.LoadAssetAtPath<ChapterDefinition>(SessionState.GetString(PathKey, ChapterPath));
                string folder = SessionState.GetString(FolderKey, LevelFolder(1));
                int stage = SessionState.GetInt("OctoChapter.Stage", 1);
                if (stage > chapter.patterns.Length) { Finish(true, chapter.patterns.Length + " physically validated levels baked for " + chapter.title + "."); return; }
                bool accepted = false;
                string reason = "No candidate";
                var pattern = chapter.patterns[stage - 1];
                var existing = chapter.levels[stage - 1];
                if (existing != null && existing.IsValidated(chapter.physics) && existing.title == pattern.title && existing.hint == pattern.instruction
                    && existing.motif == pattern.motif && existing.route.Length == pattern.hookCount && existing.validation.minimumWindow + .001f >= pattern.minimumWindow)
                {
                    SessionState.SetString("OctoChapter.Report", SessionState.GetString("OctoChapter.Report", "") + "Level " + stage + " " + existing.title + ": kept (already validated)\n");
                    SessionState.SetInt("OctoChapter.Stage", stage + 1);
                    return;
                }
                for (int attempt = 0; attempt < CandidatesPerLevel && !accepted; attempt++)
                {
                    int seed = stage * chapter.generationSeed + attempt * 367;
                    var level = LevelGenerator.Candidate(seed, stage, chapter.catalog, chapter.physics, pattern);
                    var report = LevelPhysicsValidator.Validate(level, chapter.catalog, chapter.physics, pattern);
                    reason = report.reason;
                    if (!report.accepted) { UnityEngine.Object.DestroyImmediate(level); continue; }
                    level.validation = report;
                    string path = folder + "Level" + stage.ToString("00") + ".asset";
                    var saved = AssetDatabase.LoadAssetAtPath<LevelDefinition>(path);
                    if (saved == null) { saved = level; AssetDatabase.CreateAsset(saved, path); }
                    else { EditorUtility.CopySerialized(level, saved); UnityEngine.Object.DestroyImmediate(level); EditorUtility.SetDirty(saved); }
                    chapter.levels[stage - 1] = saved;
                    EditorUtility.SetDirty(chapter); AssetDatabase.SaveAssets();
                    string line = "Level " + stage + " " + saved.title + ": seed=" + seed + " motif=" + saved.motif + " d=" + pattern.difficulty.ToString("0.00")
                        + " hooks=" + saved.route.Length + " window=" + report.minimumWindow + " routes=" + report.simulatedRoutes;
                    SessionState.SetString("OctoChapter.Report", SessionState.GetString("OctoChapter.Report", "") + line + "\n");
                    Debug.Log("[ChapterBake] " + line);
                    accepted = true;
                }
                if (!accepted && pattern.hookCount > 2)
                {
                    // Too many demanding catches in a row for a fair window: shorten the level by one hook and retry.
                    pattern.hookCount--;
                    EditorUtility.SetDirty(pattern); AssetDatabase.SaveAssets();
                    SessionState.SetString("OctoChapter.Report", SessionState.GetString("OctoChapter.Report", "") + "Level " + stage + ": no fair candidate (" + reason + "), retrying with " + pattern.hookCount + " hooks\n");
                    return;
                }
                if (!accepted)
                {
                    Finish(false, "Level " + stage + " rejected after " + CandidatesPerLevel + " candidates: " + reason
                        + ". Edit that stage's pattern asset (e.g. fewer hooks or a smaller minimum window) and bake again.");
                    return;
                }
                SessionState.SetInt("OctoChapter.Stage", stage + 1);
            }
            catch (Exception exception) { Finish(false, exception.ToString()); }
        }
        static void Finish(bool success, string message)
        {
            EditorApplication.update -= Tick;
            SessionState.SetString(State, success ? "Done" : "Failed");
            SessionState.SetString("OctoChapter.Report", SessionState.GetString("OctoChapter.Report", "") + message);
            Debug.Log("[ChapterBake] " + (success ? "DONE " : "FAILED ") + message);
            string log = SessionState.GetString("OctoChapter.Log", "") + SessionState.GetString("OctoChapter.Report", "") + "\n\n";
            SessionState.SetString("OctoChapter.Log", log);
            string reportPath = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath), "Documentation", "BakeReport.txt");
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(reportPath));
            File.WriteAllText(reportPath, log);
            int then = SessionState.GetInt("OctoChapter.Then", 0);
            SessionState.SetInt("OctoChapter.Then", 0);
            if (success) EditorApplication.delayCall += RefreshCampaign;
            if (success && then > 0)
            {
                // Continue once Play Mode has fully ended.
                void Next(PlayModeStateChange change)
                {
                    if (change != PlayModeStateChange.EnteredEditMode) return;
                    EditorApplication.playModeStateChanged -= Next;
                    EditorApplication.delayCall += () =>
                    {
                        RefreshCampaign();
                        if (then == 2) SessionState.SetInt("OctoChapter.Then", -1);
                        Begin(then);
                    };
                }
                EditorApplication.playModeStateChanged += Next;
            }
            else if (success && then == -1)
            {
                void Render(PlayModeStateChange change)
                {
                    if (change != PlayModeStateChange.EnteredEditMode) return;
                    EditorApplication.playModeStateChanged -= Render;
                    EditorApplication.delayCall += () =>
                    {
                        RefreshCampaign();
                        LevelPreviewRenderer.RenderAll();
                        File.AppendAllText(reportPath, "PREVIEWS RENDERED\n");
                    };
                }
                EditorApplication.playModeStateChanged += Render;
            }
            EditorApplication.isPlaying = false;
        }
    }
}
