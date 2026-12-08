using System;
using System.Collections.Generic;
using UnityEngine;

namespace OctoHook.Generation
{
    /// <summary>Colours and wall art of one chapter's kitchen.</summary>
    [Serializable]
    public sealed class KitchenTheme
    {
        public string name = "Kitchen";
        [Tooltip("Back wall, drawn behind everything and kept fixed to the camera.")]
        public Sprite wall;
        [Tooltip("Fraction of the wall art cut from the top (painted cabinets that would clash with the level's own).")]
        [Range(0, .4f)] public float cropTop;
        public Color cabinet = new(.56f, .71f, .60f);
        public Color cabinetShade = new(.47f, .62f, .52f);
        public Color knob = new(.86f, .74f, .52f);
        public Color counter = new(.85f, .62f, .40f);
        public Color counterEdge = new(.70f, .47f, .28f);
        public Color metal = new(.62f, .66f, .70f);
        public Color floor = new(.55f, .42f, .34f);
    }

    /// <summary>
    /// Art used to furnish generated levels. Pure decoration: nothing here has a collider, so dressing a level
    /// never changes the physics that validated it.
    /// </summary>
    [CreateAssetMenu(menuName = "Octo Hook/Generation/Kitchen Dressing")]
    public sealed class KitchenDressing : ScriptableObject
    {
        public const string ResourceName = "OctoDressing";
        [Tooltip("White rounded rectangle with 9-slice borders, tinted for cabinets, counters and shelves.")]
        public Sprite panel;
        public Sprite[] shelfProps = Array.Empty<Sprite>();
        public KitchenTheme[] themes = Array.Empty<KitchenTheme>();

        readonly Dictionary<KitchenTheme, Sprite> walls = new();

        public static KitchenDressing Load() => Resources.Load<KitchenDressing>(ResourceName);

        /// <summary>Theme for chapter <paramref name="chapter"/> (1-based); chapters beyond the list cycle.</summary>
        public KitchenTheme Theme(int chapter) =>
            themes.Length == 0 ? null : themes[((Mathf.Max(1, chapter) - 1) % themes.Length + themes.Length) % themes.Length];

        /// <summary>The theme's wall with the painted cabinets cut off.</summary>
        public Sprite Wall(KitchenTheme theme)
        {
            if (theme == null || theme.wall == null) return null;
            if (theme.cropTop <= 0) return theme.wall;
            if (walls.TryGetValue(theme, out var cached) && cached != null) return cached;
            var source = theme.wall;
            var rect = source.textureRect;
            rect.height *= 1 - theme.cropTop;
            var sprite = Sprite.Create(source.texture, rect, new Vector2(.5f, .5f), source.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            sprite.name = source.name + " (wall)";
            walls[theme] = sprite;
            return sprite;
        }
    }
}
