using System;
using OctoHook.Generation.Chunks;
using UnityEngine;

namespace OctoHook.Generation
{
    [Serializable]
    public struct SegmentEntry
    {
        public LevelDefinition level;
        public SegmentInfo info;
    }

    /// <summary>
    /// Physically validated kitchen segments for endless runs, baked in the Editor
    /// (Octo Hook → Generator → Bake endless segment library). Lives in a Resources folder so the game finds it.
    /// </summary>
    [CreateAssetMenu(menuName = "Octo Hook/Generation/Endless Segment Library")]
    public sealed class SegmentLibrary : ScriptableObject
    {
        public const string ResourceName = "OctoEndlessLibrary";
        public LevelObjectCatalog catalog;
        public OctoPhysicsProfile physics;
        public SegmentEntry[] entries = Array.Empty<SegmentEntry>();

        public static SegmentLibrary Load() => Resources.Load<SegmentLibrary>(ResourceName);
        public int Count => entries.Length;

        public SegmentInfo[] Infos()
        {
            var infos = new SegmentInfo[entries.Length];
            for (int i = 0; i < infos.Length; i++) infos[i] = entries[i].info;
            return infos;
        }
    }
}
