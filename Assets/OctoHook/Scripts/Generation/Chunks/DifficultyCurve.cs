using System;

namespace OctoHook.Generation.Chunks
{
    /// <summary>
    /// One place that decides how hard a level or endless section should be (0 = easiest, 1 = hardest).
    /// Difficulty rises like a saw: it climbs inside a chapter, drops a little on relief levels,
    /// and each new chapter starts a bit higher than the previous one did.
    /// Pure C#: no Unity state, so the same values are used at runtime, in the Editor and in tests.
    /// </summary>
    public static class DifficultyCurve
    {
        /// <summary>How much easier a relief level is than its neighbours.</summary>
        public const float ReliefDrop = .15f;
        /// <summary>Every N-th level of a chapter is a relief level (never the finale).</summary>
        public const int ReliefEvery = 4;
        /// <summary>Every N-th endless section is a fever (bonus, no hazards) section.</summary>
        public const int FeverEvery = 5;

        /// <summary>Campaign difficulty for a level. chapter and level are 1-based.</summary>
        public static float Campaign(int chapter, int level, int levelsPerChapter)
        {
            if (levelsPerChapter < 1) throw new ArgumentOutOfRangeException(nameof(levelsPerChapter));
            chapter = Math.Max(1, chapter);
            level = Clamp(level, 1, levelsPerChapter);

            // Each chapter starts higher, but the start never gets above ~0.5 so chapters always ramp.
            float chapterStart = .5f * (1f - (float)Math.Exp(-(chapter - 1) / 2.5f));
            float progress = levelsPerChapter == 1 ? 1f : (level - 1f) / (levelsPerChapter - 1f);
            float value = chapterStart + .05f + .45f * SmoothStep(progress);
            if (IsReliefLevel(level, levelsPerChapter)) value -= ReliefDrop;
            return Clamp01(value);
        }

        public static bool IsReliefLevel(int level, int levelsPerChapter) =>
            level > 1 && level < levelsPerChapter && level % ReliefEvery == 0;

        /// <summary>
        /// Endless difficulty for a section (1-based). Rises quickly at first, then flattens towards 1,
        /// with a small wave so the run alternates between tense and calmer stretches.
        /// </summary>
        public static float Endless(int section)
        {
            section = Math.Max(1, section);
            if (section == 1) return 0f;
            float trend = 1f - (float)Math.Exp(-(section - 1) / 12f);
            float wave = (float)Math.Sin(section * 2.0 * Math.PI / FeverEvery);
            float value = .92f * trend + .08f * wave * trend;
            if (IsFever(section)) value -= ReliefDrop;
            return Clamp01(value);
        }

        public static bool IsFever(int section) => section > 0 && section % FeverEvery == 0;

        /// <summary>Chunk cost the sequencer aims for at a given difficulty.</summary>
        public static float TargetCost(float difficulty) => .1f + .8f * Clamp01(difficulty);

        static float SmoothStep(float t) { t = Clamp01(t); return t * t * (3f - 2f * t); }
        static float Clamp01(float value) => value < 0 ? 0 : value > 1 ? 1 : value;
        static int Clamp(int value, int min, int max) => value < min ? min : value > max ? max : value;
    }
}
