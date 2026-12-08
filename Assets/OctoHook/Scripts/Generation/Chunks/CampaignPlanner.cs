using System;
using System.Collections.Generic;

namespace OctoHook.Generation.Chunks
{
    /// <summary>What one campaign level should contain, before any geometry exists.</summary>
    public struct StagePlan
    {
        public int chapter, stage, globalIndex;
        public float difficulty;
        public ChunkRole role;
        public string motifId;
        public ChunkSkill skills;
        public int hookCount;
        public float minimumWindow;
        public float openingScale;
        /// <summary>0..1, how irregular hook spacing and heights may be.</summary>
        public float spread;
        public bool finale;
        /// <summary>Endless segments only: first segment number of a run where it may appear.</summary>
        public int unlockAt;
        /// <summary>How many earlier campaign levels shared this level's title theme (picks a fresh name).</summary>
        public int variant;

        public bool Spoon => (skills & ChunkSkill.Spoon) != 0;
        public bool Rebound => (skills & ChunkSkill.Rebound) != 0;
        public bool Air => (skills & ChunkSkill.Air) != 0;
        public bool Gate => (skills & ChunkSkill.Gate) != 0;
        public bool LowPassage => (skills & ChunkSkill.LowPassage) != 0;
        public bool MovingHook => (skills & ChunkSkill.Ladle) != 0;
    }

    /// <summary>
    /// Plans any chapter of the campaign with the same sequencer and difficulty curve the endless mode uses.
    /// Planning is deterministic: chapter N is planned by replaying chapters 1..N-1 first, so skills,
    /// tension and history carry over exactly as a player would experience them.
    /// Geometry is still produced and physically validated by LevelGenerator + LevelPhysicsValidator.
    /// </summary>
    public static class CampaignPlanner
    {
        public const int DefaultLevelsPerChapter = 20;

        /// <summary>
        /// Campaign motifs. unlockAt counts levels across the whole campaign (chapter 2, level 1 = 21).
        /// A level carries at most one landing prop (spoon, mitt, air) because the validator places it
        /// on the same descending point; gate, low passage and moving hook combine freely with it.
        /// </summary>
        public static ChunkInfo[] DefaultMotifs() => new[]
        {
            new ChunkInfo("Swing", .10f, ChunkSkill.Swing, 1, 1.2f),
            new ChunkInfo("Spoon", .35f, ChunkSkill.Spoon, 5),
            new ChunkInfo("Rebound", .30f, ChunkSkill.Rebound, 7),
            new ChunkInfo("MovingHook", .45f, ChunkSkill.Ladle, 9),
            new ChunkInfo("LowPassage", .40f, ChunkSkill.LowPassage, 12),
            new ChunkInfo("Gate", .45f, ChunkSkill.Gate, 13),
            new ChunkInfo("Updraft", .45f, ChunkSkill.Air, 15),
            new ChunkInfo("SpoonGate", .70f, ChunkSkill.Spoon | ChunkSkill.Gate, 17),
            new ChunkInfo("ReboundPassage", .65f, ChunkSkill.Rebound | ChunkSkill.LowPassage, 17),
            new ChunkInfo("MovingSpoon", .75f, ChunkSkill.Ladle | ChunkSkill.Spoon, 18),
            new ChunkInfo("AirPassage", .70f, ChunkSkill.Air | ChunkSkill.LowPassage, 18),
            new ChunkInfo("AirGate", .80f, ChunkSkill.Air | ChunkSkill.Gate, 19, .8f),
            new ChunkInfo("MovingGate", .85f, ChunkSkill.Ladle | ChunkSkill.Gate, 19, .8f),
        };

        static readonly string[] ChapterNames = { "Kitchen", "Pantry", "Dish Rack", "Spice Shelf", "Stovetop", "Freezer", "Bakery", "Tea Room" };

        public static string ChapterName(int chapter) =>
            chapter >= 1 && chapter <= ChapterNames.Length ? ChapterNames[chapter - 1] : "Kitchen " + chapter;

        public static int ChapterSeed(int baseSeed, int chapter) => ChunkSequencer.Mix(baseSeed, 0xC4A9 + chapter);

        public static StagePlan[] PlanChapter(int chapter, int baseSeed, int levelsPerChapter = DefaultLevelsPerChapter,
            IReadOnlyList<ChunkInfo> motifs = null)
        {
            if (chapter < 1) throw new ArgumentOutOfRangeException(nameof(chapter));
            if (levelsPerChapter < 4) throw new ArgumentOutOfRangeException(nameof(levelsPerChapter), "A chapter needs at least four levels.");
            motifs ??= DefaultMotifs();
            Validate(motifs);
            // One practice level per mechanic: with a relief every fourth level, two would push
            // the last mechanics of chapter one into chapter two.
            var sequencer = new ChunkSequencer(motifs, ChunkSequencer.Mix(baseSeed, 0x7A11), allowPracticeRepeat: true, practiceRounds: 1);
            var plans = new StagePlan[levelsPerChapter];
            var themes = new Dictionary<string, int>();
            for (int c = 1; c <= chapter; c++)
                for (int stage = 1; stage <= levelsPerChapter; stage++)
                {
                    float difficulty = DifficultyCurve.Campaign(c, stage, levelsPerChapter);
                    bool relief = DifficultyCurve.IsReliefLevel(stage, levelsPerChapter);
                    bool finale = stage == levelsPerChapter;
                    int global = (c - 1) * levelsPerChapter + stage;
                    // Breathers come from the curve (every fourth level), not from tension.
                    // Relief levels pick an easy known motif; finales lean towards demanding combinations.
                    // Neither introduces a new mechanic: they are for using what was learned.
                    float target = relief ? 0f : finale ? Math.Min(1f, difficulty + .3f) : difficulty;
                    var pick = sequencer.Next(target, global, allowIntroductions: !relief && !finale, useTension: false);
                    // Only scheduled breathers count as relief; a cheap motif elsewhere is just an easy normal level.
                    if (relief) pick = new ChunkPick(pick.Index, ChunkRole.Relief);
                    else if (pick.Role == ChunkRole.Relief) pick = new ChunkPick(pick.Index, ChunkRole.Normal);
                    var plan = Build(c, stage, global, difficulty, pick, motifs[pick.Index], finale);
                    string theme = TitleTheme(plan);
                    themes.TryGetValue(theme, out plan.variant);
                    themes[theme] = plan.variant + 1;
                    if (c == chapter) plans[stage - 1] = plan;
                }
            return plans;
        }

        static StagePlan Build(int chapter, int stage, int global, float difficulty, ChunkPick pick, ChunkInfo motif, bool finale)
        {
            bool gentle = pick.Gentle;
            int hooks = 1 + (int)Math.Round(3.4 * difficulty + .3);
            if (stage >= 3 && !gentle) hooks = Math.Max(hooks, 2);
            if (pick.Role == ChunkRole.Relief) hooks--;
            if (pick.Role == ChunkRole.Introduction) hooks = 1;
            if (finale) hooks = Math.Max(hooks, 3);
            hooks = Math.Max(1, Math.Min(4, hooks));

            float window = Lerp(.30f, .20f, difficulty) + (gentle ? .04f : 0f);
            float opening = Lerp(.98f, .70f, difficulty) + (gentle ? .08f : 0f);
            return new StagePlan
            {
                chapter = chapter, stage = stage, globalIndex = global, difficulty = difficulty, role = pick.Role,
                motifId = motif.id, skills = motif.skills, hookCount = hooks, finale = finale,
                minimumWindow = Clamp(window, .18f, .6f),
                openingScale = Clamp(opening, .6f, 1.2f),
                spread = gentle ? difficulty * .5f : difficulty,
            };
        }

        /// <summary>
        /// Plan for one endless segment: a short level of <paramref name="motif"/> at a fixed difficulty.
        /// Built with the same hook-count, window and spread rules as a normal campaign level.
        /// </summary>
        public static StagePlan SegmentPlan(ChunkInfo motif, float difficulty)
        {
            // stage only scales the moving ladle's swing (1..20), so map difficulty onto it.
            int stage = 1 + (int)Math.Round(Clamp(difficulty, 0, 1) * 19);
            var plan = Build(0, Math.Max(3, stage), 0, difficulty, new ChunkPick(0, ChunkRole.Normal), motif, false);
            plan.stage = stage;
            plan.unlockAt = EndlessSegmentPicker.UnlockFromCampaign(motif.unlockAt);
            return plan;
        }

        /// <summary>Rejects motif tables the validator cannot build.</summary>
        public static void Validate(IReadOnlyList<ChunkInfo> motifs)
        {
            const ChunkSkill landing = ChunkSkill.Spoon | ChunkSkill.Rebound | ChunkSkill.Air;
            const ChunkSkill supported = landing | ChunkSkill.Swing | ChunkSkill.Gate | ChunkSkill.LowPassage | ChunkSkill.Ladle;
            foreach (var motif in motifs)
            {
                if ((motif.skills & ~supported) != 0)
                    throw new ArgumentException("Campaign motif '" + motif.id + "' uses a skill the campaign builder does not support: " + (motif.skills & ~supported));
                var props = motif.skills & landing;
                if (props != 0 && (props & (props - 1)) != 0)
                    throw new ArgumentException("Campaign motif '" + motif.id + "' combines two landing props (" + props + ").");
            }
        }

        /// <summary>Short player-facing hint for a planned level.</summary>
        public static string Hint(StagePlan plan)
        {
            if (plan.role == ChunkRole.Introduction || plan.stage == 1)
            {
                if (plan.Spoon) return "Land on the spoon to spring forward";
                if (plan.Rebound) return "Release onto the soft mitt";
                if (plan.MovingHook) return "Catch the moving ladle, then release";
                if (plan.Gate) return "Touch the amber switch before the water";
                if (plan.Air) return "Release into the rising air";
                if (plan.LowPassage) return "Stay low beneath the tray";
                return "Hold to grab. Release to fly";
            }
            if (plan.finale) return "Everything you learned, one last splash";
            if (plan.role == ChunkRole.Relief) return "Take a breath and enjoy the swing";
            return plan.hookCount > 1 ? "Release, then hold to catch the next ring" : "Time your release";
        }

        static readonly Dictionary<string, string[]> TitlePools = new()
        {
            ["Swing"] = new[] { "First Flight", "A Little Further", "Catch the Rhythm", "Two Good Swings", "Hang Time", "Rail Runner", "Long Reach", "Over the Sink", "Pendulum Party", "Kitchen Crossing", "Tentacle Tour", "Sky High Rail" },
            ["Spoon"] = new[] { "Spoon Spring", "Kitchen Catapult", "Flip the Spoon", "Spoon Launch", "Spoon Relay", "Seesaw Supper" },
            ["Mitt"] = new[] { "Soft Landing", "Bounce Back", "Mitt Trampoline", "Pillow Hop", "Padded Path", "Second Bounce" },
            ["Ladle"] = new[] { "Swinging Ladle", "Moving Target", "Ladle Relay", "Catch the Ladle", "Moving Marathon", "Ladle Lagoon" },
            ["Switch"] = new[] { "Open Sesame", "Switch and Swing", "Amber Light", "Press to Pass", "Door Duty", "Last Switch" },
            ["Updraft"] = new[] { "Rising Air", "Airlock", "Breeze Rider", "Fan Club", "Warm Current", "Lift Off" },
            ["Tray"] = new[] { "Under the Shelf", "Low Road", "Duck Under", "Limbo Tray", "Mind the Tray", "Crawl Space" },
            ["Relief"] = new[] { "Easy Does It", "Tea Break", "Breather", "Coast Along", "Lazy Swing", "Sunny Spot", "Quiet Corner", "Slow Sunday" },
        };

        static string TitleTheme(StagePlan plan) =>
            plan.finale ? "Finale" : plan.role == ChunkRole.Relief ? "Relief"
            : plan.Spoon ? "Spoon" : plan.Rebound ? "Mitt" : plan.Air ? "Updraft" : plan.MovingHook ? "Ladle"
            : plan.Gate ? "Switch" : plan.LowPassage ? "Tray" : "Swing";

        /// <summary>Player-facing level name: themed by the level's main object, never repeated within a pool.</summary>
        public static string Title(StagePlan plan)
        {
            string theme = TitleTheme(plan);
            if (theme == "Finale") return ChapterName(plan.chapter) + " Finale";
            var pool = TitlePools[theme];
            string name = pool[plan.variant % pool.Length];
            return plan.variant < pool.Length ? name : name + " " + (plan.variant / pool.Length + 1);
        }

        static float Lerp(float a, float b, float t) => a + (b - a) * Clamp(t, 0, 1);
        static float Clamp(float value, float min, float max) => value < min ? min : value > max ? max : value;
    }
}
