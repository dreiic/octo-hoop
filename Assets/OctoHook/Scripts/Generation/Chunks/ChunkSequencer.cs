using System;
using System.Collections.Generic;

namespace OctoHook.Generation.Chunks
{
    /// <summary>Skills a chunk asks of the player. A chunk that uses an unseen skill is an introduction.</summary>
    [Flags]
    public enum ChunkSkill
    {
        None = 0,
        Swing = 1 << 0,
        Bumper = 1 << 1,
        SplitRoute = 1 << 2,
        Hazard = 1 << 3,
        Moving = 1 << 4,
        Spoon = 1 << 5,
        Air = 1 << 6,
        Gate = 1 << 7,
        Ladle = 1 << 8,
        Rebound = 1 << 9,
        LowPassage = 1 << 10,
    }

    /// <summary>Description of one buildable piece of a level (a motif). Building it is the generator's job.</summary>
    [Serializable]
    public struct ChunkInfo
    {
        public string id;
        [UnityEngine.Range(0, 1)] public float cost;
        public ChunkSkill skills;
        [UnityEngine.Tooltip("First level/section (1-based) where this chunk may appear.")]
        public int unlockAt;
        [UnityEngine.Tooltip("Relative frequency among equally suitable chunks.")]
        public float weight;

        public ChunkInfo(string id, float cost, ChunkSkill skills, int unlockAt, float weight = 1f)
        {
            this.id = id; this.cost = cost; this.skills = skills; this.unlockAt = unlockAt; this.weight = weight;
        }

        public bool IsRelief => cost <= ChunkSequencer.ReliefCost;
    }

    public enum ChunkRole { Normal, Introduction, Practice, Relief }

    public readonly struct ChunkPick
    {
        public readonly int Index;
        public readonly ChunkRole Role;
        public ChunkPick(int index, ChunkRole role) { Index = index; Role = role; }
        /// <summary>Introductions and relief chunks should be built with gentler parameters.</summary>
        public bool Gentle => Role == ChunkRole.Introduction || Role == ChunkRole.Relief;
    }

    /// <summary>
    /// Picks the next chunk of a level/run. Weighted random, but with rules that keep it fair:
    /// <list type="bullet">
    /// <item>only unlocked chunks; cost close to what the difficulty asks for;</item>
    /// <item>never the same chunk twice in a row and few repeats in a short window;</item>
    /// <item>tension builds with every hard chunk; past a limit a relief chunk is forced;</item>
    /// <item>a new skill is introduced alone, then practised before being mixed with others.</item>
    /// </list>
    /// Deterministic for a given seed and call sequence.
    /// </summary>
    public sealed class ChunkSequencer
    {
        public const float ReliefCost = .25f;
        const int RepeatWindow = 3;

        readonly IReadOnlyList<ChunkInfo> chunks;
        readonly Random random;
        readonly List<int> history = new List<int>();
        readonly List<double> weights = new List<double>();
        ChunkSkill seen;
        ChunkSkill practising;
        int practiceLeft;
        float tension;
        readonly bool allowPracticeRepeat;
        readonly int practiceRounds;

        public float Tension => tension;
        public ChunkSkill SeenSkills => seen;
        public IReadOnlyList<int> History => history;

        /// <param name="allowPracticeRepeat">
        /// True lets the chunk that introduced a skill be repeated right away as practice
        /// (campaign: consecutive levels differ in geometry anyway). False for endless runs.
        /// </param>
        /// <param name="practiceRounds">How many picks after an introduction practise the new skill.</param>
        public ChunkSequencer(IReadOnlyList<ChunkInfo> chunks, int seed, bool allowPracticeRepeat = false, int practiceRounds = 2)
        {
            this.allowPracticeRepeat = allowPracticeRepeat;
            this.practiceRounds = Math.Max(0, practiceRounds);
            if (chunks == null || chunks.Count == 0) throw new ArgumentException("At least one chunk is required.", nameof(chunks));
            bool anyRelief = false;
            foreach (var chunk in chunks) anyRelief |= chunk.IsRelief;
            if (!anyRelief) throw new ArgumentException("At least one relief chunk (cost <= " + ReliefCost + ") is required.", nameof(chunks));
            this.chunks = chunks;
            random = new Random(seed);
        }

        /// <summary>Marks skills as already known, e.g. learned in earlier chapters.</summary>
        public void AssumeKnown(ChunkSkill skills) => seen |= skills;

        /// <param name="difficulty">0..1 from <see cref="DifficultyCurve"/>.</param>
        /// <param name="progress">1-based level or section index used for unlocks.</param>
        /// <param name="allowIntroductions">False where a new skill could not be shown properly (e.g. fever sections).</param>
        /// <param name="useTension">
        /// False when breathers are scheduled by the caller instead (campaign relief levels), so tension never forces one.
        /// </param>
        public ChunkPick Next(float difficulty, int progress, bool allowIntroductions = true, bool useTension = true)
        {
            float tensionLimit = 1f + .8f * difficulty;
            int last = history.Count > 0 ? history[history.Count - 1] : -1;
            bool lastWasIntro = practiceLeft > 0 && practiceLeft == practiceRounds;

            // 1. Too much tension: breathe.
            if (useTension && tension >= tensionLimit)
                return Commit(PickWeighted(difficulty, progress, last, reliefOnly: true), ChunkRole.Relief);

            // 2. A new skill is available and we are not still practising the previous one: introduce it.
            if (practiceLeft == 0 && allowIntroductions)
            {
                int intro = PickIntroduction(progress, last);
                if (intro >= 0) return Commit(intro, ChunkRole.Introduction);
            }

            // 3. Practise the freshly introduced skill (not straight after the intro with something harder).
            if (practiceLeft > 0)
            {
                int practice = PickPractice(difficulty, progress, last, lastWasIntro);
                if (practice >= 0) return Commit(practice, ChunkRole.Practice);
                practiceLeft = 0;
            }

            int index = PickWeighted(difficulty, progress, last, reliefOnly: false);
            return Commit(index, chunks[index].IsRelief ? ChunkRole.Relief : ChunkRole.Normal);
        }

        ChunkPick Commit(int index, ChunkRole role)
        {
            var chunk = chunks[index];
            history.Add(index);
            if (role == ChunkRole.Introduction)
            {
                practising = chunk.skills & ~seen;
                practiceLeft = practiceRounds;
            }
            else if (role == ChunkRole.Practice) practiceLeft--;
            seen |= chunk.skills;

            if (role == ChunkRole.Relief || chunk.IsRelief) tension = Math.Max(0, tension - 1f);
            else tension += role == ChunkRole.Introduction ? chunk.cost * .5f : chunk.cost;
            return new ChunkPick(index, role);
        }

        int PickIntroduction(int progress, int last)
        {
            int best = -1;
            for (int i = 0; i < chunks.Count; i++)
            {
                var chunk = chunks[i];
                if (i == last || chunk.unlockAt > progress || (chunk.skills & ~seen) == 0) continue;
                // Introduce in unlock order; among equals, the simplest first.
                if (best < 0 || chunk.unlockAt < chunks[best].unlockAt
                    || chunk.unlockAt == chunks[best].unlockAt && chunk.cost < chunks[best].cost) best = i;
            }
            return best;
        }

        int PickPractice(float difficulty, int progress, int last, bool justIntroduced)
        {
            weights.Clear();
            double total = 0;
            float target = DifficultyCurve.TargetCost(difficulty);
            for (int i = 0; i < chunks.Count; i++)
            {
                var chunk = chunks[i];
                double weight = 0;
                bool repeat = i == last;
                if (chunk.unlockAt <= progress && (chunk.skills & practising) != 0 && (chunk.skills & ~seen) == 0
                    && (repeat ? allowPracticeRepeat : !(justIntroduced && chunk.cost > target + .15f)))
                {
                    // Practice still respects the current difficulty: prefer variants close to the target cost.
                    double distance = (chunk.cost - target) / .22;
                    weight = Math.Max(.01f, chunk.weight) * (repeat ? 1 : RepeatFactor(i, last)) * Math.Exp(-.5 * distance * distance);
                }
                weights.Add(weight);
                total += weight;
            }
            return total > 0 ? Roll(total) : -1;
        }

        int PickWeighted(float difficulty, int progress, int last, bool reliefOnly)
        {
            float target = reliefOnly ? 0f : DifficultyCurve.TargetCost(difficulty);
            const double sigma = .22;
            weights.Clear();
            double total = 0;
            for (int i = 0; i < chunks.Count; i++)
            {
                var chunk = chunks[i];
                double weight = 0;
                bool allowed = chunk.unlockAt <= progress && (!reliefOnly || chunk.IsRelief)
                    // Unseen skills only arrive through an introduction.
                    && (chunk.skills & ~seen) == 0;
                if (allowed)
                {
                    double distance = (chunk.cost - target) / sigma;
                    weight = Math.Max(.01f, chunk.weight) * Math.Exp(-.5 * distance * distance) * RepeatFactor(i, last);
                }
                weights.Add(weight);
                total += weight;
            }
            if (total > 0) return Roll(total);

            // Nothing fits. A relief repeat is better than no relief at all.
            if (reliefOnly) return CheapestRelief();
            // Otherwise the cheapest usable chunk, avoiding an immediate repeat when possible.
            int fallback = -1;
            for (int i = 0; i < chunks.Count; i++)
            {
                if (chunks[i].unlockAt > progress || (chunks[i].skills & ~seen) != 0) continue;
                bool better = fallback < 0
                    || (fallback == last && i != last)
                    || ((i != last) == (fallback != last) && chunks[i].cost < chunks[fallback].cost);
                if (better) fallback = i;
            }
            return fallback >= 0 ? fallback : CheapestRelief();
        }

        double RepeatFactor(int index, int last)
        {
            if (index == last) return 0;
            int start = Math.Max(0, history.Count - RepeatWindow);
            for (int i = start; i < history.Count; i++) if (history[i] == index) return .35;
            return 1;
        }

        int Roll(double total)
        {
            double roll = random.NextDouble() * total;
            for (int i = 0; i < weights.Count; i++)
            {
                roll -= weights[i];
                if (roll < 0 && weights[i] > 0) return i;
            }
            for (int i = weights.Count - 1; i >= 0; i--) if (weights[i] > 0) return i;
            return 0;
        }

        int CheapestRelief()
        {
            int best = 0;
            for (int i = 1; i < chunks.Count; i++) if (chunks[i].cost < chunks[best].cost) best = i;
            return best;
        }

        /// <summary>Stable seed mixing (FNV-style), independent of .NET's string hash randomisation.</summary>
        public static int Mix(int seed, int salt)
        {
            unchecked
            {
                uint hash = 2166136261;
                hash = (hash ^ (uint)seed) * 16777619;
                hash = (hash ^ (uint)salt) * 16777619;
                hash ^= hash >> 15;
                hash *= 0x2c1b3c6d;
                hash ^= hash >> 12;
                return (int)(hash & 0x7fffffff);
            }
        }
    }
}
