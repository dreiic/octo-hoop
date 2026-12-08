using System;
using UnityEngine;

namespace OctoHook.Generation
{
    [Serializable]
    public struct LevelPlacement
    {
        public LevelObjectKind kind;
        [Tooltip("World position of the catalogued interaction point, not the art pivot.")]
        public Vector2 point;
        public Vector2 scale;
        public string id;
    }
    [Serializable]
    public struct RouteTransition
    {
        public int hookIndex;
        public Vector2 entry;
        public Vector2 exitTarget;
        public Rect clearanceCorridor;
        public float requiredWindow;
    }
    [Serializable]
    public sealed class PhysicsValidationReport
    {
        public bool accepted;
        public string reason;
        public string physicsHash;
        public string layoutHash;
        public int generatorVersion;
public int[] holdTicks = Array.Empty<int>();
        public int catchDelayTicks;
        public float minimumWindow;
        public int simulatedRoutes;
        public int collected;
        public float maximumRopeError;
        public Vector2[] trace = Array.Empty<Vector2>();
    }
    [CreateAssetMenu(menuName = "Octo Hook/Generation/Level Definition")]
    public sealed class LevelDefinition : ScriptableObject
    {
        public int seed;
        public int stage = 1;
        public int generatorVersion;
        public string title;
        public string hint;
        public Vector2 spawn;
        public Rect bounds;
        public float cameraStart;
        public float cameraEnd;
        public float goalWidth;
        public ChallengeMotif motif;
        public bool requireSpoon, requireRebound, requireAir;
        public LevelPlacement[] placements = Array.Empty<LevelPlacement>();
public RouteTransition[] route = Array.Empty<RouteTransition>();
        public PhysicsValidationReport validation = new();
        [Serializable]
        sealed class LayoutStamp
        {
            public int seed, stage, version;
            public Vector2 spawn;
            public Rect bounds;
            public float cameraStart, cameraEnd;
            public ChallengeMotif motif;
            public bool requireSpoon, requireRebound, requireAir;
            public LevelPlacement[] placements;
public RouteTransition[] route;
        }
        public string LayoutHash
        {
            get
            {
                var stamp = new LayoutStamp { seed = seed, stage = stage, version = generatorVersion, spawn = spawn, bounds = bounds,
                    cameraStart = cameraStart, cameraEnd = cameraEnd, placements = placements, route = route,
                    motif = motif, requireSpoon = requireSpoon, requireRebound = requireRebound, requireAir = requireAir };
                uint hash = 2166136261;
foreach (char character in JsonUtility.ToJson(stamp)) hash = (hash ^ character) * 16777619;
                return hash.ToString("X8");
            }
        }
        public bool IsValidated(OctoPhysicsProfile profile) => validation != null && validation.accepted
            && profile != null && validation.physicsHash == profile.Fingerprint && validation.layoutHash == LayoutHash
            && validation.generatorVersion == generatorVersion;
}
}
