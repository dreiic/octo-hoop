using System;
using System.Collections;
using UnityEngine;

namespace OctoHook.Production
{
    public interface IAdProvider
    {
        bool RewardedReady { get; }
        bool InterstitialReady { get; }
        void ShowRewarded(string placement, Action earned, Action closed, Action failed);
        void ShowInterstitial(string placement, Action closed, Action failed);
        void SetBannerVisible(bool visible);
        void SetConsent(bool consent);
    }
    public interface IPurchaseProvider
    {
        void PurchaseNoAds(Action<bool> verifiedResult);
        void RestorePurchases(Action<bool> verifiedEntitlement);
    }
    [DefaultExecutionOrder(-200)]
    public sealed class AdManager : MonoBehaviour
    {
        [SerializeField] SaveManager save;
        [SerializeField] AnalyticsManager analytics;
        [SerializeField] bool mockMode = true;
        [SerializeField] bool allowEditorMockPurchases = true;
        [SerializeField, Min(.2f)] float mockSeconds = 2;
        [SerializeField, Min(50)] float forcedCooldown = 50;
        [SerializeField] MonoBehaviour mediationProvider;
        [SerializeField] MonoBehaviour purchaseProvider;
        IAdProvider provider;
        IPurchaseProvider purchases;
        float lastForced;
        bool active, rewarded, earned, presentationClosed, purchasing;
        int request;
        Action success, failed;
        Coroutine operation;
        public int CurrentLevel { get; set; } = 1;
        public bool IsShowing => active;
        public bool MockMode => mockMode;
        public bool NoAds => save != null && save.Data.NoAdsPurchased && (!save.Data.NoAdsPurchaseIsMock || mockMode && Application.isEditor);
        public event Action<string, bool> MockDisplay;
        public event Action MockClosed;
        public event Action<bool> BannerChanged;
        public event Action<string> PurchaseStatus;
        void Awake()
        {
            if (save == null) save = GetComponent<SaveManager>();
            if (analytics == null) analytics = GetComponent<AnalyticsManager>();
            provider = mediationProvider as IAdProvider;
            purchases = purchaseProvider as IPurchaseProvider;
            lastForced = Time.unscaledTime;
        }
        public void SetConsent(bool consent) => provider?.SetConsent(consent);
        public void SetBannerVisible(bool visible)
        {
            visible &= !NoAds;
            provider?.SetBannerVisible(visible);
            BannerChanged?.Invoke(visible);
        }
        public void ShowRewarded(string placement, Action onSuccess, Action onFailed = null)
        {
            if (active || string.IsNullOrEmpty(placement)) { onFailed?.Invoke(); return; }
            if (!mockMode && (provider == null || !provider.RewardedReady)) { onFailed?.Invoke(); return; }
            Begin(placement, true, onSuccess, onFailed);
        }
        public void TryShowInterstitial(string placement, Action onClosed = null)
        {
            if (active || NoAds || CurrentLevel <= 3 || Time.unscaledTime - lastForced < Mathf.Max(50, forcedCooldown)
                || !mockMode && (provider == null || !provider.InterstitialReady)) { onClosed?.Invoke(); return; }
            lastForced = Time.unscaledTime;
            Begin(placement, false, onClosed, onClosed);
        }
        void Begin(string placement, bool isRewarded, Action onSuccess, Action onFailed)
        {
            active = true; rewarded = isRewarded; earned = presentationClosed = false;
            success = onSuccess; failed = onFailed;
            int id = ++request;
            PlaybackGate.Set(this, 0, true);
            if (mockMode)
            {
                MockDisplay?.Invoke(placement, isRewarded);
                operation = StartCoroutine(Mock(placement, id));
                return;
            }
            operation = StartCoroutine(Timeout(id));
            try
            {
#if UNITY_LEVELPLAY
                // Native integration boundary: a configured IAdProvider owns SDK initialization,
                // readiness, placement caps, instance callbacks and ad disposal.
                if (provider == null) { Finish(false, id, placement); return; }
#endif
                if (isRewarded) provider.ShowRewarded(placement, () => EarnReward(id, placement),
                    () => RewardedClosed(id, placement), () => Finish(false, id, placement));
                else provider.ShowInterstitial(placement, () => Finish(true, id, placement), () => Finish(false, id, placement));
            }
            catch (Exception exception) { Debug.LogWarning("Ad unavailable: " + exception.Message); Finish(false, id, placement); }
        }
        void EarnReward(int id, string placement)
        {
            if (!active || request != id) return;
            earned = true;
            if (presentationClosed) Finish(true, id, placement);
        }
        void RewardedClosed(int id, string placement)
        {
            if (!active || request != id || presentationClosed) return;
            presentationClosed = true;
            if (earned) { Finish(true, id, placement); return; }
            if (operation != null) StopCoroutine(operation);
            operation = StartCoroutine(WaitForReward(id, placement));
        }
        IEnumerator WaitForReward(int id, string placement)
        {
            yield return new WaitForSecondsRealtime(2);
            Finish(false, id, placement);
        }
        IEnumerator Mock(string placement, int id)
        {
            yield return new WaitForSecondsRealtime(mockSeconds);
            Finish(true, id, placement);
        }
        IEnumerator Timeout(int id)
        {
            yield return new WaitForSecondsRealtime(30);
            Finish(false, id, "timeout");
        }
        void Finish(bool completed, int id, string placement)
        {
            if (!active || request != id) return;
            active = false;
            if (operation != null) StopCoroutine(operation);
            operation = null;
            PlaybackGate.Release(this);
            MockClosed?.Invoke();
            Action callback = completed ? success : failed;
            success = failed = null;
            if (completed && rewarded) { lastForced = Time.unscaledTime; analytics?.LogAdWatched(placement); }
            callback?.Invoke();
        }
        public void CancelMock() { if (active && mockMode) Finish(false, request, "mock_cancelled"); }
        public void PurchaseNoAds()
        {
            if (purchasing || NoAds) return;
            purchasing = true;
            if (purchases != null) purchases.PurchaseNoAds(result => PurchaseCompleted(result, false));
            else if (Application.isEditor && allowEditorMockPurchases) PurchaseCompleted(true, true);
            else PurchaseCompleted(false, false);
        }
        public void RestorePurchases()
        {
            if (purchasing) return;
            if (purchases == null) { PurchaseStatus?.Invoke("Store provider is not connected"); return; }
            purchasing = true;
            purchases.RestorePurchases(result => PurchaseCompleted(result, false));
        }
        void PurchaseCompleted(bool verified, bool simulated)
        {
            if (!purchasing) return;
            purchasing = false;
            if (verified)
            {
                save.Data.NoAdsPurchased = true;
                save.Data.NoAdsPurchaseIsMock = simulated;
                save.Save(); SetBannerVisible(false);
            }
            PurchaseStatus?.Invoke(verified ? simulated ? "Simulated editor purchase; not a real entitlement" : "Ads removed" : "Purchase unavailable or not verified");
        }
        void OnDisable()
        {
            if (active) Finish(false, request, "disabled");
            PlaybackGate.Release(this);
            provider?.SetBannerVisible(false);
        }
    }
}
