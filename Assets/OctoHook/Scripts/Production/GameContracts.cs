using System.Collections.Generic;
using UnityEngine;
namespace OctoHook.Production
{
    public enum GameState { MainMenu, Playing, Paused, GameOver, Reviving }
    public struct LevelReward { public int Level, Coins, Distance, BestCombo; public float Seconds; }
    public interface IProductionUI
    {
        void ShowState(GameState state);
        void ShowResult(LevelReward reward);
        void ShowMessage(string message);
        void ShowConsent(bool visible);
    }
    public static class PlaybackGate
    {
        struct Request { public float Scale; public bool Mute; }
        static readonly Dictionary<object, Request> requests = new Dictionary<object, Request>();
        static float baselineScale = 1;
        static bool baselineMute;
        public static void Set(object owner, float scale, bool mute = false, float? sessionScale = null)
        {
            if (requests.Count == 0)
            {
                baselineScale = Time.timeScale;
                baselineMute = AudioListener.pause;
            }
            if (sessionScale.HasValue) baselineScale = sessionScale.Value;
            requests[owner] = new Request { Scale = Mathf.Clamp01(scale), Mute = mute };
            Apply();
        }
        public static void Release(object owner)
        {
            if (!requests.Remove(owner)) return;
            Apply();
        }
        static void Apply()
        {
            float scale = baselineScale;
            bool mute = baselineMute;
            foreach (var pair in requests) { scale = Mathf.Min(scale, pair.Value.Scale); mute |= pair.Value.Mute; }
            Time.timeScale = scale;
            AudioListener.pause = mute;
        }
    }
}
