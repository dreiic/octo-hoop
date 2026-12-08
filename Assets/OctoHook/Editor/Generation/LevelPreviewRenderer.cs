using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using OctoHook.Generation;

namespace OctoHook.EditorGeneration
{
    /// <summary>
    /// Renders every baked campaign level the way a phone shows it (dressed kitchen, chapter wall, real prefabs)
    /// into Documentation/Previews: one strip per level (start, middle, end of the camera path) and one contact
    /// sheet per chapter. The validated flight path is drawn as white dots, so clutter on the route is easy to spot.
    /// </summary>
    public static class LevelPreviewRenderer
    {
        const string ScenePath = "Assets/OctoHook/Scenes/GeneratedKitchen.unity";
        const int Width = 540, Height = 1170, SheetColumns = 4;

        public static string OutputFolder => Path.Combine(Path.GetDirectoryName(Application.dataPath), "Documentation", "Previews");

        [MenuItem("Octo Hook/Generator/Render chapter previews")]
        public static void RenderAll()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new System.InvalidOperationException("Exit Play Mode before rendering previews.");
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var campaign = AssetDatabase.LoadAssetAtPath<CampaignDefinition>(ChapterGenerationAuthoring.CampaignPath);
            if (campaign == null || campaign.chapters == null || campaign.chapters.Length == 0)
            {
                Debug.LogWarning("[Preview] No campaign asset; bake a chapter first.");
                return;
            }
            string previous = EditorSceneManager.GetActiveScene().path;
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            try
            {
                for (int number = 1; ; number++)
                {
                    var chapter = AssetDatabase.LoadAssetAtPath<ChapterDefinition>(ChapterGenerationAuthoring.ChapterAssetPath(number));
                    if (chapter == null) break;
                    if (chapter == null) continue;
                    try { RenderChapter(chapter); }
                    catch (System.Exception exception) { Debug.LogException(exception); File.AppendAllText(Path.Combine(OutputFolder, "errors.txt"), chapter.title + ": " + exception + "\n"); }
                }
            }
            finally
            {
                EditorSceneManager.OpenScene(string.IsNullOrEmpty(previous) ? ScenePath : previous, OpenSceneMode.Single);
            }
            Debug.Log("[Preview] Done: " + OutputFolder);
        }

        static void RenderChapter(ChapterDefinition chapter)
        {
            var frame = Object.FindFirstObjectByType<PortraitFrame>();
            var view = frame.view;
            var loader = Object.FindFirstObjectByType<GeneratedLevelLoader>();
            var baked = new SerializedObject(loader).FindProperty("bakedRoot").objectReferenceValue as Transform;
            if (baked != null) baked.gameObject.SetActive(false);
            foreach (var decor in Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                if (decor.name == "Lower cabinet" && decor.GetComponentInParent<Canvas>() == null) decor.gameObject.SetActive(false);
            var dressing = KitchenDressing.Load();
            string folder = Path.Combine(OutputFolder, "Chapter" + chapter.chapterNumber.ToString("00"));
            Directory.CreateDirectory(folder);

            const int cellWidth = 400, cellHeight = 300;
            int rows = (chapter.levels.Length + SheetColumns - 1) / SheetColumns;
            var sheet = new Texture2D(cellWidth * SheetColumns, cellHeight * rows, TextureFormat.RGB24, false);
            float size = Mathf.Max(frame.minimumHeight, frame.levelWidth * Height / Width) * .5f;
            float halfWidth = size * Width / Height;
            float pixelsPerUnit = Height / (2 * size);
            for (int index = 0; index < chapter.levels.Length; index++)
            {
                var level = chapter.levels[index];
                if (level == null) continue;
                var root = new GameObject("Preview " + level.name).transform;
                float left = level.cameraStart - halfWidth, right = level.cameraEnd + halfWidth;
                int width = Mathf.CeilToInt((right - left) * pixelsPerUnit);
                var target = new RenderTexture(width, Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                var shot = new Texture2D(width, Height, TextureFormat.RGB24, false);
                try
                {
                    GeneratedLevelLoader.Populate(root, level, chapter.catalog, chapter.physics, null, view, true);
                    GeneratedLevelLoader.Furnish(root, level, chapter.catalog, dressing, chapter.chapterNumber, frame.background);
                    DrawTrace(root, level, dressing);
                    // In the game the wall is fixed to the portrait camera; here it is repeated along the panorama.
                    view.orthographicSize = size;
                    FitWall(frame, view, size);
                    frame.background.enabled = false;
                    var wallScale = frame.background.transform.localScale;
                    float wallY = frame.background.transform.localPosition.y;
                    float step = frame.background.sprite.bounds.size.x * wallScale.x;
                    for (float x = left + step * .5f; x - step * .5f < right; x += step)
                    {
                        var tile = new GameObject("wall").AddComponent<SpriteRenderer>();
                        tile.transform.SetParent(root, false);
                        tile.sprite = frame.background.sprite;
                        tile.sortingLayerID = frame.background.sortingLayerID;
                        tile.sortingOrder = frame.background.sortingOrder;
                        tile.transform.position = new Vector3(x, wallY, 0);
                        tile.transform.localScale = wallScale;
                    }
                    view.transform.position = new Vector3((left + right) * .5f, 0, -10);
                    view.targetTexture = target;
                    view.Render();
                    RenderTexture.active = target;
                    shot.ReadPixels(new Rect(0, 0, width, Height), 0, 0);
                    shot.Apply();
                    File.WriteAllBytes(Path.Combine(folder, "Level" + (index + 1).ToString("00") + ".png"), shot.EncodeToPNG());
                    int column = index % SheetColumns, row = rows - 1 - index / SheetColumns;
                    var cell = new Color[cellWidth * cellHeight];
                    float cellScale = Mathf.Max((float)width / cellWidth, (float)Height / cellHeight);
                    for (int y = 0; y < cellHeight; y++)
                        for (int x = 0; x < cellWidth; x++)
                        {
                            float u = x * cellScale / width, v = y * cellScale / Height;
                            cell[y * cellWidth + x] = u <= 1 && v <= 1 ? shot.GetPixelBilinear(u, v) : Color.white;
                        }
                    sheet.SetPixels(column * cellWidth, row * cellHeight, cellWidth, cellHeight, cell);
                }
                finally
                {
                    view.targetTexture = null;
                    RenderTexture.active = null;
                    frame.background.enabled = true;
                    Object.DestroyImmediate(root.gameObject);
                    Object.DestroyImmediate(shot);
                    target.Release();
                }
            }
            sheet.Apply();
            File.WriteAllBytes(Path.Combine(folder, "Sheet.png"), sheet.EncodeToPNG());
            Object.DestroyImmediate(sheet);
            Debug.Log("[Preview] " + chapter.title + ": " + chapter.levels.Length + " levels rendered to " + folder);
        }

        /// <summary>Same cover-fit the PortraitFrame applies at runtime.</summary>
        static void FitWall(PortraitFrame frame, Camera view, float size)
        {
            var art = frame.background.sprite.bounds.size;
            float visibleHeight = 2 * size;
            float scale = Mathf.Max(visibleHeight / art.y, visibleHeight * Width / Height / art.x);
            frame.background.transform.localScale = Vector3.one * scale;
            frame.background.transform.localPosition = new Vector3(0, (visibleHeight - art.y * scale) * .5f, 10);
        }

        static void DrawTrace(Transform root, LevelDefinition level, KitchenDressing art)
        {
            if (art == null || art.panel == null || level.validation?.trace == null) return;
            for (int i = 0; i < level.validation.trace.Length; i += 3)
            {
                var dot = new GameObject("trace").AddComponent<SpriteRenderer>();
                dot.transform.SetParent(root, false);
                dot.sprite = art.panel;
                dot.color = new Color(1, 1, 1, .55f);
                dot.sortingOrder = 200;
                dot.transform.position = level.validation.trace[i];
                dot.transform.localScale = Vector3.one * (.12f / art.panel.bounds.size.x);
            }
        }

    }
}
