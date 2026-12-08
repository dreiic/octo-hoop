using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using OctoHook.Generation;

namespace OctoHook.EditorGeneration
{
    public static class LevelPhysicsValidator
    {
        const float Dt = .02f;
        const int MaxTicks = 500;
        const int MaxRoutes = 160;
        public sealed class ReplayResult
        {
            public bool won;
            public int collected;
            public int usedHooks;
            public float ropeError;
            public string reason;
            public Vector2[] trace;
            public int finalFlightIndex;
            public int spoonLaunches, rebounds, airTicks;
        }
sealed class Sandbox : IDisposable
        {
            readonly Scene scene;
            readonly PhysicsScene2D physics;
            GameObject root;
            public Sandbox()
            {
                if (!Application.isPlaying) throw new InvalidOperationException("Physical validation must run in Play Mode so real collision/trigger callbacks execute.");
                scene = SceneManager.CreateScene("Octo validation " + Guid.NewGuid().ToString("N"), new CreateSceneParameters(LocalPhysicsMode.Physics2D));
                physics = scene.GetPhysicsScene2D();
            }
            public ReplayResult Replay(LevelDefinition level, LevelObjectCatalog catalog, OctoPhysicsProfile profile, int[] holds, int delay, float aspect = .5625f)
            {
                if (root != null) UnityEngine.Object.DestroyImmediate(root);
                root = new GameObject("Isolated validation");
                root.SetActive(false);
                SceneManager.MoveGameObjectToScene(root, scene);
                var game = root.AddComponent<OctoGame>();
                game.BeginValidation();
                var cameraObject = new GameObject("Validation camera");
                cameraObject.transform.SetParent(root.transform, false);
                var camera = cameraObject.AddComponent<Camera>();
                camera.enabled = false;
                camera.orthographic = true;
                camera.aspect = aspect;
                camera.orthographicSize = Mathf.Max(13.4f, 8.55f / aspect) * .5f;
                camera.transform.position = new Vector3(level.cameraStart, 0, -10);
                var player = GeneratedLevelLoader.Populate(root.transform, level, catalog, profile, game, camera, true);
                var frame = cameraObject.AddComponent<PortraitFrame>();
                frame.enabled = false;
                frame.view = camera;
                frame.follow = player;
                frame.followStart = level.cameraStart;
                frame.followEnd = level.cameraEnd;
                foreach (var renderer in root.GetComponentsInChildren<Renderer>(true)) renderer.enabled = false;
                root.SetActive(true);
                Physics2D.SyncTransforms();
                var trace = new List<Vector2>();
                var ladles = root.GetComponentsInChildren<MovingLadle>();
                var spoons = root.GetComponentsInChildren<Spoon>();
                var pads = root.GetComponentsInChildren<ReboundPad>();
                var air = root.GetComponentsInChildren<AirCurrent>();
                int finalFlightIndex = 0;
                int segment = 0, holdAge = 0, flightAge = 0, pressAge = 0, usedHooks = 0;
bool awaiting = true;
                float ropeError = 0;
                string reason = "Route timed out";
                for (int tick = 0; tick < MaxTicks && game.Playing; tick++)
                {
                    frame.StepFollow(Dt);
                    player.RefreshTarget();
                    if (awaiting)
                    {
                        if (segment == 0 || flightAge >= delay)
                        {
                            if (player.TryAttach())
                            {
                                if (player.Attached != player.anchors[segment]) { reason = "Actual highlighted target disagrees with route"; break; }
                                awaiting = false;
                                holdAge = 0;
                                usedHooks++;
                            }
                            else if (++pressAge > Mathf.CeilToInt(profile.Buffer / Dt)) { reason = "Catch buffer expired"; break; }
                        }
                        flightAge++;
                    }
                    else if (segment < holds.Length && holdAge++ >= holds[segment])
                    {
                        player.Release();
                        segment++;
                        flightAge = pressAge = 0;
                        awaiting = segment < holds.Length;
                        if (!awaiting) finalFlightIndex = trace.Count;
                    }
                    foreach (var ladle in ladles) ladle.PhysicsStep(Dt);
                    foreach (var spoon in spoons) spoon.PhysicsStep(Dt);
                    player.PhysicsStep(Dt);
                    if (spoons.Length > 0) Physics2D.SyncTransforms();
                    if (!physics.Simulate(Dt)) throw new InvalidOperationException("Local PhysicsScene2D refused simulation");
if ((tick & 1) == 0) trace.Add(player.body.position);
                    if (player.Attached != null)
                        ropeError = Mathf.Max(ropeError, Vector2.Distance(player.body.position, player.Attached.Point) - player.joint.distance);
                    if (!level.bounds.Contains(player.body.position)) { reason = "Exited playable bounds"; break; }
                }
                int spoonCount = 0, padCount = 0, airCount = 0;
                foreach (var spoon in spoons) spoonCount += spoon.LaunchCount;
                foreach (var pad in pads) padCount += pad.Bounces;
                foreach (var column in air) airCount += column.PhysicsTicks;
                bool won = game.Won && usedHooks == holds.Length && (!level.requireSpoon || spoonCount > 0)
                    && (!level.requireRebound || padCount > 0) && (!level.requireAir || airCount > 0);
                if (game.Lost) reason = "Failed or stranded";
if (game.Won && !won) reason = "Goal shortcut skipped a required transfer";
                if (!won && trace.Count > 0)
                    reason += "; hooks=" + usedHooks + "; start=" + trace[0] + "; middle=" + trace[trace.Count / 2] + "; end=" + trace[trace.Count - 1] + "; velocity=" + player.body.linearVelocity + "; playing=" + game.Playing;
                return new ReplayResult { won = won, usedHooks = usedHooks, collected = game.Collected, ropeError = ropeError,
                    reason = won ? "Complete physical route" : reason, trace = trace.ToArray(), finalFlightIndex = finalFlightIndex,
                    spoonLaunches = spoonCount, rebounds = padCount, airTicks = airCount };
            }
public void Dispose()
            {
if (root != null) UnityEngine.Object.DestroyImmediate(root);
                if (scene.IsValid() && scene.isLoaded) SceneManager.UnloadSceneAsync(scene);
            }
        }
        public static ReplayResult Replay(LevelDefinition level, LevelObjectCatalog catalog, OctoPhysicsProfile profile, int[] holds, int catchDelay, float aspect = .5625f)
        {
            using (var sandbox = new Sandbox()) return sandbox.Replay(level, catalog, profile, holds, catchDelay, aspect);
        }
        public static PhysicsValidationReport Validate(LevelDefinition level, LevelObjectCatalog catalog, OctoPhysicsProfile profile, LevelPattern suppliedPattern = null)
        {
            if (level.route.Length < 1 || level.route.Length > 4) throw new InvalidOperationException("Routes require one to four hooks.");
            var report = new PhysicsValidationReport { physicsHash = profile.Fingerprint, generatorVersion = LevelGenerator.Version, reason = "No robust full route within the bounded search" };
            var pattern = suppliedPattern != null ? suppliedPattern : LevelPattern.ForStage(level.stage);
var basePlacements = level.placements;
            var baseBounds = level.bounds;
            float baseCameraEnd = level.cameraEnd;
            int[] winning = null;
            ReplayResult witness = null;
            const int delay = 7;
            try
            {
                using (var sandbox = new Sandbox())
                {
                    foreach (var holds in HoldCandidates(level.route.Length))
                    {
                        if (report.simulatedRoutes >= 512) break;
                        level.placements = basePlacements;
                        level.bounds = baseBounds;
                        level.cameraEnd = baseCameraEnd;
                        level.requireSpoon = level.requireRebound = level.requireAir = false;
                        var result = sandbox.Replay(level, catalog, profile, holds, delay);
                        report.simulatedRoutes++;
                        if (!result.won) { report.reason = result.reason; continue; }
                        if (pattern.spoon || pattern.rebound || pattern.air || pattern.gate || pattern.lowTray)
                        {
                            if (!Decorate(sandbox, level, catalog, profile, pattern, holds, delay, result, report)) continue;
                            result = sandbox.Replay(level, catalog, profile, holds, delay);
                            report.simulatedRoutes++;
                            if (!result.won) { report.reason = "Prop route failed: " + result.reason; continue; }
                        }
                        float window = MeasureWindow(sandbox, level, catalog, profile, holds, delay, report);
                        if (window + .001f < pattern.minimumWindow) { report.reason = "Fragile release/catch window: " + window; continue; }
                        winning = holds;
                        witness = result;
                        report.minimumWindow = window;
                        break;
                    }
                    if (winning == null) return report;
                    var placements = new List<LevelPlacement>(level.placements);
                    placements.RemoveAll(p => p.kind == LevelObjectKind.Drop);
                    for (int i = 0; i < 3; i++)
                    {
                        int index = Mathf.Clamp(Mathf.RoundToInt(witness.trace.Length * (.23f + i * .25f)), 1, witness.trace.Length - 2);
                        placements.Add(new LevelPlacement { kind = LevelObjectKind.Drop, point = witness.trace[index], scale = Vector2.one, id = "drop-" + i });
                    }
                    level.placements = placements.ToArray();
                    var allDrops = sandbox.Replay(level, catalog, profile, winning, delay);
                    report.simulatedRoutes++;
                    if (!allDrops.won || allDrops.collected != 3) { report.reason = "All-drop replay failed: " + allDrops.collected; return report; }
                    report.accepted = true;
                    report.layoutHash = level.LayoutHash;
                    report.reason = "Complete " + pattern.motif + " route; real prop interactions and all three drops verified";
                    report.holdTicks = winning;
                    report.catchDelayTicks = delay;
                    report.collected = allDrops.collected;
                    report.maximumRopeError = allDrops.ropeError;
                    report.trace = allDrops.trace;
                }
                return report;
            }
            finally { if (suppliedPattern == null) UnityEngine.Object.DestroyImmediate(pattern); }
        }
static IEnumerable<int[]> HoldCandidates(int count)
        {
            int[] first = { 38, 30, 46, 22, 54, 62, 18 };
            int[] later = { 34, 42, 26, 50, 18, 58 };
            int combinations = 1;
            for (int i = 1; i < count; i++) combinations *= later.Length;
            foreach (int initial in first)
                for (int code = 0; code < combinations; code++)
                {
                    var holds = new int[count]; holds[0] = initial;
                    int number = code;
                    for (int i = 1; i < count; i++) { holds[i] = later[number % later.Length]; number /= later.Length; }
                    yield return holds;
                }
        }
        static bool Decorate(Sandbox sandbox, LevelDefinition level, LevelObjectCatalog catalog, OctoPhysicsProfile profile,
            LevelPattern pattern, int[] holds, int delay, ReplayResult witness, PhysicsValidationReport report)
        {
            int start = Mathf.Clamp(witness.finalFlightIndex, 0, witness.trace.Length - 2);
            int remaining = witness.trace.Length - start;
            int landing = Mathf.Clamp(start + Mathf.RoundToInt(remaining * .48f), start + 1, witness.trace.Length - 2);
            // Choose a genuine descending point, not an arbitrary screen location.
            while (landing < witness.trace.Length - 2 && witness.trace[landing].y >= witness.trace[landing - 1].y) landing++;
            Vector2 point = witness.trace[landing];
            var placements = new List<LevelPlacement>(level.placements);
            if (pattern.spoon) placements.Add(new LevelPlacement { kind = LevelObjectKind.Spoon, point = point + Vector2.down * .34f, scale = Vector2.one, id = "spoon-landing" });
            if (pattern.rebound) placements.Add(new LevelPlacement { kind = LevelObjectKind.Rebound, point = point + Vector2.down * .4f, scale = Vector2.one, id = "mitt-recovery" });
            if (pattern.air) placements.Add(new LevelPlacement { kind = LevelObjectKind.AirCurrent, point = point + Vector2.down * .2f, scale = new Vector2(.85f, 1), id = "rising-air" });
            if (pattern.gate)
            {
                int switchIndex = Mathf.Clamp(start + Mathf.RoundToInt(remaining * .19f), start + 1, witness.trace.Length - 2);
                placements.Add(new LevelPlacement { kind = LevelObjectKind.PressureGate, point = witness.trace[switchIndex], scale = Vector2.one, id = "open-passage" });
            }
            if (pattern.lowTray)
                placements.Add(new LevelPlacement { kind = LevelObjectKind.Tray, point = point + Vector2.up * 1.4f, scale = new Vector2(.8f, 1), id = "low-passage" });
            level.requireSpoon = pattern.spoon;
            level.requireRebound = pattern.rebound;
            level.requireAir = pattern.air;
            if (pattern.spoon || pattern.rebound || pattern.air)
            {
                var goal = placements.Find(p => p.kind == LevelObjectKind.WaterGoal);
                placements.RemoveAll(p => p.kind == LevelObjectKind.WaterGoal);
                level.placements = placements.ToArray();
                level.bounds = Rect.MinMaxRect(-5.3f, -7f, level.bounds.xMax + 12f, 6f);
                level.cameraEnd = level.bounds.xMax - 3;
                var flight = sandbox.Replay(level, catalog, profile, holds, delay);
                report.simulatedRoutes++;
                if (pattern.spoon && flight.spoonLaunches == 0 || pattern.rebound && flight.rebounds == 0 || pattern.air && flight.airTicks == 0)
                { report.reason = "Required prop was not contacted on the physical trajectory"; return false; }
                bool crossing = false;
                for (int i = Mathf.Max(1, flight.finalFlightIndex); i < flight.trace.Length; i++)
                    if (flight.trace[i - 1].y > goal.point.y && flight.trace[i].y <= goal.point.y)
                    {
                        goal.point = new Vector2(flight.trace[i].x, goal.point.y);
                        crossing = true; break;
                    }
                if (!crossing) { report.reason = "Reactive flight never reaches a descending water entry"; return false; }
                placements.Add(goal);
                for (int i = 0; i < placements.Count; i++)
                    if (placements[i].id == "goal-platform")
                    {
                        var support = placements[i];
                        support.point = goal.point + Vector2.down * .6f;
                        placements[i] = support;
                    }
                level.bounds = Rect.MinMaxRect(-5.3f, -7f, goal.point.x + 3, 6f);
level.cameraEnd = Mathf.Max(0, goal.point.x - 2.8f);
                var transition = level.route[level.route.Length - 1]; transition.exitTarget = goal.point; level.route[level.route.Length - 1] = transition;
            }
            level.placements = placements.ToArray();
            return true;
        }
static float MeasureWindow(Sandbox sandbox, LevelDefinition level, LevelObjectCatalog catalog, OctoPhysicsProfile profile, int[] holds, int delay, PhysicsValidationReport report)
        {
            float minimum = float.PositiveInfinity;
            for (int axis = 0; axis < holds.Length; axis++)
            {
                int successfulTicks = 1;
                foreach (int sign in new[] { -1, 1 })
                    for (int delta = 2; delta <= 20; delta += 2)
                    {
                        int[] sample = (int[])holds.Clone();
                        sample[axis] += delta * sign;
                        if (sample[axis] < 1) break;
                        var replay = sandbox.Replay(level, catalog, profile, sample, delay);
                        report.simulatedRoutes++;
                        if (!replay.won) break;
                        successfulTicks += 2;
                    }
                minimum = Mathf.Min(minimum, successfulTicks * Dt);
            }
            // Test the corners of a small multi-action jitter box; single-axis windows alone
            // can hide a fragile chain whose errors compound into the final landing.
            int dimensions = holds.Length + (holds.Length > 1 ? 1 : 0);
            for (int mask = 0; mask < (1 << dimensions); mask++)
            {
                var sample = (int[])holds.Clone();
                for (int i = 0; i < sample.Length; i++) sample[i] += (mask & (1 << i)) == 0 ? -2 : 2;
                int catchDelay = holds.Length > 1 ? delay + ((mask & (1 << holds.Length)) == 0 ? -2 : 2) : delay;
                var replay = sandbox.Replay(level, catalog, profile, sample, catchDelay);
                report.simulatedRoutes++;
                if (!replay.won) return 0;
            }
            return minimum;
}
    }
}
