using UnityEngine;

namespace OctoHook.Generation
{
    [CreateAssetMenu(menuName = "Octo Hook/Generation/Chapter")]
    public sealed class ChapterDefinition : ScriptableObject
    {
        public string chapterId = "kitchen-v1";
        public string title = "Kitchen";
        public int generationSeed = 1931;
        [Tooltip("1-based position in the campaign. Drives the difficulty curve and which mechanics are already known.")]
        public int chapterNumber = 1;
        public LevelObjectCatalog catalog;
public OctoPhysicsProfile physics;
        public LevelDefinition[] levels = System.Array.Empty<LevelDefinition>();
        public LevelPattern[] patterns = System.Array.Empty<LevelPattern>();
        public int Count => levels.Length;
        public string SaveKey => "OctoHook.Generated." + chapterId + ".";
        public int Unlocked => Mathf.Clamp(PlayerPrefs.GetInt(SaveKey + "unlocked", 1), 1, Mathf.Max(1, Count));
        public int Best(int number) => PlayerPrefs.GetInt(SaveKey + "best" + number, 0);
        /// <summary>The final level has been completed at least once.</summary>
        public bool IsComplete => Count > 0 && PlayerPrefs.HasKey(SaveKey + "best" + Count);
        /// <summary>Every level is baked, so the chapter can be loaded.</summary>
        public bool IsPlayable
        {
            get
            {
                if (levels == null || levels.Length == 0) return false;
                foreach (var level in levels) if (level == null) return false;
                return true;
            }
        }
        public void Complete(int number, int drops)
        {
            PlayerPrefs.SetInt(SaveKey + "best" + number, Mathf.Max(Best(number), drops));
            PlayerPrefs.SetInt(SaveKey + "unlocked", Mathf.Min(Count, Mathf.Max(Unlocked, number + 1)));
            PlayerPrefs.Save();
        }
    }
}
