using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using OctoHook.Generation;

namespace OctoHook.EditorGeneration
{
    [InitializeOnLoad]
    public static class LevelGenerationAuthoring
    {
        const string StateKey = "OctoGenerator.ProofState";
        static LevelGenerationAuthoring()
        {
            string state = SessionState.GetString(StateKey, "Idle");
            if (state == "Waiting") EditorApplication.delayCall += () =>
            {
                SessionState.SetString(StateKey, "Entering");
                EditorApplication.playModeStateChanged += Entered;
                EditorApplication.isPlaying = true;
            };
            if (state == "Entering")
            {
                EditorApplication.playModeStateChanged += Entered;
                if (EditorApplication.isPlaying) EditorApplication.delayCall += RunProof;
            }
        }
        static void Entered(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredPlayMode) return;
            EditorApplication.playModeStateChanged -= Entered;
            EditorApplication.delayCall += RunProof;
        }
        [MenuItem("Octo Hook/Generator/Validate static proof")]
        public static void BeginProof()
        {
            SessionState.SetBool("OctoGenerator.VerifyOnly", false);
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play Mode before starting a generation batch.");
if (EditorSettings.enterPlayModeOptionsEnabled && (EditorSettings.enterPlayModeOptions & EnterPlayModeOptions.DisableDomainReload) != 0)
                throw new InvalidOperationException("Enable Reload Domain for the validation bootstrap.");
            AssetDatabase.Refresh();
            SessionState.EraseString("OctoGenerator.ProofResult");
            SessionState.SetString(StateKey, "Waiting");
            EditorUtility.RequestScriptReload();
        }
        static void RunProof()
        {
            if (SessionState.GetString(StateKey, "") == "Running" || !EditorApplication.isPlaying) return;
            SessionState.SetString(StateKey, "Running");
            var output = new StringBuilder();
            int accepted = 0;
            try
            {
                if (SessionState.GetBool("OctoGenerator.VerifyOnly", false))
                {
                    output.AppendLine(VerifySavedPrototypes());
                    return;
                }
                var catalog = AssetDatabase.LoadAssetAtPath<LevelObjectCatalog>("Assets/OctoHook/Settings/Generation/KitchenCatalog.asset");
var profile = AssetDatabase.LoadAssetAtPath<OctoPhysicsProfile>("Assets/OctoHook/Settings/Generation/Physics.asset");
                Directory.CreateDirectory("Assets/OctoHook/Levels/Prototype");
                AssetDatabase.Refresh();
                for (int stage = 1; stage <= 4; stage++)
                {
                    bool found = false;
                    for (int attempt = 0; attempt < 8 && !found; attempt++)
                    {
                        int seed = stage * 1931 + attempt * 367;
                        var level = LevelGenerator.Candidate(seed, stage, catalog, profile);
                        var duplicate = LevelGenerator.Candidate(seed, stage, catalog, profile);
                        if (JsonUtility.ToJson(level) != JsonUtility.ToJson(duplicate)) throw new InvalidOperationException("Seeded generation is not reproducible");
                        UnityEngine.Object.DestroyImmediate(duplicate);
                        var report = LevelPhysicsValidator.Validate(level, catalog, profile);
                        output.AppendLine("stage=" + stage + " seed=" + seed + " accepted=" + report.accepted + " window=" + report.minimumWindow + " routes=" + report.simulatedRoutes + " reason=" + report.reason);
                        Debug.Log("[Test] Generator stage " + stage + " seed " + seed + ": " + report.reason);
                        if (!report.accepted) { UnityEngine.Object.DestroyImmediate(level); continue; }
                        level.validation = report;
                        string path = "Assets/OctoHook/Levels/Prototype/Preview" + stage.ToString("00") + ".asset";
                        var existing = AssetDatabase.LoadAssetAtPath<LevelDefinition>(path);
                        if (existing != null)
                        {
                            Undo.RecordObject(existing, "Regenerate prototype");
                            EditorUtility.CopySerialized(level, existing);
                            EditorUtility.SetDirty(existing);
                            UnityEngine.Object.DestroyImmediate(level);
                        }
                        else AssetDatabase.CreateAsset(level, path);
                        found = true;
                        accepted++;
                    }
                    if (!found) output.AppendLine("No accepted prototype for stage " + stage + "; nothing published for this stage.");
                }
                AssetDatabase.SaveAssets();
                output.AppendLine("Accepted " + accepted + " of 4 static prototypes. No prop patterns or chapter campaign published yet.");
            }
            catch (Exception exception) { output.AppendLine("ERROR " + exception); Debug.LogException(exception); }
            finally
            {
                SessionState.SetString("OctoGenerator.ProofResult", output.ToString());
                SessionState.SetString(StateKey, "Done");
                EditorApplication.isPlaying = false;
            }
        }
        [MenuItem("Octo Hook/Generator/Verify saved prototypes")]
        public static void BeginVerification()
        {
            BeginProof();
            SessionState.SetBool("OctoGenerator.VerifyOnly", true);
        }
        public static string VerifySavedPrototypes()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<LevelObjectCatalog>("Assets/OctoHook/Settings/Generation/KitchenCatalog.asset");
            var profile = AssetDatabase.LoadAssetAtPath<OctoPhysicsProfile>("Assets/OctoHook/Settings/Generation/Physics.asset");
            var randomState = UnityEngine.Random.state;
            int candidatePairs = 0, replays = 0;
            for (int stage = 1; stage <= 4; stage++)
            {
                for (int seed = 0; seed < 100; seed++)
                {
                    var a = LevelGenerator.Candidate(seed, stage, catalog, profile);
                    var b = LevelGenerator.Candidate(seed, stage, catalog, profile);
                    try
                    {
                        if (a.LayoutHash != b.LayoutHash) throw new InvalidOperationException("Seed determinism failed");
                        if (a.validation.accepted) throw new InvalidOperationException("Raw candidate was incorrectly published as accepted");
                        if (Vector2.Distance(a.spawn, a.placements[0].point) >= profile.HookReach) throw new InvalidOperationException("Initial hook out of reach");
                        candidatePairs++;
                    }
                    finally { UnityEngine.Object.DestroyImmediate(a); UnityEngine.Object.DestroyImmediate(b); }
                }
                var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>("Assets/OctoHook/Levels/Prototype/Preview" + stage.ToString("00") + ".asset");
                if (!level.IsValidated(profile)) throw new InvalidOperationException("Stale accepted layout/profile hash for stage " + stage);
                foreach (float aspect in new[] { 9f / 16f, 9f / 19.5f, 9f / 20f, 3f / 4f })
                {
                    var result = LevelPhysicsValidator.Replay(level, catalog, profile, level.validation.holdTicks, level.validation.catchDelayTicks, aspect);
                    if (!result.won || result.collected != 3) throw new InvalidOperationException("Aspect replay failed: stage=" + stage + " aspect=" + aspect + " reason=" + result.reason + " drops=" + result.collected);
                    replays++;
                }
                foreach (int offset in new[] { -2, 2 })
                {
                    var holds = (int[])level.validation.holdTicks.Clone();
                    for (int i = 0; i < holds.Length; i++) holds[i] += offset;
                    var result = LevelPhysicsValidator.Replay(level, catalog, profile, holds, level.validation.catchDelayTicks + offset);
                    if (!result.won) throw new InvalidOperationException("Combined timing perturbation failed: stage=" + stage + " reason=" + result.reason);
                    replays++;
                }
            }
            if (!UnityEngine.Random.state.Equals(randomState)) throw new InvalidOperationException("Generation changed Unity's global random state");
            return "PASS: " + candidatePairs + " deterministic seed pairs; " + replays + " complete real-physics replays across four aspects and combined timing perturbations. Main campaign saves were not touched.";
        }
        [MenuItem("Octo Hook/Generator/Show last validation report")]
        public static void Report() => Debug.Log(SessionState.GetString("OctoGenerator.ProofResult", "No generation proof has run this Editor session."));
}
}
