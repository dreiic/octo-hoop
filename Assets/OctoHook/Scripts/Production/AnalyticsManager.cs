using System;
using UnityEngine;

namespace OctoHook.Production
{
    [Serializable] public struct AnalyticsEvent
    {
        public string Name;
        public string Placement;
        public int Level;
        public int Coins;
        public int Combo;
        public float Duration;
        public long UtcTicks;
    }
    public sealed class AnalyticsManager : MonoBehaviour
    {
        [SerializeField] SaveManager save;
        [SerializeField] bool logToConsole = true;
        public event Action<AnalyticsEvent> Tracked;
        void Awake() { if (save == null) save = GetComponent<SaveManager>(); }
        public void RecordConsent(bool granted)
        {
            save.Data.GdprConsentGiven = granted;
            save.Data.ConsentDecisionRecorded = true;
            save.Save();
        }
        void Track(AnalyticsEvent value)
        {
            if (save == null || !save.Data.GdprConsentGiven) return;
            value.UtcTicks = DateTime.UtcNow.Ticks;
            if (logToConsole) Debug.Log("Analytics " + JsonUtility.ToJson(value));
            Tracked?.Invoke(value);
        }
        public void LogLevelStart(int level) => Track(new AnalyticsEvent { Name = "level_start", Level = level });
        public void LogLevelComplete(int level, int coins, int combo, float time) => Track(new AnalyticsEvent { Name = "level_complete", Level = level, Coins = coins, Combo = combo, Duration = time });
        public void LogLevelFail(int level, float time) => Track(new AnalyticsEvent { Name = "level_fail", Level = level, Duration = time });
        public void LogAdWatched(string placement) => Track(new AnalyticsEvent { Name = "ad_watched", Placement = placement });
        public void LogItemUnlocked(string id) => Track(new AnalyticsEvent { Name = "item_unlocked", Placement = id });
    }
}
