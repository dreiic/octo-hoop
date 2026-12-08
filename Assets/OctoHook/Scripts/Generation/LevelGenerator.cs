using System;
using System.Collections.Generic;
using UnityEngine;

namespace OctoHook.Generation
{
    public static class LevelGenerator
    {
        public const int Version = 3;
        static readonly string[] Titles = { "First Flight", "A Little Further", "Catch the Rhythm", "Two Good Swings", "Spoon Spring", "Kitchen Catapult", "Soft Landing", "Second Chance", "Swinging Ladle", "Moving Target", "Ladle Relay", "Under the Shelf", "Open Sesame", "Switch and Swing", "Rising Air", "Airlock", "Spoon Relay", "Moving Marathon", "High and Low", "Kitchen Finale" };
        public static LevelDefinition Candidate(int seed, int stage, LevelObjectCatalog catalog, OctoPhysicsProfile physics, LevelPattern suppliedPattern = null)
        {
            var pattern = suppliedPattern != null ? suppliedPattern : LevelPattern.ForStage(stage);
try
            {
                var random = new System.Random(seed);
                var level = ScriptableObject.CreateInstance<LevelDefinition>();
                level.seed = seed;
                level.stage = stage;
                level.generatorVersion = Version;
                level.title = !string.IsNullOrEmpty(pattern.title) ? pattern.title : Titles[(stage - 1) % Titles.Length];
                level.hint = pattern.instruction;
                level.motif = pattern.motif;
                level.spawn = new Vector2(-3.1f, -2.20f);
                var placements = new List<LevelPlacement>();
                var route = new List<RouteTransition>();
                Vector2 hook = new Vector2(-.9f + Range(random, -.18f, .18f), 1.1f + Range(random, -.2f, .2f));
                if (Vector2.Distance(level.spawn, hook) > physics.HookReach - .15f)
                    throw new InvalidOperationException("Spawn-to-hook margin violated");
                for (int i = 0; i < pattern.hookCount; i++)
                {
                    bool moving = pattern.movingHook && i == pattern.hookCount - 1;
                    placements.Add(new LevelPlacement { kind = moving ? LevelObjectKind.MovingLadle : LevelObjectKind.FixedHook, point = hook, scale = Vector2.one, id = "hook-" + i });
                    // spread 0 reproduces the original chapter-one rhythm exactly (same random calls, same ranges).
                    float spread = Mathf.Clamp01(pattern.spread);
                    Vector2 next = hook + new Vector2(Range(random, 2.75f - .15f * spread, 3.25f + .3f * spread),
                        Range(random, -.3f - .45f * spread, .22f + .35f * spread));
                    route.Add(new RouteTransition { hookIndex = i, entry = i == 0 ? level.spawn : hook + new Vector2(-2.1f, -3.2f), exitTarget = next,
                        clearanceCorridor = Rect.MinMaxRect(hook.x - 2.5f, hook.y - 5.1f, next.x + .5f, hook.y - .9f), requiredWindow = pattern.minimumWindow });
                    if (i + 1 < pattern.hookCount) hook = next;
                }
                Vector2 goal = new Vector2(hook.x + Range(random, 3.75f, 4.4f), -4.3f + Range(random, -.20f, .12f));
                var last = route[route.Count - 1]; last.exitTarget = goal; route[route.Count - 1] = last;
                placements.Add(new LevelPlacement { kind = LevelObjectKind.WaterGoal, point = goal, scale = new Vector2(pattern.openingScale, 1), id = "water-goal" });
                placements.Add(new LevelPlacement { kind = LevelObjectKind.Platform, point = goal + Vector2.down * .6f, scale = new Vector2(pattern.openingScale * 1.45f, 1), id = "goal-platform" });
                placements.Add(new LevelPlacement { kind = LevelObjectKind.Platform, point = level.spawn + new Vector2(-1.1f, -.32f), scale = Vector2.one, id = "spawn-platform" });
level.goalWidth = 2.8f * pattern.openingScale;
                level.cameraStart = 0;
                level.cameraEnd = Mathf.Max(0, goal.x - 2.8f);
                level.bounds = Rect.MinMaxRect(-5.3f, -7f, goal.x + 3, 5.5f);
                level.route = route.ToArray();
                level.placements = placements.ToArray();
                level.validation = new PhysicsValidationReport { reason = "Candidate: full physical validation required", physicsHash = physics.Fingerprint, generatorVersion = Version };
                return level;
            }
            finally
            {
                if (suppliedPattern == null)
                {
                    if (Application.isPlaying) UnityEngine.Object.Destroy(pattern);
                    else UnityEngine.Object.DestroyImmediate(pattern);
                }
            }
        }
static float Range(System.Random random, float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());
    }
}
