using System;
using UnityEngine;

namespace OctoHook.Generation
{
    /// <summary>
    /// Ordered list of chapters. Lives in a Resources folder (see <see cref="ResourceName"/>) so menus find it
    /// without scene wiring. Chapter N unlocks when chapter N-1's final level has been completed.
    /// </summary>
    [CreateAssetMenu(menuName = "Octo Hook/Generation/Campaign")]
    public sealed class CampaignDefinition : ScriptableObject
    {
        public const string ResourceName = "OctoCampaign";
        const string SelectedKey = "OctoHook.Campaign.selected";

        public ChapterDefinition[] chapters = Array.Empty<ChapterDefinition>();

        public static CampaignDefinition Load() => Resources.Load<CampaignDefinition>(ResourceName);

        public int Count => chapters.Length;
        public int IndexOf(ChapterDefinition chapter) => chapter == null ? -1 : Array.IndexOf(chapters, chapter);

        /// <summary>True when the chapter exists and every level has been baked.</summary>
        public bool IsPlayable(int index) => index >= 0 && index < chapters.Length && chapters[index] != null && chapters[index].IsPlayable;

        public bool IsUnlocked(int index) => IsPlayable(index) && (index == 0 || chapters[index - 1] != null && chapters[index - 1].IsComplete);

        /// <summary>Furthest chapter the player may play.</summary>
        public int LatestUnlocked
        {
            get
            {
                for (int i = chapters.Length - 1; i > 0; i--) if (IsUnlocked(i)) return i;
                return 0;
            }
        }

        /// <summary>Chapter shown in the level selector: the player's last choice, else the furthest unlocked one.</summary>
        public int Selected
        {
            get
            {
                int index = PlayerPrefs.GetInt(SelectedKey, -1);
                return IsUnlocked(index) ? index : LatestUnlocked;
            }
            set
            {
                if (!IsUnlocked(value)) return;
                PlayerPrefs.SetInt(SelectedKey, value);
                PlayerPrefs.Save();
            }
        }

        /// <summary>The chapter after <paramref name="chapter"/> if it is unlocked and playable, else null.</summary>
        public ChapterDefinition NextAfter(ChapterDefinition chapter)
        {
            int index = IndexOf(chapter);
            return index >= 0 && IsUnlocked(index + 1) ? chapters[index + 1] : null;
        }
    }
}
