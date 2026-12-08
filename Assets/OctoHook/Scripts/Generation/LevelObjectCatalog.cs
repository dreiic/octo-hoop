using System;
using UnityEngine;

namespace OctoHook.Generation
{
    public enum LevelObjectKind { FixedHook, MovingLadle, Spoon, Rebound, AirCurrent, PressureGate, Platform, Tray, WaterGoal, Drop }

    [Serializable]
    public struct CatalogEntry
    {
        public LevelObjectKind kind;
        public GameObject prefab;
        [Tooltip("Envelope including physical and visual extents, relative to placement origin.")]
        public Rect envelope;
        [Tooltip("Local attachment/interaction point relative to placement origin.")]
        public Vector2 interactionPoint;
    }

    [CreateAssetMenu(menuName = "Octo Hook/Generation/Object Catalog")]
    public sealed class LevelObjectCatalog : ScriptableObject
    {
        [SerializeField] GameObject playerPrefab;
        [SerializeField] CatalogEntry[] entries = Array.Empty<CatalogEntry>();
        public GameObject PlayerPrefab => playerPrefab;
        public CatalogEntry[] Entries => entries;
        public CatalogEntry Entry(LevelObjectKind kind)
        {
            foreach (var entry in entries) if (entry.kind == kind && entry.prefab != null) return entry;
            throw new InvalidOperationException("Missing catalog prefab: " + kind);
        }
    }
}
