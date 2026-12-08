using System;
using System.Collections.Generic;
using UnityEngine;

namespace OctoHook.Production
{
    public sealed class ShopManager : MonoBehaviour
    {
        [SerializeField] SaveManager save;
        [SerializeField] AdManager ads;
        [SerializeField] AnalyticsManager analytics;
        [SerializeField] CosmeticItemSO[] catalog = Array.Empty<CosmeticItemSO>();
        [SerializeField] SpriteRenderer playerRenderer;
        [SerializeField] MonoBehaviour octoPoses;
        [SerializeField] LineRenderer ropeRenderer;
        CosmeticItemSO trial;
        public CosmeticItemSO[] Catalog => catalog;
        public event Action Changed;
        public event Action<string> Message;
        /// <summary>An item became owned (purchase, milestone or ad unlock).</summary>
        public event Action<CosmeticItemSO> Acquired;
        public event Action<CosmeticItemSO> Equipped;
        void Awake()
        {
            if (save == null) save = GetComponent<SaveManager>();
            if (ads == null) ads = GetComponent<AdManager>();
            if (analytics == null) analytics = GetComponent<AnalyticsManager>();
        }
        List<string> OwnedList(CosmeticItemSO item) => item.Kind == CosmeticKind.Skin ? save.Data.UnlockedSkinIds : save.Data.UnlockedTrailIds;
        public bool IsEquipped(CosmeticItemSO item) => item != null && item.Id ==
            (item.Kind == CosmeticKind.Skin ? save.Data.SelectedSkinId : save.Data.SelectedTrailId);
        public bool IsOwned(CosmeticItemSO item) => item != null && OwnedList(item).Contains(item.Id);
        public int AdProgress(CosmeticItemSO item) => save.AdsWatched(item.Id);
        public void Acquire(CosmeticItemSO item)
        {
            if (item == null) return;
            if (IsOwned(item)) { Select(item); return; }
            if (item.Unlock == CosmeticUnlock.Coins)
            {
                if (save.Data.TotalCoins < item.CoinCost) { Message?.Invoke("Not enough droplets"); return; }
                var owned = OwnedList(item);
                save.Data.TotalCoins -= item.CoinCost;
                owned.Add(item.Id);
                if (!save.Save())
                {
                    owned.Remove(item.Id);
                    save.Data.TotalCoins += item.CoinCost;
                    Message?.Invoke("Purchase couldn't be saved");
                    return;
                }
                analytics?.LogItemUnlocked(item.Id);
                Acquired?.Invoke(item);
                Select(item);
            }
            else if (item.Unlock == CosmeticUnlock.LevelMilestone)
            {
                if (save.Data.CurrentLevelIndex < item.RequiredLevel) { Message?.Invoke("Reach level " + item.RequiredLevel); return; }
                Unlock(item);
            }
            else if (item.Unlock == CosmeticUnlock.DailyReward)
                Message?.Invoke("Claim the Day 7 reward or collect 20 skin shards");
            else ads.ShowRewarded("cosmetic_" + item.Id, () =>
            {
                int watched = save.AddAdProgress(item.Id);
                if (watched >= item.RequiredAds) Unlock(item);
                else { Changed?.Invoke(); Message?.Invoke("Ads watched: " + watched + "/" + item.RequiredAds); }
            }, () => Message?.Invoke("Ad unavailable; no progress charged"));
        }
        void Unlock(CosmeticItemSO item)
        {
            if (!IsOwned(item)) OwnedList(item).Add(item.Id);
            save.Save(); analytics?.LogItemUnlocked(item.Id); Acquired?.Invoke(item); Select(item);
        }
        public void Select(CosmeticItemSO item)
        {
            if (!IsOwned(item)) return;
            if (item.Kind == CosmeticKind.Skin) save.Data.SelectedSkinId = item.Id;
            else save.Data.SelectedTrailId = item.Id;
            save.Save(); ApplySelection(); Changed?.Invoke(); Equipped?.Invoke(item);
        }
        public void TryForOneLevel(CosmeticItemSO item)
        {
            if (item == null) return;
            ads.ShowRewarded("trial_" + item.Id, () => { trial = item; ApplySelection(); Changed?.Invoke(); Message?.Invoke("Trial ready for one level"); },
                () => Message?.Invoke("Trial ad unavailable"));
        }
        public void EndTrial() { trial = null; ApplySelection(); Changed?.Invoke(); }
        public void ApplySelection()
        {
            foreach (var item in catalog)
                if (item != null && (item.Kind == CosmeticKind.Skin && item.Id == save.Data.SelectedSkinId || item.Kind == CosmeticKind.Trail && item.Id == save.Data.SelectedTrailId)) Apply(item);
            if (trial != null) Apply(trial);
        }
        void Apply(CosmeticItemSO item)
        {
            if (item.Kind == CosmeticKind.Skin) (octoPoses as IPlayerTint)?.SetTint(item.Color);
            if (item.Kind == CosmeticKind.Skin && playerRenderer != null)
            {
                if (item.Sprite != null) playerRenderer.sprite = item.Sprite;
                playerRenderer.color = item.Color;
            }
            if (item.Kind == CosmeticKind.Trail && ropeRenderer != null) ropeRenderer.startColor = ropeRenderer.endColor = item.Color;
        }
    }
}
