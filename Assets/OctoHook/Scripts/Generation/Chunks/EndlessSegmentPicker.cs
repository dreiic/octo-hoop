using System;
using System.Collections.Generic;

namespace OctoHook.Generation.Chunks
{
    /// <summary>What the picker needs to know about one baked endless segment.</summary>
    [Serializable]
    public struct SegmentInfo
    {
        [UnityEngine.Range(0, 1)] public float difficulty;
        public ChunkSkill skills;
        [UnityEngine.Tooltip("First segment number of a run where this segment may appear.")]
        public int unlockAt;
        public string motif;
    }

    /// <summary>
    /// Chooses the next baked segment of an endless run. It is the same <see cref="ChunkSequencer"/> the
    /// campaign uses, so a run follows the same rules: difficulty from <see cref="DifficultyCurve.Endless"/>,
    /// new mechanics introduced one at a time on their easiest segment, no immediate repeats, and a breather
    /// after a tense stretch. A new seed per run gives a new order every run.
    /// </summary>
    public sealed class EndlessSegmentPicker
    {
        readonly ChunkSequencer sequencer;
        readonly IReadOnlyList<SegmentInfo> segments;

        public EndlessSegmentPicker(IReadOnlyList<SegmentInfo> segments, int seed)
        {
            if (segments == null || segments.Count == 0) throw new ArgumentException("The segment library is empty.", nameof(segments));
            this.segments = segments;
            var chunks = new ChunkInfo[segments.Count];
            for (int i = 0; i < chunks.Length; i++)
                chunks[i] = new ChunkInfo(i.ToString(), CostOf(segments[i].difficulty), segments[i].skills, Math.Max(1, segments[i].unlockAt));
            sequencer = new ChunkSequencer(chunks, seed, allowPracticeRepeat: false, practiceRounds: 1);
        }

        /// <summary>Maps a segment's baked difficulty onto the cost scale the sequencer aims at.</summary>
        public static float CostOf(float difficulty) => DifficultyCurve.TargetCost(difficulty);

        public static float Difficulty(int segment) => DifficultyCurve.Endless(segment);

        /// <param name="segment">1-based number of the segment in the current run.</param>
        public ChunkPick Next(int segment) =>
            // Fever segments are calmer and never the place to meet something new.
            sequencer.Next(Difficulty(segment), segment, allowIntroductions: !DifficultyCurve.IsFever(segment));

        public SegmentInfo this[int index] => segments[index];

        /// <summary>Endless unlock for a campaign motif: mechanics arrive about twice as fast as in chapter one.</summary>
        public static int UnlockFromCampaign(int campaignUnlock) => 1 + Math.Max(0, campaignUnlock - 1) / 2;

        /// <summary>
        /// Plans which segments to bake: every motif at every difficulty band it suits.
        /// Combinations only appear in harder bands; the easiest band always has plain swings for relief.
        /// </summary>
        public static List<StagePlan> PlanLibrary(int variantsPerBand = 1, IReadOnlyList<ChunkInfo> motifs = null)
        {
            motifs ??= CampaignPlanner.DefaultMotifs();
            CampaignPlanner.Validate(motifs);
            float[] bands = { 0f, .15f, .3f, .45f, .6f, .75f, .9f };
            var plans = new List<StagePlan>();
            foreach (float difficulty in bands)
                foreach (var motif in motifs)
                {
                    if (motif.cost > difficulty + .35f) continue;
                    for (int variant = 0; variant < Math.Max(1, variantsPerBand); variant++)
                    {
                        var plan = CampaignPlanner.SegmentPlan(motif, difficulty);
                        plan.globalIndex = plans.Count + 1;
                        plans.Add(plan);
                    }
                }
            return plans;
        }
    }
}
