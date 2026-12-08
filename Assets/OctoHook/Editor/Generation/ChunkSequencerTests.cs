using System.Collections.Generic;
using NUnit.Framework;
using OctoHook.Generation.Chunks;
using OctoHook.Production;

namespace OctoHook.Tests
{
    public sealed class ChunkSequencerTests
    {
        static readonly ChunkInfo[] Table = LevelGenerator.DefaultChunkTable();
        const ChunkSkill All = (ChunkSkill)~0;

        static List<ChunkPick> Run(int seed, int count, int progress, float difficulty, bool knowAll)
        {
            var sequencer = new ChunkSequencer(Table, seed);
            if (knowAll) sequencer.AssumeKnown(All);
            var picks = new List<ChunkPick>();
            for (int i = 0; i < count; i++) picks.Add(sequencer.Next(difficulty, progress));
            return picks;
        }

        [Test]
        public void SameSeedGivesSameSequence()
        {
            var a = Run(42, 60, 20, .6f, true);
            var b = Run(42, 60, 20, .6f, true);
            for (int i = 0; i < a.Count; i++) Assert.AreEqual(a[i].Index, b[i].Index);
        }

        [Test]
        public void DifferentSeedsGiveDifferentSequences()
        {
            var a = Run(1, 30, 20, .6f, true);
            var b = Run(2, 30, 20, .6f, true);
            bool differs = false;
            for (int i = 0; i < a.Count; i++) differs |= a[i].Index != b[i].Index;
            Assert.IsTrue(differs);
        }

        [Test]
        public void NeverRepeatsAChunkTwiceInARow()
        {
            for (int seed = 0; seed < 50; seed++)
            {
                var picks = Run(seed, 100, 20, (seed % 10) / 9f, true);
                for (int i = 1; i < picks.Count; i++)
                    Assert.AreNotEqual(picks[i - 1].Index, picks[i].Index, "seed " + seed + " pick " + i);
            }
        }

        [Test]
        public void HardStreaksAreBrokenByRelief()
        {
            for (int seed = 0; seed < 50; seed++)
            {
                int streak = 0;
                foreach (var pick in Run(seed, 200, 30, 1f, true))
                {
                    streak = Table[pick.Index].cost > .5f ? streak + 1 : 0;
                    Assert.LessOrEqual(streak, 3, "seed " + seed);
                }
            }
        }

        [Test]
        public void LockedChunksNeverAppearEarly()
        {
            for (int seed = 0; seed < 50; seed++)
                foreach (var pick in Run(seed, 40, 3, .5f, false))
                    Assert.LessOrEqual(Table[pick.Index].unlockAt, 3);
        }

        [Test]
        public void NewSkillsArriveAsIntroductions()
        {
            for (int seed = 0; seed < 50; seed++)
            {
                var sequencer = new ChunkSequencer(Table, seed);
                var seen = ChunkSkill.None;
                for (int section = 1; section <= 15; section++)
                    for (int i = 0; i < 3; i++)
                    {
                        var pick = sequencer.Next(DifficultyCurve.Endless(section), section);
                        var skills = Table[pick.Index].skills;
                        if ((skills & ~seen) != 0) Assert.AreEqual(ChunkRole.Introduction, pick.Role, "seed " + seed);
                        seen |= skills;
                    }
            }
        }

        [Test]
        public void NoIntroductionsWhenDisallowed()
        {
            for (int seed = 0; seed < 20; seed++)
            {
                var sequencer = new ChunkSequencer(Table, seed);
                sequencer.Next(0, 1);
                for (int i = 0; i < 30; i++)
                    Assert.AreNotEqual(ChunkRole.Introduction, sequencer.Next(.5f, 30, allowIntroductions: false).Role);
            }
        }

        [Test]
        public void HarderDifficultyPicksCostlierChunks()
        {
            float Average(float difficulty)
            {
                float sum = 0; int count = 0;
                for (int seed = 0; seed < 20; seed++)
                    foreach (var pick in Run(seed, 50, 30, difficulty, true)) { sum += Table[pick.Index].cost; count++; }
                return sum / count;
            }
            Assert.Greater(Average(1f), Average(0f) + .15f);
        }

        [Test]
        public void CampaignCurveRisesWithReliefAndChapters()
        {
            const int levels = 20;
            Assert.Greater(DifficultyCurve.Campaign(1, 20, levels), DifficultyCurve.Campaign(1, 1, levels));
            Assert.Less(DifficultyCurve.Campaign(1, 8, levels), DifficultyCurve.Campaign(1, 7, levels), "level 8 is relief");
            Assert.Greater(DifficultyCurve.Campaign(2, 1, levels), DifficultyCurve.Campaign(1, 1, levels));
            Assert.Greater(DifficultyCurve.Campaign(2, 20, levels), DifficultyCurve.Campaign(1, 20, levels));
            for (int chapter = 1; chapter <= 10; chapter++)
                for (int level = 1; level <= levels; level++)
                {
                    float value = DifficultyCurve.Campaign(chapter, level, levels);
                    Assert.That(value, Is.InRange(0f, 1f));
                }
        }

        [Test]
        public void EndlessCurveStartsEasyAndRises()
        {
            Assert.AreEqual(0f, DifficultyCurve.Endless(1));
            Assert.Greater(DifficultyCurve.Endless(30), DifficultyCurve.Endless(6));
            Assert.Less(DifficultyCurve.Endless(10), DifficultyCurve.Endless(9), "fever sections are calmer");
            for (int section = 1; section <= 500; section++)
                Assert.That(DifficultyCurve.Endless(section), Is.InRange(0f, 1f));
        }
    }
}
