using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OctoHook.Production
{
    [DefaultExecutionOrder(-100)]
    public sealed class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }
        [SerializeField] bool persistAcrossScenes = true;
        [SerializeField] SaveManager save;
        [SerializeField] LevelGenerator generator;
        [SerializeField] PlayerBridge player;
        [SerializeField] ComboManager combo;
        [SerializeField] AdManager ads;
        [SerializeField] AnalyticsManager analytics;
        [SerializeField] ShopManager shop;
        [SerializeField] MonoBehaviour uiComponent;
        [Header("Death beat")]
        [Tooltip("Full freeze on impact (seconds, real time).")]
        [SerializeField, Range(0f, .15f)] float deathHitStop = .065f;
        [Tooltip("Slow-motion ink splash before the Game Over panel (seconds, real time).")]
        [SerializeField, Range(0f, 1.5f)] float deathLinger = .55f;
        [SerializeField, Range(.05f, 1f)] float deathTimeScale = .3f;
        [Header("Revive grace")]
        [SerializeField, Range(.5f, 4f)] float reviveSlowSeconds = 2f;
        [SerializeField, Range(.1f, 1f)] float reviveTimeScale = .4f;
        [Header("Droplet Magnet")]
        [SerializeField, Min(0)] float magnetRadius = 2.6f;
        [SerializeField, Min(1)] int magnetMultiplier = 2;
        IProductionUI ui;
        readonly object deathClock = new object();
        bool revived, rewardClaimed, revivePending, dying;
        int roundCoins, bankedCoins;
        float farthest;
        float elapsed;
        float previousFixedDelta;
        int previousFrameRate;
        bool ownsClock, leaving;
        readonly Collider2D[] reviveHits = new Collider2D[16];
        public GameState State { get; private set; } = GameState.MainMenu;
        public int CurrentLevel { get; private set; } = 1;
        public int Distance => Mathf.FloorToInt(farthest);
        public bool Fever => generator != null && generator.InFever;
        public bool BonusClaimed => rewardClaimed;
        public int RoundCoins => roundCoins;
        /// <summary>Six-character code of this run's layout seed (same code = same course).</summary>
        public string RunCode => SeedCode.Encode(generator.RunSeed);
        /// <summary>True while a Droplet Magnet consumable is boosting this run.</summary>
        public bool MagnetActive { get; private set; }
        public int TotalCoins => save.Data.TotalCoins;
        public bool CanRevive => State == GameState.GameOver && !revived && !revivePending && !rewardClaimed;
        public PlayerBridge Player => player;
        public SaveManager Saves => save;
        public AdManager Ads => ads;
        public ComboManager Combos => combo;
        public ShopManager Shop => shop;
        public LevelReward Result { get; private set; }
        public float Progress => generator.SectionProgress(farthest);
        public event Action<GameState> StateChanged;
        public event Action HudChanged;
        public event Action<PlayerBridge> PlayerBound;
        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            if (persistAcrossScenes) DontDestroyOnLoad(gameObject);
            previousFrameRate = Application.targetFrameRate; previousFixedDelta = Time.fixedDeltaTime; ownsClock = true;
            Application.targetFrameRate = 60; Time.fixedDeltaTime = .01667f;
            if (save == null) save = GetComponent<SaveManager>();
            if (combo == null) combo = GetComponent<ComboManager>();
            if (ads == null) ads = GetComponent<AdManager>();
            if (analytics == null) analytics = GetComponent<AnalyticsManager>();
            if (shop == null) shop = GetComponent<ShopManager>();
            ui = uiComponent as IProductionUI;
        }
        void Start()
        {
            if (save == null || generator == null || combo == null || ads == null || analytics == null || shop == null)
                throw new InvalidOperationException("Wire all production services on GameManager.");
            CurrentLevel = 1;
            save.Data.HapticsEnabled = OctoHaptics.Enabled;
            var initialPlayer = player; player = null;
            if (initialPlayer != null) BindPlayer(initialPlayer);
            SetState(GameState.MainMenu);
            ui?.ShowConsent(!save.Data.ConsentDecisionRecorded);
            ads.SetConsent(save.Data.GdprConsentGiven);
        }
        public void BindPlayer(PlayerBridge bridge)
        {
            if (player != null) Unsubscribe(player);
            player = bridge;
            if (bridge == null) return;
            bridge.Latched += OnLatch; bridge.Grounded += OnGround;
            bridge.CoinCollected += OnCoin; bridge.Died += OnDeath;
            bridge.SetInputAllowed(State == GameState.Playing || State == GameState.Reviving);
            PlayerBound?.Invoke(bridge);
        }
        void Unsubscribe(PlayerBridge bridge)
        {
            bridge.Latched -= OnLatch; bridge.Grounded -= OnGround;
            bridge.CoinCollected -= OnCoin; bridge.Died -= OnDeath;
        }
        public void StartGame()
        {
            if (State == GameState.MainMenu && !ads.IsShowing) BeginRun();
        }

        void BeginRun()
        {
            if (player == null) return;
            CurrentLevel = 1;
            roundCoins = bankedCoins = 0;
            elapsed = farthest = 0;
            revived = rewardClaimed = revivePending = dying = false;
            Result = default;
            StopAllCoroutines();
            PlaybackGate.Release(deathClock);
            generator.BeginStream();
            player.ResetAttempt(generator.StartPoint);
            combo.ResetAttempt();
            shop.ApplySelection();
            ads.CurrentLevel = CurrentLevel;
            ConsumeMagnet();
            SetState(GameState.Playing);
            analytics.LogLevelStart(CurrentLevel);
            HudChanged?.Invoke();
            if (MagnetActive) ui?.ShowMessage($"Droplet Magnet on · ×{magnetMultiplier} droplets ({save.Data.MagnetRuns} left)");
        }

        void ConsumeMagnet()
        {
            MagnetActive = save.Data.MagnetRuns > 0;
            if (MagnetActive) { save.Data.MagnetRuns--; save.Save(); }
            CoinPickup2D.MagnetTarget = MagnetActive ? player.Body : null;
            CoinPickup2D.MagnetRadius = magnetRadius;
        }

        void Update()
        {
            if (dying || State != GameState.Playing && State != GameState.Reviving) return;
            elapsed += Time.deltaTime;
            Vector2 position = player.Body.position;
            if (generator.IsOutsideStream(position))
            {
                player.NotifyDeath();
                return;
            }

            farthest = Mathf.Max(farthest, position.x);
            int tier = generator.AdvanceStream(farthest);
            if (tier == CurrentLevel) return;
            analytics.LogLevelComplete(CurrentLevel, roundCoins, combo.Best, elapsed);
            save.Data.TotalLevelsBeaten += tier - CurrentLevel;
            CurrentLevel = tier;
            ads.CurrentLevel = tier;
            analytics.LogLevelStart(tier);
            Bank();
            ui?.ShowMessage(Fever ? "Fever section!" : $"Section {tier}");
            OctoHaptics.Play(HapticCue.Success);
            HudChanged?.Invoke();
        }

        void OnLatch(Transform hook) { combo.Latch(hook); HudChanged?.Invoke(); }
        void OnGround() { combo.Ground(); HudChanged?.Invoke(); }
        void OnCoin(int value)
        {
            roundCoins += combo.BonusValue(value) * (MagnetActive ? magnetMultiplier : 1);
            HudChanged?.Invoke();
        }

        void Bank()
        {
            save.Data.CurrentLevelIndex = Mathf.Max(save.Data.CurrentLevelIndex, CurrentLevel);
            save.Data.BestEndlessDistance = Mathf.Max(save.Data.BestEndlessDistance, Distance);
            save.Data.BestCombo = Mathf.Max(save.Data.BestCombo, combo.Best);
            int remaining = roundCoins - bankedCoins;
            if (remaining > 0) save.AddCoins(remaining);
            else save.Save();
            bankedCoins = roundCoins;
        }

        void OnDeath()
        {
            if (dying || State != GameState.Playing && State != GameState.Reviving) return;
            dying = true;
            // Input off at once (drops the hook); juice listeners already reacted to Died.
            player.SetInputAllowed(false);
            OctoHaptics.Play(HapticCue.Failure);
            StartCoroutine(DeathBeat());
        }

        /// <summary>Hit-stop, a short slow-motion ink splash, then the Game Over panel.</summary>
        IEnumerator DeathBeat()
        {
            if (deathHitStop > 0)
            {
                PlaybackGate.Set(deathClock, 0);
                yield return new WaitForSecondsRealtime(deathHitStop);
            }
            PlaybackGate.Set(deathClock, deathTimeScale);
            if (deathLinger > 0) yield return new WaitForSecondsRealtime(deathLinger);
            PlaybackGate.Release(deathClock);
            dying = false;
            if (State == GameState.Playing || State == GameState.Reviving) EndRun();
        }

        void EndRun()
        {
            Bank();
            Result = new LevelReward { Level = CurrentLevel, Coins = roundCoins, Distance = Distance,
                BestCombo = combo.Best, Seconds = elapsed };
            SetState(GameState.GameOver);
            ui?.ShowResult(Result);
            analytics.LogLevelFail(CurrentLevel, elapsed);
        }

        public void ClaimMultiplier(int multiplier)
        {
            if (State != GameState.GameOver || rewardClaimed || revivePending || Result.Coins <= 0) return;
            multiplier = multiplier >= 5 ? 5 : multiplier >= 3 ? 3 : 2;
            rewardClaimed = true;
            ads.ShowRewarded("level_multiplier", () =>
            {
                save.AddCoins((int)Math.Min(int.MaxValue, (long)Result.Coins * (multiplier - 1)));
                ui?.ShowMessage($"Claimed ×{multiplier}");
                HudChanged?.Invoke();
            }, () => { rewardClaimed = false; ui?.ShowMessage("Ad unavailable. Your droplets are saved."); });
        }

        public void Retry()
        {
            if (ads.IsShowing || (State != GameState.GameOver && State != GameState.Paused)) return;
            Bank();
            shop.EndTrial();
            BeginRun();
        }
        public void LeaveToCampaign()
        {
            if (leaving || State != GameState.MainMenu || ads.IsShowing) return;
            leaving = true;
            save.Save();
            SceneManager.LoadSceneAsync("OctoHook");
            Destroy(gameObject);
        }
        public void Home()
        {
            if (ads.IsShowing) return;
            if (State != GameState.MainMenu) Bank();
            shop.EndTrial();
            SetState(GameState.MainMenu);
        }
        public void Pause() { if (!dying && (State == GameState.Playing || State == GameState.Reviving)) SetState(GameState.Paused); }
        public void Resume() { if (State == GameState.Paused) SetState(GameState.Playing); }
        public void RequestRevive()
        {
            if (!CanRevive) return;
            revivePending = true;
            ads.ShowRewarded("death_revive", () => { revivePending = false; StartCoroutine(Revive()); },
                () => { revivePending = false; ui?.ShowMessage("Revive ad unavailable; retry remains free."); });
        }
        IEnumerator Revive()
        {
            if (State != GameState.GameOver || revived) yield break;
            revived = true;
            foreach (var fragile in FindObjectsByType<CrumblingHook2D>(FindObjectsSortMode.None)) fragile.Restore();
            Vector2 anchor = player.LastHook != null ? (Vector2)player.LastHook.position :
                generator.RecoveryAnchor(player.LastHookPoint == generator.StartPoint ? player.Body.position : player.LastHookPoint);
            Vector2 position = anchor + Vector2.left * 1.4f - Vector2.up * 2f;
            var filter = new ContactFilter2D { useTriggers = true };
            for (int i = 0; i < 12; i++)
            {
                Vector2 candidate = anchor + Vector2.up * (1 + i * .4f);
                int count = Physics2D.OverlapCircle(candidate, .5f, filter, reviveHits);
                bool clear = true;
                for (int j = 0; j < count; j++)
                {
                    var hit = reviveHits[j];
                    if (hit.attachedRigidbody == player.Body) continue;
                    if (!hit.isTrigger || hit.GetComponent<DeathZone2D>() != null)
                    {
                        clear = false;
                        break;
                    }
                }
                if (clear) { position = candidate; break; }
            }
            player.Revive(position); combo.Ground();
            SetState(GameState.Reviving);
            yield return new WaitForSecondsRealtime(reviveSlowSeconds);
            if (State == GameState.Reviving) SetState(GameState.Playing);
        }
        void SetState(GameState state)
        {
            State = state;
            bool playing = state == GameState.Playing || state == GameState.Reviving;
            PlaybackGate.Set(this, state == GameState.Reviving ? reviveTimeScale : playing ? 1 : 0, sessionScale: 1f);
            if (player != null) player.SetInputAllowed(playing);
            ads?.SetBannerVisible(true); ui?.ShowState(state); StateChanged?.Invoke(state);
        }
        public void Consent(bool granted) { analytics.RecordConsent(granted); ads.SetConsent(granted); ui?.ShowConsent(false); }
        public void ToggleSound() { save.Data.SoundEnabled = !save.Data.SoundEnabled; save.Save(); }
        public void ToggleHaptics()
        {
            OctoHaptics.SetEnabled(!OctoHaptics.Enabled);
            save.Data.HapticsEnabled = OctoHaptics.Enabled;
            if (OctoHaptics.Enabled) OctoHaptics.Play(HapticCue.Selection);
            save.Save();
        }
        void OnApplicationPause(bool paused)
        {
            if (!paused) return;
            if (save != null && State != GameState.MainMenu) Bank();
            Pause();
        }
        void OnApplicationQuit()
        {
            if (save != null && State != GameState.MainMenu) Bank();
        }
        void OnDestroy()
        {
            if (player != null) Unsubscribe(player);
            PlaybackGate.Release(this);
            PlaybackGate.Release(deathClock);
            if (player != null && CoinPickup2D.MagnetTarget == player.Body) CoinPickup2D.MagnetTarget = null;
            if (Instance == this) Instance = null;
            if (ownsClock) { Time.fixedDeltaTime = previousFixedDelta; Application.targetFrameRate = previousFrameRate; }
        }
    }
}
