using System;
using System.Collections.Generic;
using OctoHook.Generation.Chunks;
using UnityEngine;

namespace OctoHook.Production
{
    [Serializable] public struct DifficultyProfile
    {
        public float Difficulty, EndlessFactor, MinHookSpacing, MaxHookSpacing, SafeCorridorRadius, MovingElementChance;
        public int ChunkCount;
        public bool Fever;
    }
    public enum AlgorithmicPattern { BasicRhythm, HighLaunchAndDive, BumperBoost, GateSqueeze, CeilingTunnel, RiskRewardSplit, PendulumGauntlet }
    public sealed partial class LevelGenerator : MonoBehaviour
    {
        [SerializeField] LevelThemeData theme;
        [SerializeField] int baseSeed = 12345;
        [SerializeField, Min(6)] float maxRopeLength = 8f;
        [SerializeField] float baseMinHookSpacing = 4.5f;
        [SerializeField] float baseMaxHookSpacing = 6.4f;
        [SerializeField] float maxStepHeightUp = 2.5f;
        [SerializeField] float maxStepHeightDown = -4f;
        [SerializeField] float baseSafeCorridorRadius = 2.6f;
        [SerializeField, Range(6, 18)] int baseChunksPerLevel = 6;
        [SerializeField, Min(1)] int testLevelIndex = 1;
        [SerializeField] Transform generatedRoot;
        [SerializeField] List<Vector2> goldenPathPoints = new List<Vector2>();
        readonly List<HazardSpec> hazards = new List<HazardSpec>();
        readonly List<Transform> hooks = new List<Transform>();
        struct HazardSpec { public Vector2 Position, Size; public bool Moving, Gentle; public float PathY; }
        [Header("Chunk selection")]
        [Tooltip("Endless motifs. Ids must match AlgorithmicPattern names. Cost 0..1, unlockAt = first section.")]
        [SerializeField] ChunkInfo[] chunkTable = DefaultChunkTable();
        [Tooltip("Off: every run gets a new random layout. On: every run uses Base Seed (for testing).")]
        [SerializeField] bool fixedRunSeed;
        [Header("Fair hazards and difficulty phases (difficulty 0..1)")]
        [Tooltip("Hazard hitbox as a fraction of its sprite, so near misses feel fair.")]
        [SerializeField, Range(.5f, 1f)] float hazardHitboxScale = .8f;
        [Tooltip("Phase 2 starts here: spinning hazards and risky droplets appear.")]
        [SerializeField, Range(0, 1)] float rhythmPhaseFrom = .25f;
        [SerializeField, Range(0, 1)] float rotatingChance = .35f;
        [SerializeField] Vector2 rotatingSpeed = new Vector2(70f, 140f);
        [SerializeField, Range(0, 1)] float riskyDropletChance = .5f;
        [Tooltip("Phase 3 starts here: hooks that crumble if held too long.")]
        [SerializeField, Range(0, 1)] float intensityPhaseFrom = .6f;
        [SerializeField, Range(0, 1)] float crumbleChance = .2f;
        [Tooltip("Seconds a crumbling hook holds, from phase-3 start to deep endless.")]
        [SerializeField] Vector2 crumbleHold = new Vector2(2.1f, 1.6f);
        readonly List<string> chunkLog = new List<string>();
        ChunkSequencer sequencer;
        bool gentle;
        public int RunSeed { get; private set; }
        public int DroppedHazards { get; private set; }
        /// <summary>Recent chunk picks, e.g. "S3 GateSqueeze (Normal)", for debugging and tuning.</summary>
        public IReadOnlyList<string> ChunkLog => chunkLog;

        public static ChunkInfo[] DefaultChunkTable() => new[]
        {
            new ChunkInfo(nameof(AlgorithmicPattern.BasicRhythm), .10f, ChunkSkill.Swing, 1, 1.2f),
            new ChunkInfo(nameof(AlgorithmicPattern.RiskRewardSplit), .25f, ChunkSkill.Swing | ChunkSkill.SplitRoute, 3),
            new ChunkInfo(nameof(AlgorithmicPattern.HighLaunchAndDive), .35f, ChunkSkill.Swing | ChunkSkill.Bumper, 2),
            new ChunkInfo(nameof(AlgorithmicPattern.BumperBoost), .45f, ChunkSkill.Bumper, 3),
            new ChunkInfo(nameof(AlgorithmicPattern.GateSqueeze), .60f, ChunkSkill.Hazard, 6),
            new ChunkInfo(nameof(AlgorithmicPattern.CeilingTunnel), .70f, ChunkSkill.Hazard, 7),
            new ChunkInfo(nameof(AlgorithmicPattern.PendulumGauntlet), .90f, ChunkSkill.Hazard | ChunkSkill.Moving, 10, .8f),
        };
        System.Random random;
        Vector2 cursor;
        float lowestHookY;
        int bumperSequence;
        public float MaxRopeLength => maxRopeLength;
        public float DeathFloorY => lowestHookY - 12f;
        public DifficultyProfile Profile { get; private set; }
        public Vector2 StartPoint => new Vector2(0, .6f);
        public Vector2 FinishPoint { get; private set; }
        public int CoinCount { get; private set; }
        public IReadOnlyList<Vector2> GoldenPathPoints => goldenPathPoints;
        public IReadOnlyList<Transform> Hooks => hooks;
        public DifficultyProfile GetDifficulty(int levelIndex)
        {
            int level = Mathf.Max(1, levelIndex);
            float difficulty = DifficultyCurve.Endless(level);
            float endless = level > 30 ? 1f - Mathf.Exp(-(level - 30f) / 85f) : 0f;
            float min = Mathf.Clamp(baseMinHookSpacing, maxRopeLength * .55f, maxRopeLength * .85f);
            float max = Mathf.Clamp(baseMaxHookSpacing, min, maxRopeLength * .85f);
            return new DifficultyProfile
            {
                Difficulty = difficulty, EndlessFactor = endless,
                ChunkCount = Mathf.Clamp(baseChunksPerLevel + Mathf.FloorToInt(level * .4f), 6, 18),
                MinHookSpacing = Mathf.Min(Mathf.Lerp(min, 5.6f, difficulty), maxRopeLength * .85f),
                MaxHookSpacing = Mathf.Min(Mathf.Lerp(Mathf.Min(max, 6.2f), 6.95f, difficulty), maxRopeLength * .85f),
                SafeCorridorRadius = Mathf.Lerp(baseSafeCorridorRadius, 1.65f, difficulty) - .30f * endless,
                MovingElementChance = level <= 4 ? 0 : Mathf.Lerp(.1f, .45f, Mathf.Clamp01((level - 5) / 25f)) + .16f * endless,
                Fever = DifficultyCurve.IsFever(level)
            };
        }
        public void GenerateLevel(int levelIndex)
        {
            if (theme == null || !theme.IsComplete) throw new InvalidOperationException("Assign a complete LevelThemeData prefab catalog.");
            levelIndex = Mathf.Max(1, levelIndex);
            ClearLevel();
            Profile = GetDifficulty(levelIndex);
            RunSeed = baseSeed;
            random = new System.Random(ChunkSequencer.Mix(baseSeed, levelIndex));
            sequencer = CreateSequencer(ChunkSequencer.Mix(baseSeed, -levelIndex));
            // A single previewed level assumes the player already met everything unlocked before it.
            foreach (var chunk in chunkTable) if (chunk.unlockAt < levelIndex) sequencer.AssumeKnown(chunk.skills);
            goldenPathPoints.Clear(); hazards.Clear(); hooks.Clear(); chunkLog.Clear(); CoinCount = bumperSequence = DroppedHazards = 0;
            var root = new GameObject("Production Level " + levelIndex);
#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                UnityEditor.Undo.RegisterCreatedObjectUndo(root, "Generate production level");
                UnityEditor.Undo.RecordObject(this, "Generate production level");
            }
#endif
            generatedRoot = root.transform; generatedRoot.SetParent(transform, false);
            Spawn(theme.StartPlatformPrefab, Vector2.zero, Vector2.one);
            cursor = new Vector2(4.5f, 3f); lowestHookY = cursor.y;
            AddHook(cursor, Vector2.zero, null, false);
            goldenPathPoints.Add(StartPoint);
            for (int chunk = 0; chunk < Profile.ChunkCount; chunk++)
            {
                BuildChunk(levelIndex, chunk == 0);
                if (Profile.Fever)
                    SpawnBumper(cursor + new Vector2(-2, -4), null, new Vector2(7.5f, 11.5f));
            }
            if (!Profile.Fever)
                foreach (var hazard in hazards) PlaceHazard(hazard);
            FinishPoint = cursor + new Vector2(6.5f, -1f);
            var finish = Spawn(theme.FinishLinePrefab, FinishPoint, Vector2.one);
            var finishLine = finish.GetComponent<FinishLine2D>();
            if (finishLine == null) finishLine = finish.AddComponent<FinishLine2D>();
            float finishHeight = Mathf.Max(6f, FinishPoint.y - DeathFloorY + 1f);
            finishLine.Configure(finishHeight);
            goldenPathPoints.Add(FinishPoint);
            float width = FinishPoint.x + 40;
            var death = Spawn(theme.DeathZonePrefab, new Vector2(FinishPoint.x * .5f, DeathFloorY), Vector2.one);
            var floor = death.GetComponent<BoxCollider2D>();
            if (floor == null) floor = death.AddComponent<BoxCollider2D>();
            floor.size = new Vector2(width, 1); floor.isTrigger = true;
            if (death.GetComponent<DeathZone2D>() == null) death.AddComponent<DeathZone2D>();
            SaveEditorScene();
        }
        ChunkSequencer CreateSequencer(int seed)
        {
            if (chunkTable == null || chunkTable.Length == 0) chunkTable = DefaultChunkTable();
            foreach (var chunk in chunkTable)
                if (!Enum.TryParse(chunk.id, out AlgorithmicPattern _))
                    throw new InvalidOperationException("Chunk id '" + chunk.id + "' does not match an AlgorithmicPattern.");
            return new ChunkSequencer(chunkTable, seed);
        }

        /// <summary>Asks the sequencer for the next chunk and builds it (gently for introductions and relief).</summary>
        void BuildChunk(int progress, bool first)
        {
            var pick = sequencer.Next(Profile.Difficulty, progress, allowIntroductions: !Profile.Fever);
            var pattern = (AlgorithmicPattern)Enum.Parse(typeof(AlgorithmicPattern), chunkTable[pick.Index].id);
            if (first) pattern = AlgorithmicPattern.BasicRhythm;
            chunkLog.Add("S" + progress + " " + pattern + " (" + pick.Role + ")");
            if (chunkLog.Count > 40) chunkLog.RemoveAt(0);
            gentle = pick.Gentle || first;
            try { BuildPattern(pattern, first); }
            finally { gentle = false; }
        }
        void BuildPattern(AlgorithmicPattern pattern, bool first)
        {
            if (pattern == AlgorithmicPattern.BasicRhythm)
            {
                int count = random.Next(3, 5) - (first ? 1 : 0);
                float baseline = cursor.y;
                for (int i = 1; i <= count; i++)
                {
                    float targetHeight = baseline + Mathf.Sin(i * (2f * Mathf.PI / count)) * .65f;
                    NextHook(targetHeight - cursor.y);
                }
            }
            else if (pattern == AlgorithmicPattern.HighLaunchAndDive)
            {
                Vector2 low = NextHook(Mathf.Max(maxStepHeightDown, -3));
                Vector2 high = NextHook(maxStepHeightUp);
                Vector2 recovery = Vector2.Lerp(low, high, .92f) - Vector2.up * (maxRopeLength * .85f);
                SpawnBumper(recovery, null, new Vector2(5f, 11.5f));
                RecordLaunch(recovery, new Vector2(5f, 11.5f));
            }
            else if (pattern == AlgorithmicPattern.BumperBoost)
            {
                NextHook(-1.2f);
                string token = "boost-" + ++bumperSequence;
                Vector2 entry = cursor;
                Vector2 bumper = entry + new Vector2(2, -4);
                Vector2 velocity = new Vector2(6.5f, 12);
                SpawnBumper(bumper, token, velocity);
                RecordLaunch(bumper, velocity);
                Vector2 lower = NextHook(.45f);
                Vector2 upper = new Vector2(lower.x, entry.y + 4.5f);
                AddHook(upper, entry, token, true);
                cursor = lower;
            }
            else if (pattern == AlgorithmicPattern.GateSqueeze)
            {
                Vector2 before = cursor; NextHook(0); NextHook(0);
                Vector2 middle = (before + cursor) * .5f - Vector2.up * (maxRopeLength * .45f);
                float offset = Profile.SafeCorridorRadius * 1.05f + 1;
                QueueHazard(middle + Vector2.up * offset, new Vector2(2, 2), false, middle.y);
                QueueHazard(middle - Vector2.up * offset, new Vector2(2, 2), false, middle.y);
            }
            else if (pattern == AlgorithmicPattern.CeilingTunnel)
            {
                for (int i = 0; i < 3; i++)
                {
                    NextHook(0);
                    Vector2 path = cursor - Vector2.up * (maxRopeLength * .45f);
                    QueueHazard(path + Vector2.up * (Profile.SafeCorridorRadius + 1.2f), new Vector2(3, 1), false, path.y);
                    QueueHazard(path - Vector2.up * (Profile.SafeCorridorRadius + 1.2f), new Vector2(3, 1), false, path.y);
                }
            }
            else if (pattern == AlgorithmicPattern.RiskRewardSplit)
            {
                Vector2 entry = cursor;
                Vector2 lower = NextHook(-.5f);
                Vector2 upper = new Vector2(lower.x, entry.y + Mathf.Min(2.5f, maxStepHeightUp));
                AddHook(upper, entry, null, true);
                SpawnCoinArc(entry - Vector2.up * 2, (entry + upper) * .5f + Vector2.up * 2, upper - Vector2.up, 5);
                if (Profile.Fever) SpawnCoinArc(entry - Vector2.up * 1.3f, (entry + upper) * .5f + Vector2.up * 2.7f, upper - Vector2.up * .3f, 5);
                Vector2 rejoin = lower + Vector2.right * Profile.MinHookSpacing;
                AddHook(rejoin, lower, null, true);
                cursor = rejoin;
}
            else
            {
                for (int i = 0; i < 4; i++)
                {
                    NextHook(i % 2 == 0 ? maxStepHeightUp : maxStepHeightDown);
                    QueueHazard(cursor + Vector2.up * (Profile.SafeCorridorRadius + 3), new Vector2(1.5f, 1.5f), true, cursor.y);
                }
            }
        }
        Vector2 NextHook(float deltaY)
        {
            deltaY = Mathf.Clamp(deltaY, maxStepHeightDown, maxStepHeightUp);
            if (streaming) deltaY = Mathf.Clamp(cursor.y + deltaY, -11f, 9f) - cursor.y;
            float maxSpacing = gentle ? Mathf.Lerp(Profile.MinHookSpacing, Profile.MaxHookSpacing, .4f) : Profile.MaxHookSpacing;
            float horizontal = Range(Profile.MinHookSpacing, maxSpacing);
            float budget = maxRopeLength * .85f;
            horizontal = Mathf.Min(horizontal, Mathf.Sqrt(Mathf.Max(.1f, budget * budget - deltaY * deltaY)));
            Vector2 target = cursor + new Vector2(horizontal, deltaY);
            AddHook(target, cursor, null, true); cursor = target; return target;
        }
        void AddHook(Vector2 point, Vector2 previous, string boost, bool arc)
        {
            var go = Spawn(theme.HookPrefab, point, Vector2.one);
            var hook = go.GetComponent<SwingHook2D>(); if (hook == null) hook = go.AddComponent<SwingHook2D>();
            hook.Configure(boost); hooks.Add(go.transform); lowestHookY = Mathf.Min(lowestHookY, point.y);
            if (arc)
            {
                Vector2 p0 = previous - Vector2.up * (maxRopeLength * .45f);
                Vector2 p2 = point - Vector2.up * (maxRopeLength * .45f);
                float duration = Mathf.Max(.3f, (point.x - previous.x) / 6.4f);
                Vector2 p1 = (p0 + p2) * .5f + Vector2.up * (Mathf.Abs(Physics2D.gravity.y) * duration * duration * .25f);
                for (int i = 0; i <= 20; i++) goldenPathPoints.Add(Bezier(p0, p1, p2, i / 20f));
                SpawnCoinArc(p0, p1, p2, random.Next(3, 7));
                if (Profile.Fever) SpawnCoinArc(p0 + Vector2.up * .7f, p1 + Vector2.up * .7f, p2 + Vector2.up * .7f, random.Next(3, 7));
            }
            for (int i = 0; i <= 12; i++)
            {
                float angle = Mathf.Lerp(-1.05f, 1.05f, i / 12f);
                goldenPathPoints.Add(point + new Vector2(Mathf.Sin(angle), -Mathf.Cos(angle)) * maxRopeLength * .62f);
            }
            if (random.NextDouble() < Profile.MovingElementChance && arc && !gentle)
            {
                MakeMovingHook(go, previous);
            }
            else if (streaming && arc && !gentle && string.IsNullOrEmpty(boost) && !Profile.Fever
                && Profile.Difficulty >= intensityPhaseFrom && random.NextDouble() < crumbleChance + .15f * Profile.EndlessFactor)
            {
                var crumble = go.GetComponent<CrumblingHook2D>();
                if (crumble == null) crumble = go.AddComponent<CrumblingHook2D>();
                crumble.Configure(Mathf.Lerp(crumbleHold.x, crumbleHold.y, Profile.EndlessFactor));
            }
        }
        void MakeMovingHook(GameObject go, Vector2 previous)
        {
            var body = go.GetComponent<Rigidbody2D>();
            if (body == null) body = go.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            var oscillator = go.GetComponent<Oscillator2D>(); if (oscillator == null) oscillator = go.AddComponent<Oscillator2D>();
            oscillator.Configure(Vector2.up, .25f + .12f * Profile.EndlessFactor, .3f + .42f * Profile.EndlessFactor, Range(0, Mathf.PI * 2), previous, maxRopeLength * .85f);
        }
        public void SpawnCoinArc(Vector2 p0, Vector2 p1, Vector2 p2, int count)
        {
            count = Mathf.Clamp(count, 3, 6);
            for (int i = 1; i <= count; i++)
            {
                var coin = Spawn(theme.CoinPrefab, Bezier(p0, p1, p2, i / (float)(count + 1)), Vector2.one);
                if (coin.GetComponent<CoinPickup2D>() == null) coin.AddComponent<CoinPickup2D>(); CoinCount++;
            }
        }
        static Vector2 Bezier(Vector2 p0, Vector2 p1, Vector2 p2, float t) => (1 - t) * (1 - t) * p0 + 2 * (1 - t) * t * p1 + t * t * p2;
        void SpawnBumper(Vector2 point, string token, Vector2 velocity)
        {
            var go = Spawn(theme.BumperPrefab, point, Vector2.one);
            var bumper = go.GetComponent<Bumper2D>(); if (bumper == null) bumper = go.AddComponent<Bumper2D>();
            bumper.Configure(velocity, token); go.transform.rotation = Quaternion.Euler(0, 0, -20);
        }
        void RecordLaunch(Vector2 position, Vector2 velocity)
        {
            Vector2 gravity = Physics2D.gravity * 1.05f;
            for (int i = 0; i <= 14; i++)
            {
                float time = i * .08f;
                goldenPathPoints.Add(position + velocity * time + .5f * gravity * time * time);
            }
        }
        void QueueHazard(Vector2 point, Vector2 size, bool moving, float pathY) =>
            hazards.Add(new HazardSpec { Position = point, Size = size, Moving = moving, Gentle = gentle, PathY = pathY });
        public bool IsPositionSafe(Vector2 position, float radius)
        {
            float clearance = Profile.SafeCorridorRadius + Mathf.Max(0, radius);
            foreach (Vector2 point in goldenPathPoints) if ((point - position).sqrMagnitude < clearance * clearance) return false;
            return true;
        }
        void PlaceHazard(HazardSpec spec)
        {
            bool moving = random.NextDouble() < Profile.MovingElementChance && !spec.Gentle || spec.Moving;
            float excursion = .40f + .18f * Profile.EndlessFactor;
            float radius = spec.Size.magnitude * .5f + (moving ? excursion : 0) + (spec.Gentle ? .4f : 0);
            Vector2 point = spec.Position;
float direction = point.y >= spec.PathY ? 1 : -1;
            int attempt = 0;
            while (!IsPositionSafe(point, radius) && attempt++ < 16) point.y += direction * .8f;
            if (!IsPositionSafe(point, radius)) { DroppedHazards++; return; }
            var go = Spawn(theme.ObstaclePrefab, point, spec.Size);
            if (go.GetComponent<DeathZone2D>() == null) go.AddComponent<DeathZone2D>();
            FairHitbox(go);
            if (moving)
            {
                var oscillator = go.GetComponent<Oscillator2D>(); if (oscillator == null) oscillator = go.AddComponent<Oscillator2D>();
                oscillator.Configure(Vector2.right, excursion, .4f + .54f * Profile.EndlessFactor, Range(0, Mathf.PI * 2), point, maxRopeLength);
                return;
            }
            if (spec.Gentle || Profile.Difficulty < rhythmPhaseFrom) return;
            // Square hazards only: the safety check above already used their spinning (diagonal) radius.
            if (Mathf.Abs(spec.Size.x - spec.Size.y) < .01f && random.NextDouble() < rotatingChance)
            {
                var rotator = go.GetComponent<Rotator2D>(); if (rotator == null) rotator = go.AddComponent<Rotator2D>();
                rotator.Configure(Range(rotatingSpeed.x, rotatingSpeed.y) * (random.NextDouble() < .5 ? -1f : 1f));
            }
            if (random.NextDouble() < riskyDropletChance) SpawnRiskyDroplets(point, spec.Size.magnitude * .5f);
        }

        /// <summary>Shrinks hazard colliders to <see cref="hazardHitboxScale"/> of the art.</summary>
        void FairHitbox(GameObject hazard)
        {
            foreach (var box in hazard.GetComponentsInChildren<BoxCollider2D>()) box.size *= hazardHitboxScale;
            foreach (var circle in hazard.GetComponentsInChildren<CircleCollider2D>()) circle.radius *= hazardHitboxScale;
            foreach (var capsule in hazard.GetComponentsInChildren<CapsuleCollider2D>()) capsule.size *= hazardHitboxScale;
            foreach (var polygon in hazard.GetComponentsInChildren<PolygonCollider2D>())
                for (int path = 0; path < polygon.pathCount; path++)
                {
                    var points = polygon.GetPath(path);
                    for (int i = 0; i < points.Length; i++) points[i] *= hazardHitboxScale;
                    polygon.SetPath(path, points);
                }
        }

        /// <summary>Two droplets just outside a hazard, on the side facing the swing path: a reward for a close pass.</summary>
        void SpawnRiskyDroplets(Vector2 hazard, float hazardRadius)
        {
            if (goldenPathPoints.Count == 0) return;
            Vector2 nearest = goldenPathPoints[0];
            float best = float.PositiveInfinity;
            foreach (var point in goldenPathPoints)
            {
                float distance = (point - hazard).sqrMagnitude;
                if (distance < best) { best = distance; nearest = point; }
            }
            Vector2 direction = (nearest - hazard).normalized;
            if (direction == Vector2.zero) return;
            for (int i = 0; i < 2; i++)
            {
                var coin = Spawn(theme.CoinPrefab, hazard + direction * (hazardRadius + .55f + i * .6f), Vector2.one);
                if (coin.GetComponent<CoinPickup2D>() == null) coin.AddComponent<CoinPickup2D>();
                CoinCount++;
            }
        }
        GameObject Spawn(GameObject prefab, Vector2 position, Vector2 scale)
        {
            var go = Instantiate(prefab, position, Quaternion.identity, sectionRoot != null ? sectionRoot : generatedRoot);
            go.transform.localScale = Vector3.Scale(go.transform.localScale, new Vector3(scale.x, scale.y, 1));
#if UNITY_EDITOR
            if (!Application.isPlaying) UnityEditor.Undo.RegisterCreatedObjectUndo(go, "Generate production level");
#endif
            return go;
        }
        float Range(float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());
        [ContextMenu("Generate Test Level")] public void GenerateTestLevel() => GenerateLevel(testLevelIndex);
        [ContextMenu("Clear Level")]
        public void ClearLevel()
        {
            streaming = false;
            sections.Clear();
            sectionRoot = null;
            goldenPathPoints.Clear(); hooks.Clear(); CoinCount = 0; FinishPoint = Vector2.zero;
            if (generatedRoot == null) return;
            if (Application.isPlaying) { generatedRoot.gameObject.SetActive(false); Destroy(generatedRoot.gameObject); }
            else
            {
#if UNITY_EDITOR
                UnityEditor.Undo.DestroyObjectImmediate(generatedRoot.gameObject);
#else
                Destroy(generatedRoot.gameObject);
#endif
            }
            generatedRoot = null;
            SaveEditorScene();
        }
        void SaveEditorScene()
        {
#if UNITY_EDITOR
            if (!Application.isPlaying && gameObject.scene.IsValid())
            {
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);

            }
#endif
        }
        void OnDrawGizmos()
        {
            Gizmos.color = Color.green;
            for (int i = 1; i < goldenPathPoints.Count; i++) Gizmos.DrawLine(goldenPathPoints[i - 1], goldenPathPoints[i]);
            float radius = Profile.SafeCorridorRadius > 0 ? Profile.SafeCorridorRadius : baseSafeCorridorRadius;
            for (int i = 0; i < goldenPathPoints.Count; i += 12)
            { Gizmos.color = i % 24 == 0 ? Color.yellow : Color.red; Gizmos.DrawWireSphere(goldenPathPoints[i], radius); }
        }
    }
}
