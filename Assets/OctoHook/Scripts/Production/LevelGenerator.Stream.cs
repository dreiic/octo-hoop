using System;
using System.Collections.Generic;
using OctoHook.Generation.Chunks;
using UnityEngine;

namespace OctoHook.Production
{
    public sealed partial class LevelGenerator
    {
        sealed class Section
        {
            public Transform Root;
            public float Start, End, Floor;
            public int Tier, HookCount, PathCount;
        }

        readonly List<Section> sections = new List<Section>(5);
        Transform sectionRoot;
        bool streaming;
        int nextTier;
        public int SectionsInMemory => sections.Count;
        public int ActiveTier { get; private set; }
        public float NextSectionX
        {
            get
            {
                var section = sections.Find(item => item.Tier == ActiveTier);
                return section != null ? section.End : 0f;
            }
        }

        public float SectionProgress(float x)
        {
            var section = sections.Find(item => item.Tier == ActiveTier);
            return section == null ? 0f : Mathf.InverseLerp(section.Start, section.End, x);
        }

        public bool InFever => ActiveTier > 0 && ActiveTier % 5 == 0;
        public event Action HooksChanged;

        /// <summary>Starts an endless run. Without a seed every run gets a fresh random layout.</summary>
        public void BeginStream(int? seed = null)
        {
            if (theme == null || !theme.IsComplete)
                throw new InvalidOperationException("Assign a complete LevelThemeData prefab catalog.");

            ClearLevel();
            streaming = true;
            ActiveTier = nextTier = 1;
            bumperSequence = DroppedHazards = 0;
            RunSeed = seed ?? (fixedRunSeed ? baseSeed : NewRunSeed());
            sequencer = CreateSequencer(ChunkSequencer.Mix(RunSeed, 0x51ED));
            chunkLog.Clear();
            generatedRoot = new GameObject("Endless course").transform;
            generatedRoot.SetParent(transform, false);
            Spawn(theme.StartPlatformPrefab, Vector2.zero, Vector2.one);
            cursor = new Vector2(4.5f, 3f);
            for (int i = 0; i < 3; i++) AppendSection();
            HooksChanged?.Invoke();
        }

        public int AdvanceStream(float x)
        {
            if (!streaming) return ActiveTier;
            int index = sections.FindIndex(section => section.Tier == ActiveTier);
            bool changed = false;
            while (index >= 0 && index + 1 < sections.Count && x >= sections[index].End)
            {
                ActiveTier = sections[++index].Tier;
                AppendSection();
                changed = true;
                if (index >= 2)
                {
                    RemoveFirstSection();
                    index--;
                }
            }
            if (changed) HooksChanged?.Invoke();
            return ActiveTier;
        }

        public bool IsOutsideStream(Vector2 position)
        {
            if (sections.Count == 0) return false;
            if (position.x < sections[0].Start - 12f) return true;
            float floor = float.PositiveInfinity;
            foreach (var section in sections)
                if (position.x >= section.Start - 6f && position.x <= section.End + 6f)
                    floor = Mathf.Min(floor, section.Floor);
            if (float.IsPositiveInfinity(floor)) floor = position.x < sections[0].Start ?
                sections[0].Floor : sections[sections.Count - 1].Floor;
            return position.y < floor;
        }

        public Vector2 RecoveryAnchor(Vector2 lastPoint)
        {
            Vector2 nearest = StartPoint;
            float distance = float.PositiveInfinity;
            foreach (var hook in hooks)
            {
                if (hook == null) continue;
                Vector2 point = hook.position;
                float candidate = (point - lastPoint).sqrMagnitude;
                if (candidate < distance) { distance = candidate; nearest = point; }
            }
            return nearest;
        }

        void AppendSection()
        {
            int tier = nextTier++;
            Profile = GetDifficulty(tier);
            random = new System.Random(ChunkSequencer.Mix(RunSeed, tier));
            hazards.Clear();
            int hookStart = hooks.Count, pathStart = goldenPathPoints.Count;
            float start = tier == 1 ? 0 : cursor.x;
            lowestHookY = cursor.y;
            sectionRoot = new GameObject(Profile.Fever ? "Fever " + tier : "Section " + tier).transform;
            sectionRoot.SetParent(generatedRoot, false);

            if (tier == 1)
            {
                AddHook(cursor, Vector2.zero, null, false);
                goldenPathPoints.Add(StartPoint);
            }
            int patterns = tier < 4 ? 2 : 3;
            for (int index = 0; index < patterns; index++)
            {
                BuildChunk(tier, tier == 1 && index == 0);
                if (Profile.Fever)
                    SpawnBumper(cursor + new Vector2(-2f, -4f), null, new Vector2(7.5f, 11.5f));
            }
            if (!Profile.Fever)
                foreach (var hazard in hazards)
                    if (hazard.Position.x > start + 2f && hazard.Position.x < cursor.x - 2f)
                        PlaceHazard(hazard);

            sections.Add(new Section { Root = sectionRoot, Start = start, End = cursor.x,
                Floor = lowestHookY - 12f, Tier = tier, HookCount = hooks.Count - hookStart,
                PathCount = goldenPathPoints.Count - pathStart });
            sectionRoot = null;
        }

        static int NewRunSeed()
        {
            // Independent of UnityEngine.Random so gameplay code that reseeds it cannot repeat runs.
            var bytes = Guid.NewGuid().ToByteArray();
            return BitConverter.ToInt32(bytes, 0) & 0x7fffffff;
        }

        void RemoveFirstSection()
        {
            var section = sections[0];
            sections.RemoveAt(0);
            hooks.RemoveRange(0, section.HookCount);
            goldenPathPoints.RemoveRange(0, section.PathCount);
            section.Root.gameObject.SetActive(false);
            if (Application.isPlaying) Destroy(section.Root.gameObject);
            else DestroyImmediate(section.Root.gameObject);
        }
    }
}
