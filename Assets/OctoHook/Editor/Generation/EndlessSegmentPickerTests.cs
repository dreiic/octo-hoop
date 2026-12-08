using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using OctoHook.Generation.Chunks;

namespace OctoHook.Tests
{
    public sealed class EndlessSegmentPickerTests
    {
        static SegmentInfo[] Library() => EndlessSegmentPicker.PlanLibrary()
            .Select(p => new SegmentInfo { difficulty = p.difficulty, skills = p.skills, unlockAt = p.unlockAt, motif = p.motifId }).ToArray();

        static List<int> Run(int seed, int segments)
        {
            var picker = new EndlessSegmentPicker(Library(), seed);
            var picks = new List<int>();
            for (int segment = 1; segment <= segments; segment++) picks.Add(picker.Next(segment).Index);
            return picks;
        }

        [Test]
        public void LibraryPlanCoversEveryMotifAndHasEasySegments()
        {
            var library = Library();
            Assert.GreaterOrEqual(library.Length, 50);
            foreach (var motif in CampaignPlanner.DefaultMotifs())
                Assert.IsTrue(library.Any(s => s.motif == motif.id), motif.id + " missing from the library plan");
            Assert.IsTrue(library.Any(s => EndlessSegmentPicker.CostOf(s.difficulty) <= ChunkSequencer.ReliefCost));
        }

        [Test]
        public void SameSeedSameRunDifferentSeedDifferentRun()
        {
            CollectionAssert.AreEqual(Run(5, 40), Run(5, 40));
            Assert.AreNotEqual(string.Join(",", Run(5, 40)), string.Join(",", Run(6, 40)));
        }

        [Test]
        public void RunStartsEasyWithAPlainSwing()
        {
            var library = Library();
            for (int seed = 0; seed < 30; seed++)
            {
                var first = library[Run(seed, 1)[0]];
                Assert.AreEqual("Swing", first.motif);
                Assert.AreEqual(0f, first.difficulty);
            }
        }

        [Test]
        public void SegmentsGetHarderDuringARun()
        {
            var library = Library();
            float early = 0, late = 0;
            for (int seed = 0; seed < 30; seed++)
            {
                var picks = Run(seed, 60);
                early += picks.Take(10).Average(i => library[i].difficulty);
                late += picks.Skip(40).Average(i => library[i].difficulty);
            }
            Assert.Greater(late, early + 30 * .2f);
        }

        [Test]
        public void NoSegmentTwiceInARowAndNothingBeforeItsUnlock()
        {
            var library = Library();
            for (int seed = 0; seed < 30; seed++)
            {
                var picks = Run(seed, 80);
                for (int i = 0; i < picks.Count; i++)
                {
                    Assert.LessOrEqual(library[picks[i]].unlockAt, i + 1);
                    if (i > 0) Assert.AreNotEqual(picks[i - 1], picks[i]);
                }
            }
        }

        [Test]
        public void NewMechanicsStartOnTheirEasiestSegment()
        {
            var library = Library();
            for (int seed = 0; seed < 30; seed++)
            {
                var seen = ChunkSkill.None;
                foreach (int index in Run(seed, 40))
                {
                    var segment = library[index];
                    if ((segment.skills & ~seen) != 0)
                    {
                        float easiest = library.Where(s => (s.skills & ~seen) != 0 && s.unlockAt == segment.unlockAt).Min(s => s.difficulty);
                        Assert.AreEqual(easiest, segment.difficulty, "seed " + seed + " " + segment.motif);
                    }
                    seen |= segment.skills;
                }
            }
        }
    }
}
