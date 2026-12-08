using System;
using UnityEngine;

namespace OctoHook.Production
{
    public struct SpinPrize { public int Slice; public int Coins; public int Shards; public int MagnetRuns; public string Label; }
    public enum SpinPrizeKind { Droplets, Magnet, Shards }
    public sealed class RetentionSystem : MonoBehaviour
    {
        [SerializeField] SaveManager save;
        [SerializeField] AdManager ads;
        [SerializeField] string exclusiveSkinId = "skin_daily_7";
        [SerializeField] int[] dailyCoins = { 50, 75, 100, 150, 200, 250 };
        bool busy;
        /// <summary>Wheel slices clockwise from the top. Weights are relative odds.</summary>
        static readonly (SpinPrizeKind Kind, int Amount, int Weight)[] Slices =
        {
            (SpinPrizeKind.Droplets, 50, 20),
            (SpinPrizeKind.Droplets, 100, 15),
            (SpinPrizeKind.Magnet, 3, 12),
            (SpinPrizeKind.Droplets, 250, 8),
            (SpinPrizeKind.Droplets, 50, 20),
            (SpinPrizeKind.Shards, 5, 10),
            (SpinPrizeKind.Droplets, 100, 12),
            (SpinPrizeKind.Droplets, 500, 3),
        };
        public static int SliceCount => Slices.Length;
        /// <summary>Short wheel label for a slice.</summary>
        public static string SliceLabel(int slice) => Slices[slice].Kind switch
        {
            SpinPrizeKind.Magnet => "Magnet",
            SpinPrizeKind.Shards => Slices[slice].Amount + " shards",
            _ => Slices[slice].Amount.ToString()
        };
        public event Action<string> RewardClaimed;
        public event Action<SpinPrize> SpinFinished;
        public bool DailyAvailable => save.Data.LastDailyClaimTicks == 0 || DateTime.UtcNow.Date > new DateTime(save.Data.LastDailyClaimTicks, DateTimeKind.Utc).Date;
        public TimeSpan FreeSpinRemaining => TimeSpan.FromTicks(Math.Max(0L,
            save.Data.LastFreeSpinTicks + TimeSpan.TicksPerDay - DateTime.UtcNow.Ticks));
        public bool FreeSpinAvailable => FreeSpinRemaining == TimeSpan.Zero;
        public int NextDailyDay
        {
            get
            {
                if (save.Data.LastDailyClaimTicks == 0) return 1;
                var last = new DateTime(save.Data.LastDailyClaimTicks, DateTimeKind.Utc).Date;
                if ((DateTime.UtcNow.Date - last).TotalDays > 1) return 1;
                return save.Data.DailyRewardDay % 7 + 1;
            }
        }
        void Awake() { if (save == null) save = GetComponent<SaveManager>(); if (ads == null) ads = GetComponent<AdManager>(); }
        public void ClaimDaily(bool doubled)
        {
            if (busy || !DailyAvailable) return;
            if (!doubled) { GrantDaily(1); return; }
            busy = true;
            ads.ShowRewarded("daily_double", () => { busy = false; GrantDaily(2); }, () => { busy = false; RewardClaimed?.Invoke("Ad unavailable; daily reward is still claimable"); });
        }
        void GrantDaily(int multiplier)
        {
            if (!DailyAvailable) return;
            int day = NextDailyDay;
            save.Data.DailyRewardDay = day;
            save.Data.LastDailyClaimTicks = DateTime.UtcNow.Ticks;
            if (day == 7)
            {
                if (!save.Data.UnlockedSkinIds.Contains(exclusiveSkinId)) save.Data.UnlockedSkinIds.Add(exclusiveSkinId);
                save.AddCoins(multiplier == 2 ? 300 : 0);
                save.Save(); RewardClaimed?.Invoke("Exclusive daily skin unlocked" + (multiplier == 2 ? " + 300 droplets" : ""));
            }
            else
            {
                int coins = dailyCoins[Mathf.Clamp(day - 1, 0, dailyCoins.Length - 1)] * multiplier;
                save.AddCoins(coins); RewardClaimed?.Invoke("Daily reward: " + coins + " droplets");
            }
        }
        public void Spin(bool rewardedExtra)
        {
            if (busy) return;
            if (!rewardedExtra)
            {
                if (!FreeSpinAvailable) { RewardClaimed?.Invoke("Free spin returns after 24 hours"); return; }
                save.Data.LastFreeSpinTicks = DateTime.UtcNow.Ticks;
                GrantSpin(); return;
            }
            busy = true;
            ads.ShowRewarded("extra_spin", () => { busy = false; GrantSpin(); }, () => { busy = false; RewardClaimed?.Invoke("Spin ad unavailable"); });
        }
        void GrantSpin()
        {
            int total = 0;
            foreach (var slice in Slices) total += slice.Weight;
            int roll = UnityEngine.Random.Range(0, total), index = 0;
            while (roll >= Slices[index].Weight) roll -= Slices[index++].Weight;
            var won = Slices[index];
            var prize = new SpinPrize { Slice = index };
            if (won.Kind == SpinPrizeKind.Shards)
            {
                prize.Shards = won.Amount;
                save.Data.SkinShards += won.Amount;
                if (save.Data.SkinShards >= 20 && !save.Data.UnlockedSkinIds.Contains(exclusiveSkinId))
                { save.Data.UnlockedSkinIds.Add(exclusiveSkinId); save.Data.SkinShards -= 20; }
                prize.Label = won.Amount + " skin shards (" + save.Data.SkinShards + "/20 for the exclusive skin)";
            }
            else if (won.Kind == SpinPrizeKind.Magnet)
            {
                prize.MagnetRuns = won.Amount;
                save.Data.MagnetRuns += won.Amount;
                prize.Label = "2× Droplet Magnet for your next " + won.Amount + " runs";
            }
            else
            {
                prize.Coins = won.Amount;
                prize.Label = won.Amount >= 500 ? "JACKPOT: 500 droplets" : won.Amount + " droplets";
            }
            if (prize.Coins > 0) save.AddCoins(prize.Coins); else save.Save();
            SpinFinished?.Invoke(prize);
        }
    }
}
