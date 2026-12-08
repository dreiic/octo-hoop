using OctoHook.Generation.Chunks;
using UnityEngine;

namespace OctoHook.Generation
{
    public enum ChallengeMotif { Swing, Transfer, Spoon, Rebound, MovingHook, Gate, Updraft, LowPassage, Finale }
    [CreateAssetMenu(menuName = "Octo Hook/Generation/Pattern")]
    public sealed class LevelPattern : ScriptableObject
    {
        public ChallengeMotif motif;
        [Range(1, 4)] public int hookCount = 1;
        [Range(.18f, .6f)] public float minimumWindow = .26f;
        [Range(.6f, 1.2f)] public float openingScale = .85f;
        public bool movingHook;
        public bool spoon;
        public bool rebound;
        public bool air;
        public bool gate;
        public bool lowTray;
        public string instruction;
        [Tooltip("Empty = use the built-in chapter-one title for this stage.")]
        public string title;
        [Tooltip("0 = regular hook rhythm (chapter one), 1 = most irregular spacing and heights.")]
        [Range(0, 1)] public float spread;
        [Tooltip("Planned difficulty 0..1, for reference and tuning.")]
        [Range(0, 1)] public float difficulty;

        /// <summary>Pattern for any chapter, planned by <see cref="CampaignPlanner"/>.</summary>
        public static LevelPattern FromPlan(StagePlan plan)
        {
            var pattern = CreateInstance<LevelPattern>();
            pattern.hookCount = Mathf.Clamp(plan.hookCount, 1, 4);
            pattern.minimumWindow = Mathf.Clamp(plan.minimumWindow, .18f, .6f);
            pattern.openingScale = Mathf.Clamp(plan.openingScale, .6f, 1.2f);
            pattern.movingHook = plan.MovingHook;
            pattern.spoon = plan.Spoon;
            pattern.rebound = plan.Rebound;
            pattern.air = plan.Air;
            pattern.gate = plan.Gate;
            pattern.lowTray = plan.LowPassage;
            pattern.spread = plan.spread;
            pattern.difficulty = plan.difficulty;
            pattern.motif = plan.finale ? ChallengeMotif.Finale : pattern.spoon ? ChallengeMotif.Spoon : pattern.rebound ? ChallengeMotif.Rebound
                : pattern.movingHook ? ChallengeMotif.MovingHook : pattern.gate ? ChallengeMotif.Gate : pattern.air ? ChallengeMotif.Updraft
                : pattern.lowTray ? ChallengeMotif.LowPassage : pattern.hookCount > 1 ? ChallengeMotif.Transfer : ChallengeMotif.Swing;
            pattern.instruction = CampaignPlanner.Hint(plan);
            pattern.title = CampaignPlanner.Title(plan);
            return pattern;
        }

        public static LevelPattern ForStage(int stage)
        {
            if (stage < 1 || stage > 20) throw new System.ArgumentOutOfRangeException(nameof(stage));
            var pattern = CreateInstance<LevelPattern>();
            pattern.hookCount = stage <= 2 || stage == 5 || stage == 6 || stage == 7 || stage == 9 || stage == 13 || stage == 15 ? 1 : stage <= 16 ? 2 : stage == 20 ? 4 : 3;
            pattern.minimumWindow = stage < 5 ? .3f : stage < 13 ? .26f : .22f;
            if (stage == 8 || stage == 12) pattern.minimumWindow = .3f;
            pattern.openingScale = Mathf.Lerp(.98f, .73f, (stage - 1) / 19f);
            pattern.spoon = stage == 5 || stage == 6 || stage == 17 || stage == 20;
            pattern.rebound = stage == 7 || stage == 8;
            pattern.movingHook = stage >= 9 && stage <= 11 || stage == 18;
            pattern.gate = stage == 13 || stage == 14 || stage == 16 || stage == 20;
            pattern.air = stage == 15 || stage == 16 || stage == 19;
            pattern.lowTray = stage == 12 || stage == 19;
            pattern.motif = stage == 20 ? ChallengeMotif.Finale : pattern.spoon ? ChallengeMotif.Spoon : pattern.rebound ? ChallengeMotif.Rebound : pattern.movingHook ? ChallengeMotif.MovingHook : pattern.gate ? ChallengeMotif.Gate : pattern.air ? ChallengeMotif.Updraft : pattern.lowTray ? ChallengeMotif.LowPassage : pattern.hookCount > 1 ? ChallengeMotif.Transfer : ChallengeMotif.Swing;
            pattern.instruction = pattern.spoon ? "Land on the spoon to spring forward" : pattern.rebound ? "Release onto the soft mitt" : pattern.movingHook ? "Catch the moving ladle, then release" : pattern.gate ? "Touch the amber switch before the water" : pattern.air ? "Release into the rising air" : pattern.lowTray ? "Stay low beneath the tray" : pattern.hookCount > 1 ? "Release, then hold to catch the next ring" : "Hold to grab. Release to fly";
            return pattern;
        }
    }
}
