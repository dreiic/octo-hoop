using System.Linq;
using NUnit.Framework;
using OctoHook.Generation.Chunks;

namespace OctoHook.Tests
{
    public sealed class CampaignPlannerTests
    {
        const int Seed = 1931;

        [Test]
        public void PlanIsDeterministic()
        {
            var a = CampaignPlanner.PlanChapter(3, Seed);
            var b = CampaignPlanner.PlanChapter(3, Seed);
            for (int i = 0; i < a.Length; i++)
            {
                Assert.AreEqual(a[i].motifId, b[i].motifId);
                Assert.AreEqual(a[i].hookCount, b[i].hookCount);
            }
        }

        [Test]
        public void ChapterOneIntroducesMechanicsOneAtATimeInOrder()
        {
            var plans = CampaignPlanner.PlanChapter(1, Seed);
            Assert.AreEqual("Swing", plans[0].motifId);
            Assert.AreEqual(1, plans[0].hookCount);
            var seen = ChunkSkill.None;
            foreach (var plan in plans)
            {
                var fresh = plan.skills & ~seen;
                if (fresh != 0)
                {
                    Assert.AreEqual(ChunkRole.Introduction, plan.role, "level " + plan.stage + " " + plan.motifId);
                    Assert.AreEqual(1, plan.hookCount, "introductions are a single swing");
                }
                seen |= plan.skills;
            }
            foreach (var skill in new[] { ChunkSkill.Spoon, ChunkSkill.Rebound, ChunkSkill.Ladle, ChunkSkill.Gate, ChunkSkill.Air, ChunkSkill.LowPassage })
                Assert.IsTrue((seen & skill) != 0, skill + " never introduced in chapter one");
        }

        [Test]
        public void ReliefAndFinaleNeverIntroduceMechanics()
        {
            for (int chapter = 1; chapter <= 4; chapter++)
                foreach (var plan in CampaignPlanner.PlanChapter(chapter, Seed))
                    if (plan.finale || DifficultyCurve.IsReliefLevel(plan.stage, CampaignPlanner.DefaultLevelsPerChapter))
                        Assert.AreNotEqual(ChunkRole.Introduction, plan.role, "chapter " + chapter + " level " + plan.stage);
        }

        [Test]
        public void PlansStayInsideWhatTheValidatorCanBuild()
        {
            for (int chapter = 1; chapter <= 6; chapter++)
                foreach (var plan in CampaignPlanner.PlanChapter(chapter, Seed))
                {
                    Assert.That(plan.hookCount, Is.InRange(1, 4));
                    Assert.That(plan.minimumWindow, Is.InRange(.18f, .6f));
                    Assert.That(plan.openingScale, Is.InRange(.6f, 1.2f));
                    int landing = (plan.Spoon ? 1 : 0) + (plan.Rebound ? 1 : 0) + (plan.Air ? 1 : 0);
                    Assert.LessOrEqual(landing, 1, "chapter " + chapter + " level " + plan.stage);
                }
        }

        [Test]
        public void LaterChaptersAreHarderOnAverage()
        {
            float Average(int chapter) => CampaignPlanner.PlanChapter(chapter, Seed).Average(p => p.difficulty);
            float Hooks(int chapter) => (float)CampaignPlanner.PlanChapter(chapter, Seed).Average(p => p.hookCount);
            Assert.Greater(Average(2), Average(1));
            Assert.Greater(Average(4), Average(2));
            Assert.GreaterOrEqual(Hooks(3), Hooks(1));
        }

        [Test]
        public void LaterChaptersMixMechanics()
        {
            var plans = CampaignPlanner.PlanChapter(2, Seed);
            Assert.GreaterOrEqual(plans.Select(p => p.motifId).Distinct().Count(), 6, "chapter two should use a varied set of motifs");
            Assert.IsTrue(plans.Any(p => (p.skills & (p.skills - 1)) != 0), "chapter two should contain combined motifs");
        }

        [Test]
        public void DefaultMotifTableIsBuildable() => Assert.DoesNotThrow(() => CampaignPlanner.Validate(CampaignPlanner.DefaultMotifs()));

        [Test]
        public void TwoLandingPropsAreRejected() =>
            Assert.Throws<System.ArgumentException>(() => CampaignPlanner.Validate(new[] { new ChunkInfo("Bad", .5f, ChunkSkill.Spoon | ChunkSkill.Air, 1) }));
    }
}
