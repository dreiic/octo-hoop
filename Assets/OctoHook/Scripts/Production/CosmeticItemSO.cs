using UnityEngine;
namespace OctoHook.Production
{
    public enum CosmeticKind { Skin, Trail }
    public enum CosmeticUnlock { Coins, LevelMilestone, RewardedAds, DailyReward }
    [CreateAssetMenu(menuName = "Octo Hook/Production/Cosmetic")]
    public sealed class CosmeticItemSO : ScriptableObject
    {
        [SerializeField] string id = "skin_default";
        [SerializeField] string displayName = "Classic";
        [SerializeField] CosmeticKind kind;
        [SerializeField] CosmeticUnlock unlock;
        [SerializeField, Min(0)] int coinCost = 200;
        [SerializeField, Min(1)] int requiredLevel = 5;
        [SerializeField, Min(1)] int requiredAds = 3;
        [SerializeField] Sprite sprite;
        [SerializeField] Color color = Color.white;
        public string Id => id;
        public string DisplayName => displayName;
        public CosmeticKind Kind => kind;
        public CosmeticUnlock Unlock => unlock;
        public int CoinCost => coinCost;
        public int RequiredLevel => requiredLevel;
        public int RequiredAds => requiredAds;
        public Sprite Sprite => sprite;
        public Color Color => color;
    }
}
