using System.Collections.Generic;
using UnityEngine;

namespace OctoHook.Generation
{
    /// <summary>
    /// Furnishes a generated level so it reads as a real kitchen: wall cabinets that every hook hangs from,
    /// counters under the start and the glass (with the drop between them left open), a floor, and a few shelves
    /// placed only where the validated flight path never goes. Decoration only: no colliders, deterministic per level.
    /// </summary>
    public static class LevelDresser
    {
        const float SlabHeight = .38f;
        const float CabinetDepthShadow = .14f;
        /// <summary>How close decoration may come to the validated flight path.</summary>
        const float PathClearance = 1.05f;

        public static Transform Dress(Transform parent, LevelDefinition level, LevelObjectCatalog catalog, KitchenDressing art, KitchenTheme theme)
        {
            if (level == null || art == null || art.panel == null || theme == null) return null;
            var root = new GameObject("Kitchen dressing").transform;
            root.SetParent(parent, false);
            var random = new System.Random(level.seed * 31 + 7);
            var trace = level.validation != null ? level.validation.trace : System.Array.Empty<Vector2>();

            float left = level.bounds.xMin - 8, right = level.bounds.xMax + 9;
            float floorTop = level.bounds.yMin - .9f;
            var obstacles = new List<Rect>();
            var anchors = new List<Vector2>();
            LevelPlacement? spawnPlatform = null, goalPlatform = null;
            foreach (var placement in level.placements)
            {
                var entry = catalog.Entry(placement.kind);
                Vector2 origin = placement.point - Vector2.Scale(entry.interactionPoint, placement.scale);
                var envelope = new Rect(origin + Vector2.Scale(entry.envelope.position, placement.scale), Vector2.Scale(entry.envelope.size, placement.scale));
                obstacles.Add(envelope);
                if (placement.kind == LevelObjectKind.FixedHook) anchors.Add(origin + new Vector2(0, .95f));
                if (placement.kind == LevelObjectKind.MovingLadle) anchors.Add(origin + new Vector2(0, .8f));
                // Gate shutters and trays hang on rods too: keep shelves out of the column above them.
                if (placement.kind == LevelObjectKind.PressureGate || placement.kind == LevelObjectKind.Tray)
                    obstacles.Add(Rect.MinMaxRect(envelope.xMin, envelope.yMin, envelope.xMax, 99));
                if (placement.id == "spawn-platform") spawnPlatform = placement;
                if (placement.id == "goal-platform") goalPlatform = placement;
            }

            // Wall cabinets sit above every hook and above the highest point of the flight.
            float highest = 2.2f;
            foreach (var anchor in anchors) highest = Mathf.Max(highest, anchor.y + .55f);
            foreach (var point in trace) highest = Mathf.Max(highest, point.y + .9f);
            float cabinetBottom = highest;
            WallCabinets(root, art, theme, random, left, right, cabinetBottom);
            foreach (var anchor in anchors) Rod(root, art, theme, anchor, cabinetBottom);

            // Floor far below the drop, so a miss reads as falling off the counter, not out of the world.
            Box(root, art, "Floor", Rect.MinMaxRect(left, floorTop - 12, right, floorTop), theme.floor, -48);
            Box(root, art, "Skirting", Rect.MinMaxRect(left, floorTop - .02f, right, floorTop + .16f), Shade(theme.floor, .82f), -47);

            if (spawnPlatform is { } start)
            {
                float halfWidth = 1.1f * start.scale.x;
                Counter(root, art, theme, random, left, start.point.x + halfWidth, start.point.y, floorTop, "Start counter");
            }
            if (goalPlatform is { } goal)
            {
                float halfWidth = 1.1f * goal.scale.x;
                Counter(root, art, theme, random, goal.point.x - halfWidth, right, goal.point.y, floorTop, "Goal counter");
            }

            Supports(root, parent, art, theme, level, cabinetBottom);
            Shelves(root, art, theme, random, level, trace, obstacles, anchors, cabinetBottom);
            return root;
        }

        /// <summary>Hides the stretched platform art; the dressed counter draws those surfaces instead.</summary>
        public static void HidePlatformArt(Transform levelRoot, LevelDefinition level)
        {
            foreach (var placement in level.placements)
            {
                if (placement.kind != LevelObjectKind.Platform) continue;
                var instance = levelRoot.Find(placement.id);
                if (instance == null) continue;
                foreach (var renderer in instance.GetComponentsInChildren<SpriteRenderer>(true)) renderer.enabled = false;
            }
        }

        static void WallCabinets(Transform root, KitchenDressing art, KitchenTheme theme, System.Random random, float left, float right, float bottom)
        {
            const float doorHeight = 3.1f;
            float top = bottom + doorHeight + .42f;
            Box(root, art, "Wall cabinets", Rect.MinMaxRect(left, bottom, right, top), theme.cabinet, -40);
            Box(root, art, "Cabinet shadow", Rect.MinMaxRect(left, bottom - CabinetDepthShadow, right, bottom + .02f), new Color(0, 0, 0, .12f), -41);
            Box(root, art, "Cabinet trim", Rect.MinMaxRect(left, bottom, right, bottom + .16f), theme.cabinetShade, -38);
            Box(root, art, "Cabinet crown", Rect.MinMaxRect(left, top - .2f, right, top + .12f), theme.cabinetShade, -38);
            float x = left + .1f;
            while (x < right - .5f)
            {
                float width = Mathf.Min(right - .1f - x, Range(random, 1.7f, 2.3f));
                var door = Rect.MinMaxRect(x + .07f, bottom + .26f, x + width - .07f, bottom + .26f + doorHeight - .1f);
                Box(root, art, "Cabinet door", door, theme.cabinetShade, -39);
                Box(root, art, "Door panel", Inset(door, .17f), theme.cabinet, -38);
                bool knobLeft = random.NextDouble() < .5;
                Knob(root, art, theme, new Vector2(knobLeft ? door.xMin + .28f : door.xMax - .28f, door.yMin + .36f), -37);
                x += width;
            }
        }

        /// <summary>
        /// Mounts every obstacle on something: spoons, mitts, fans and switches stand on wall shelves,
        /// gate shutters and trays hang from the cabinets on rods. Nothing in the kitchen floats.
        /// </summary>
        static void Supports(Transform root, Transform level, KitchenDressing art, KitchenTheme theme, LevelDefinition definition, float cabinetBottom)
        {
            foreach (var placement in definition.placements)
            {
                var instance = level.Find(placement.id);
                if (instance == null) continue;
                switch (placement.kind)
                {
                    case LevelObjectKind.Spoon:
                        if (PartBounds(instance, out var cork, "Cork")) Bracket(root, art, theme, cork.center.x, cork.min.y, Mathf.Max(1.1f, cork.size.x + .6f));
                        break;
                    case LevelObjectKind.Rebound:
                        if (PartBounds(instance, out var mitt)) Bracket(root, art, theme, mitt.center.x, mitt.min.y, mitt.size.x + .3f);
                        break;
                    case LevelObjectKind.AirCurrent:
                        if (PartBounds(instance, out var fan, "Fan foot", "Fan stand and casing", "Fan housing")) Bracket(root, art, theme, fan.center.x, fan.min.y, Mathf.Max(1.2f, fan.size.x + .5f));
                        break;
                    case LevelObjectKind.PressureGate:
                        if (PartBounds(instance, out var press, "Pressure Switch(Clone)", "Switch base")) Bracket(root, art, theme, press.center.x, press.min.y, press.size.x + .4f);
                        if (PartBounds(instance, out var shutter, "Sliding shutter(Clone)", "Amber shutter"))
                            Rod(root, art, theme, new Vector2(shutter.center.x, shutter.max.y), cabinetBottom);
                        break;
                    case LevelObjectKind.Tray:
                        if (PartBounds(instance, out var tray))
                        {
                            Rod(root, art, theme, new Vector2(tray.min.x + .25f, tray.max.y), cabinetBottom);
                            Rod(root, art, theme, new Vector2(tray.max.x - .25f, tray.max.y), cabinetBottom);
                        }
                        break;
                }
            }
        }

        /// <summary>World bounds of the first named child that exists (or of the whole object).</summary>
        static bool PartBounds(Transform instance, out Bounds bounds, params string[] names)
        {
            Transform part = null;
            foreach (var name in names)
            {
                foreach (var child in instance.GetComponentsInChildren<Transform>(true))
                    if (child.name == name) { part = child; break; }
                if (part != null) break;
            }
            if (part == null) part = instance;
            bool any = false;
            bounds = default;
            foreach (var renderer in part.GetComponentsInChildren<SpriteRenderer>(false))
            {
                if (!renderer.enabled || renderer.sprite == null) continue;
                if (!any) { bounds = renderer.bounds; any = true; }
                else bounds.Encapsulate(renderer.bounds);
            }
            return any;
        }

        static void Bracket(Transform root, KitchenDressing art, KitchenTheme theme, float x, float top, float width)
        {
            float half = width * .5f;
            Box(root, art, "Support shelf", Rect.MinMaxRect(x - half, top - .16f, x + half, top + .02f), theme.counter, -3);
            Box(root, art, "Support shelf edge", Rect.MinMaxRect(x - half, top - .16f, x + half, top - .1f), theme.counterEdge, -3);
            float arm = Mathf.Min(half - .12f, .45f);
            foreach (float side in new[] { -arm, arm })
            {
                Box(root, art, "Support bracket", Rect.MinMaxRect(x + side - .04f, top - .62f, x + side + .04f, top - .16f), theme.metal, -4);
                Box(root, art, "Bracket brace", Rect.MinMaxRect(x + side - (side < 0 ? 0 : .22f), top - .26f, x + side + (side < 0 ? .22f : 0), top - .2f), theme.metal, -4);
            }
        }

        static void Rod(Transform root, KitchenDressing art, KitchenTheme theme, Vector2 bottom, float cabinetBottom)
        {
            if (cabinetBottom <= bottom.y) return;
            Box(root, art, "Hook rod", Rect.MinMaxRect(bottom.x - .045f, bottom.y - .05f, bottom.x + .045f, cabinetBottom), theme.metal, -25);
            Box(root, art, "Rod plate", Rect.MinMaxRect(bottom.x - .22f, cabinetBottom - .09f, bottom.x + .22f, cabinetBottom + .02f), Shade(theme.metal, .85f), -24);
        }

        static void Counter(Transform root, KitchenDressing art, KitchenTheme theme, System.Random random, float xMin, float xMax, float top, float floorTop, string name)
        {
            var slab = Rect.MinMaxRect(xMin - .06f, top - SlabHeight, xMax + .1f, top);
            Box(root, art, name, slab, theme.counter, 1);
            Box(root, art, name + " edge", Rect.MinMaxRect(slab.xMin, slab.yMin, slab.xMax, slab.yMin + .11f), theme.counterEdge, 1);
            var body = Rect.MinMaxRect(xMin + .08f, floorTop + .1f, xMax - .1f, slab.yMin);
            if (body.height < .4f) return;
            Box(root, art, name + " cupboard", body, theme.cabinet, -14);
            Box(root, art, name + " shadow", Rect.MinMaxRect(body.xMin, body.yMax - .16f, body.xMax, body.yMax), new Color(0, 0, 0, .14f), -13);
            Box(root, art, name + " kick", Rect.MinMaxRect(body.xMin, body.yMin, body.xMax, body.yMin + .32f), theme.cabinetShade, -13);
            // Doors are laid out from the visible inner edge, so the edge next to the drop always ends on a whole door.
            bool fromRight = name.StartsWith("Start");
            float doorTop = body.yMax - .28f, doorBottom = body.yMin + .44f;
            if (doorTop - doorBottom < .6f) return;
            float span = body.width - .16f;
            int count = Mathf.Max(1, Mathf.RoundToInt(span / Range(random, 1.55f, 1.95f)));
            float width = span / count;
            for (int i = 0; i < count; i++)
            {
                float x0 = fromRight ? body.xMax - .08f - (i + 1) * width : body.xMin + .08f + i * width;
                var door = Rect.MinMaxRect(x0 + .06f, doorBottom, x0 + width - .06f, doorTop);
                Box(root, art, name + " door", door, theme.cabinetShade, -12);
                Box(root, art, name + " door panel", Inset(door, .16f), theme.cabinet, -11);
                Knob(root, art, theme, new Vector2(i % 2 == 0 ? door.xMax - .26f : door.xMin + .26f, door.yMax - .34f), -10);
            }
        }

        static void Shelves(Transform root, KitchenDressing art, KitchenTheme theme, System.Random random, LevelDefinition level,
            Vector2[] trace, List<Rect> obstacles, List<Vector2> anchors, float cabinetBottom)
        {
            if (art.shelfProps.Length == 0) return;
            var candidates = new List<Vector2>();
            for (float x = level.bounds.xMin + 1.2f; x < level.bounds.xMax - 1.2f; x += .45f)
                for (float y = -1.4f; y < cabinetBottom - 1.8f; y += .45f)
                    candidates.Add(new Vector2(x, y));
            // Shuffle deterministically, then keep the first few that are clear of everything.
            for (int i = candidates.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (candidates[i], candidates[j]) = (candidates[j], candidates[i]);
            }
            var placed = new List<Vector2>();
            int wanted = 1 + random.Next(2);
            foreach (var at in candidates)
            {
                if (placed.Count >= wanted) break;
                var footprint = Rect.MinMaxRect(at.x - .85f, at.y - .25f, at.x + .85f, at.y + 1.45f);
                if (!Clear(footprint, trace, obstacles, anchors, cabinetBottom)) continue;
                bool crowded = false;
                foreach (var other in placed) crowded |= Mathf.Abs(other.x - at.x) < 3.2f;
                if (crowded) continue;
                placed.Add(at);
                Box(root, art, "Shelf", Rect.MinMaxRect(at.x - .8f, at.y - .14f, at.x + .8f, at.y), theme.counter, -30);
                Box(root, art, "Shelf edge", Rect.MinMaxRect(at.x - .8f, at.y - .14f, at.x + .8f, at.y - .09f), theme.counterEdge, -30);
                Box(root, art, "Shelf bracket", Rect.MinMaxRect(at.x - .55f, at.y - .42f, at.x - .47f, at.y - .14f), theme.metal, -31);
                Box(root, art, "Shelf bracket", Rect.MinMaxRect(at.x + .47f, at.y - .42f, at.x + .55f, at.y - .14f), theme.metal, -31);
                var prop = art.shelfProps[random.Next(art.shelfProps.Length)];
                var go = new GameObject("Shelf prop");
                go.transform.SetParent(root, false);
                var renderer = go.AddComponent<SpriteRenderer>();
                renderer.sprite = prop;
                renderer.sortingOrder = -29;
                float scale = 1.25f / Mathf.Max(.01f, prop.bounds.size.y);
                go.transform.localScale = new Vector3(random.NextDouble() < .5 ? scale : -scale, scale, 1);
                // Sit the sprite's lowest opaque-ish row (its bounds bottom) on the shelf.
                go.transform.position = new Vector3(at.x, at.y - prop.bounds.min.y * scale - .06f, 0);
            }
        }

        static bool Clear(Rect footprint, Vector2[] trace, List<Rect> obstacles, List<Vector2> anchors, float cabinetBottom)
        {
            if (footprint.yMax > cabinetBottom - .3f) return false;
            foreach (var point in trace)
                if (Distance(footprint, point) < PathClearance) return false;
            foreach (var obstacle in obstacles)
            {
                var grown = new Rect(obstacle.x - .45f, obstacle.y - .45f, obstacle.width + .9f, obstacle.height + .9f);
                if (grown.Overlaps(footprint)) return false;
            }
            foreach (var anchor in anchors)
                if (anchor.x > footprint.xMin - .5f && anchor.x < footprint.xMax + .5f) return false;
            return true;
        }

        static float Distance(Rect rect, Vector2 point)
        {
            float dx = Mathf.Max(rect.xMin - point.x, 0, point.x - rect.xMax);
            float dy = Mathf.Max(rect.yMin - point.y, 0, point.y - rect.yMax);
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        static void Knob(Transform root, KitchenDressing art, KitchenTheme theme, Vector2 at, int order)
        {
            float size = 2 * art.panel.border.x / art.panel.pixelsPerUnit; // only corners: a round knob
            Box(root, art, "Knob", new Rect(at.x - size / 2, at.y - size / 2, size, size), theme.knob, order);
        }

        /// <summary>A tinted rounded panel; strips thinner than the corner radius are stretched instead of sliced.</summary>
        static SpriteRenderer Box(Transform root, KitchenDressing art, string name, Rect rect, Color color, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.transform.position = new Vector3(rect.center.x, rect.center.y, 0);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = art.panel;
            renderer.color = color;
            renderer.sortingOrder = order;
            float corner = 2 * art.panel.border.x / art.panel.pixelsPerUnit;
            if (rect.width >= corner && rect.height >= corner)
            {
                renderer.drawMode = SpriteDrawMode.Sliced;
                renderer.size = rect.size;
            }
            else go.transform.localScale = new Vector3(rect.width / art.panel.bounds.size.x, rect.height / art.panel.bounds.size.y, 1);
            return renderer;
        }

        static Rect Inset(Rect rect, float amount) => Rect.MinMaxRect(rect.xMin + amount, rect.yMin + amount, rect.xMax - amount, rect.yMax - amount);
        static Color Shade(Color color, float amount) => new(color.r * amount, color.g * amount, color.b * amount, color.a);
        static float Range(System.Random random, float min, float max) => min + (max - min) * (float)random.NextDouble();
    }
}
