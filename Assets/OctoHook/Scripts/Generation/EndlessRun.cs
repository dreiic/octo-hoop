using System;
using System.Collections;
using OctoHook.Generation.Chunks;
using UnityEngine;

namespace OctoHook.Generation
{
    /// <summary>
    /// One endless run in the campaign scene. Every splash is a checkpoint: the next segment is picked by
    /// <see cref="EndlessSegmentPicker"/> and built in place. A fall ends the run; Retry starts a new random run.
    /// Added at runtime by <see cref="GeneratedLevelLoader"/>; no scene wiring needed.
    /// </summary>
    public sealed class EndlessRun : MonoBehaviour
    {
        public const string BestKey = "OctoHook.Endless.bestSegments";
        public const string DropsKey = "OctoHook.Endless.bestDrops";
        const float CheckpointPause = .9f;

        GeneratedLevelLoader loader;
        SegmentLibrary library;
        EndlessSegmentPicker picker;
        bool advancing;

        public int RunSeed { get; private set; }
        /// <summary>1-based number of the segment being played.</summary>
        public int Segment { get; private set; }
        public int Cleared => Mathf.Max(0, Segment - (advancing ? 0 : 1));
        public int TotalDrops { get; private set; }
        public static int Best => PlayerPrefs.GetInt(BestKey, 0);
        public static event Action<EndlessRun> SegmentStarted;

        public void Begin(GeneratedLevelLoader owner, SegmentLibrary segments, int? seed = null)
        {
            loader = owner;
            library = segments;
            RunSeed = seed ?? (BitConverter.ToInt32(Guid.NewGuid().ToByteArray(), 0) & 0x7fffffff);
            picker = new EndlessSegmentPicker(library.Infos(), RunSeed);
            Segment = TotalDrops = 0;
            LoadNext();
        }

        void LoadNext()
        {
            Segment++;
            var pick = picker.Next(Segment);
            var entry = library.entries[pick.Index];
            string hint = pick.Role == ChunkRole.Introduction || Segment == 1
                ? CampaignPlanner.Hint(new StagePlan { role = ChunkRole.Introduction, skills = entry.info.skills, stage = 1 })
                : entry.level.hint;
            // The kitchen changes every ten segments, the way chapters do.
            loader.ThemeChapter = 1 + (Segment - 1) / 10;
            loader.Show(entry.level, hint, Segment.ToString("00") + "  ·  best " + Mathf.Max(Best, Segment - 1).ToString("00"));
            advancing = false;
            SegmentStarted?.Invoke(this);
        }

        /// <summary>Called on splash: bank the checkpoint and move on to the next segment.</summary>
        public void SegmentCleared(int drops)
        {
            if (advancing) return;
            advancing = true;
            TotalDrops += drops;
            Record();
            StartCoroutine(Continue());
        }

        IEnumerator Continue()
        {
            yield return new WaitForSecondsRealtime(CheckpointPause);
            loader.Game.ResumeEndless();
            LoadNext();
        }

        /// <summary>Called when Octo falls: the run is over.</summary>
        public void RunOver() => Record();

        void Record()
        {
            if (Cleared > Best) PlayerPrefs.SetInt(BestKey, Cleared);
            if (TotalDrops > PlayerPrefs.GetInt(DropsKey, 0)) PlayerPrefs.SetInt(DropsKey, TotalDrops);
            PlayerPrefs.Save();
        }
    }
}
