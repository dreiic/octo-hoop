using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace OctoHook.Production
{
    [Serializable] public sealed class AdUnlockProgress { public string Id; public int Watched; }
    [Serializable]
    public sealed class PlayerSaveData
    {
        public int SchemaVersion = 1;
        public int CurrentLevelIndex = 1;
        public int TotalCoins;
        public int BestCombo;
        public int BestEndlessDistance;
        public int TotalLevelsBeaten;
        public List<string> UnlockedSkinIds = new List<string> { "skin_default" };
        public List<string> UnlockedTrailIds = new List<string> { "trail_default" };
        public string SelectedSkinId = "skin_default";
        public string SelectedTrailId = "trail_default";
        public List<AdUnlockProgress> SkinAdProgress = new List<AdUnlockProgress>();
        public int DailyRewardDay;
        public long LastDailyClaimTicks;
        public long LastFreeSpinTicks;
        public int SkinShards;
        /// <summary>Runs left on a Droplet Magnet consumable (2× droplets + pull).</summary>
        public int MagnetRuns;
        public bool NoAdsPurchased;
        public bool NoAdsPurchaseIsMock;
        public bool SoundEnabled = true;
public bool HapticsEnabled = true;
        public bool GdprConsentGiven;
        public bool ConsentDecisionRecorded;
    }
    [DefaultExecutionOrder(-300)]
    public sealed class SaveManager : MonoBehaviour
    {
        public PlayerSaveData Data { get; private set; }
        public event Action Changed;
        [SerializeField] string fileName = "save.json";
        public string SavePath => Path.Combine(Application.persistentDataPath, fileName);
        public void ConfigureStorage(string name)
        {
            if (string.IsNullOrEmpty(name) || Path.GetFileName(name) != name) throw new ArgumentException("Storage name must be a filename.");
            fileName = name;
        }
        void Awake() => Load();
public void Load()
        {
            Data = Read(SavePath) ?? Read(SavePath + ".bak") ?? new PlayerSaveData();
            Normalize();
        }
        PlayerSaveData Read(string path)
        {
            if (!File.Exists(path)) return null;
            try
            {
                var data = JsonUtility.FromJson<PlayerSaveData>(File.ReadAllText(path));
                if (data == null || data.SchemaVersion != 1) return null;
                return data;
            }
            catch (Exception exception) { Debug.LogWarning("Save fallback: " + exception.Message); return null; }
        }
        void Normalize()
        {
            Data.CurrentLevelIndex = Mathf.Max(1, Data.CurrentLevelIndex);
            Data.TotalCoins = Mathf.Max(0, Data.TotalCoins);
            Data.DailyRewardDay = Mathf.Clamp(Data.DailyRewardDay, 0, 7);
            Data.MagnetRuns = Mathf.Clamp(Data.MagnetRuns, 0, 99);
            Data.SkinShards = Mathf.Max(0, Data.SkinShards);
            if (Data.LastDailyClaimTicks < 0 || Data.LastDailyClaimTicks > DateTime.MaxValue.Ticks)
                Data.LastDailyClaimTicks = 0;
            if (Data.LastFreeSpinTicks < 0 || Data.LastFreeSpinTicks > DateTime.MaxValue.Ticks)
                Data.LastFreeSpinTicks = 0;
            Data.UnlockedSkinIds = Data.UnlockedSkinIds ?? new List<string>();
            Data.UnlockedTrailIds = Data.UnlockedTrailIds ?? new List<string>();
            Data.SkinAdProgress = Data.SkinAdProgress ?? new List<AdUnlockProgress>();
            if (!Data.UnlockedSkinIds.Contains("skin_default")) Data.UnlockedSkinIds.Add("skin_default");
            if (!Data.UnlockedTrailIds.Contains("trail_default")) Data.UnlockedTrailIds.Add("trail_default");
            if (!Data.UnlockedSkinIds.Contains(Data.SelectedSkinId)) Data.SelectedSkinId = "skin_default";
            if (!Data.UnlockedTrailIds.Contains(Data.SelectedTrailId)) Data.SelectedTrailId = "trail_default";
        }
        public bool Save()
        {
            try
            {
                Normalize();
                Directory.CreateDirectory(Application.persistentDataPath);
                string temporary = SavePath + ".tmp";
                File.WriteAllText(temporary, JsonUtility.ToJson(Data, true));
                if (File.Exists(SavePath))
                {
                    bool hasValidPrimary = Read(SavePath) != null;
                    try { File.Replace(temporary, SavePath, hasValidPrimary ? SavePath + ".bak" : null); }
                    catch (PlatformNotSupportedException)
                    {
                        if (hasValidPrimary) File.Copy(SavePath, SavePath + ".bak", true);
                        File.Copy(temporary, SavePath, true);
                        File.Delete(temporary);
                    }
                }
                else File.Move(temporary, SavePath);
                Changed?.Invoke();
                return true;
            }
            catch (Exception exception) { Debug.LogError("Unable to persist save: " + exception.Message); return false; }
        }
        public void AddCoins(int amount)
        {
            if (amount <= 0) return;
            Data.TotalCoins = (int)Math.Min(int.MaxValue, (long)Data.TotalCoins + amount);
            Save();
        }
        public bool SpendCoins(int amount)
        {
            if (amount < 0 || Data.TotalCoins < amount) return false;
            int before = Data.TotalCoins;
            Data.TotalCoins -= amount;
            if (Save()) return true;
            Data.TotalCoins = before;
            return false;
}
        public int AdsWatched(string id)
        {
            var progress = Data.SkinAdProgress.Find(p => p != null && p.Id == id);
            return progress != null ? progress.Watched : 0;
        }
        public int AddAdProgress(string id)
        {
            var progress = Data.SkinAdProgress.Find(p => p != null && p.Id == id);
            if (progress == null) { progress = new AdUnlockProgress { Id = id }; Data.SkinAdProgress.Add(progress); }
            progress.Watched++; Save(); return progress.Watched;
        }
        void OnApplicationPause(bool paused) { if (paused) Save(); }
        void OnApplicationQuit() => Save();
    }
}
