using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace OctoHook
{
    public sealed class OctoGame : MonoBehaviour
    {
        public enum Sound { Hook, Release, Bounce, Drop, Splash, Fall, Switch, Click }
        enum State { Title, Levels, Playing, Paused, Settings, Won, Lost, Loading }

        public int level;
        public OctoPlayer player;
        public OctoControl controls;
        public AudioSource effects;
        public AudioSource music;
        public AudioClip[] clips;
        public ParticleSystem droplets;
        public GameObject homePanel;
        public GameObject levelPanel;
        public GameObject hud;
        public GameObject tutorial;
        public CanvasGroup tutorialFade;
        public TMP_Text tutorialText;
        public GameObject pausePanel;
        public GameObject settingsPanel;
        public GameObject resultPanel;
        public GameObject failPanel;
        public Button[] levelButtons;
        public TMP_Text[] levelRecords;
        public Image[] levelBadges;
        public Sprite lockedBadge;
        public Sprite dropBadge;
        public TMP_Text dropCount;
        public TMP_Text resultTitle;
        public Button nextButton;
        public OctoSettingSwitch soundSwitch;
        public OctoSettingSwitch musicSwitch;
        public OctoSettingSwitch hapticsSwitch;
        public TMP_Text playLabel;
        public RectTransform reward;
        public Image[] rewardDrops;
        public PressureGate[] requiredGates = System.Array.Empty<PressureGate>();
        public Spoon[] requiredSpoons = System.Array.Empty<Spoon>();
        public ReboundPad[] requiredPads = System.Array.Empty<ReboundPad>();
        public AirCurrent[] requiredAir = System.Array.Empty<AirCurrent>();
        [SerializeField] Generation.ChapterDefinition chapter;
        public Generation.ChapterDefinition Chapter => chapter;
        public int CampaignCount => chapter != null ? chapter.Count : LevelCount;
        public static int RequestedGeneratedLevel { get; set; } = 1;
        /// <summary>Chapter picked in the menu; GeneratedLevelLoader loads it instead of its scene default.</summary>
        public static Generation.ChapterDefinition RequestedChapter { get; set; }
        /// <summary>True when GeneratedKitchen should start an endless run instead of a campaign level.</summary>
        public static bool RequestedEndless { get; set; }
        Generation.EndlessRun endlessRun;
        public Generation.EndlessRun EndlessRun => endlessRun;
        public void ConfigureEndless(Generation.EndlessRun run)
        {
            endlessRun = run;
            chapter = null;
            generatedPreview = false;
            level = 1;
        }
        /// <summary>Back to play after a checkpoint splash; the run builds the next segment right after.</summary>
        public void ResumeEndless()
        {
            if (endlessRun == null || state != State.Won) return;
            collected = 0;
            UpdateDrops();
            Time.timeScale = 1;
            state = State.Playing;
            Display();
        }
        Generation.CampaignDefinition campaign;
        public Generation.CampaignDefinition Campaign => campaign;
        /// <summary>Unlocked chapter that follows the current one, once its last level is done.</summary>
        Generation.ChapterDefinition NextChapter => campaign != null && chapter != null && level == chapter.Count ? campaign.NextAfter(chapter) : null;
        public void ConfigureChapter(Generation.ChapterDefinition value, int number)
        {
            chapter = value;
            generatedPreview = false;
            level = number;
        }
        public static readonly string[] Scenes = {
"OctoHook", "FirstSplash", "TwoRoutes", "SpoonHop", "MovingLadle",
            "OpenPassage", "KitchenPuzzle", "AirCurrent", "Precision", "KitchenDash", "KitchenFinale"
        };
        public static int LevelCount => Scenes.Length - 1;

        static AudioClip continuingTrack;
        static int continuingSample;
        const string SavePrefix = "OctoHook.";
        const string CoursePrefix = SavePrefix + "Course.";
        State state;
        State beforeSettings;
        int collected;
        bool tutorialReleased;
        public bool Playing => state == State.Playing;
        public int Collected => collected;
        public bool Won => state == State.Won;
        public bool ValidationSession { get; private set; }
        public bool Lost => state == State.Lost;
        [SerializeField] bool generatedPreview;
        public void ConfigurePreview()
        {
            generatedPreview = true;
            level = 1;
        }
        public void BeginValidation()
{
            ValidationSession = true;
            state = State.Playing;
            collected = 0;
            requiredGates = System.Array.Empty<PressureGate>();
        }
        public bool CanFinish
{
            get
            {
                foreach (var gate in requiredGates)
                    if (!gate.Open)
                        return false;
                foreach (var spoon in requiredSpoons) if (spoon.LaunchCount == 0) return false;
                foreach (var pad in requiredPads) if (pad.Bounces == 0) return false;
                foreach (var air in requiredAir) if (air.PhysicsTicks == 0) return false;
                return true;
}
        }

        void Awake()
        {
            if (ValidationSession) return;
            Time.timeScale = 1;
            state = level == 0 ? State.Title : State.Playing;
            // Chapters unlock in order: finishing chapter N's last level unlocks chapter N+1.
            if (chapter != null)
            {
                campaign = Generation.CampaignDefinition.Load();
                if (campaign != null && campaign.IndexOf(chapter) < 0) campaign = null;
                if (campaign != null && level == 0) chapter = campaign.chapters[campaign.Selected];
            }
            if (level == 0)
            {
                int unlocked = Unlocked();
                playLabel.text = PlayerPrefs.HasKey((chapter != null ? chapter.SaveKey : CoursePrefix) + "unlocked") ? "Continue" : "Play";
                for (int i = 0; i < levelButtons.Length; i++)
                {
                    int number = i + 1;
                    string record = (chapter != null ? chapter.SaveKey : CoursePrefix) + "best" + number;
bool available = number <= unlocked;
                    var card = levelButtons[i];
                    card.interactable = available;
                    card.targetGraphic.color = !available ? new Color32(233, 229, 214, 255) :
                        PlayerPrefs.HasKey(record) ? new Color32(212, 235, 219, 255) : new Color32(255, 231, 185, 255);
                    levelBadges[i].sprite = available ? dropBadge : lockedBadge;
                    levelBadges[i].color = available ? Color.white : new Color32(73, 94, 86, 255);
                    levelRecords[i].gameObject.SetActive(available);
                    levelRecords[i].text = $"{PlayerPrefs.GetInt(record, 0)} / 3";
                    card.onClick.AddListener(() =>
                    {
                        UiClick();
                        Select(number);
                    });
                }
            }
            else
                UpdateDrops();
            RefreshSettings();
            Display();
        }

        void Start()
        {
            if (ValidationSession) return;
            var clip = music.clip;
if (clip == continuingTrack && clip != null && continuingSample > 0)
                music.timeSamples = Mathf.Min(continuingSample, clip.samples - 1);
            continuingTrack = null;
            continuingSample = 0;
        }

        void Update()
        {
            if (tutorial == null || !tutorial.activeSelf)
                return;
            tutorialFade.alpha = .86f + Mathf.Sin(Time.unscaledTime * 4) * .14f;
            if (!Playing)
                return;
            if (player.Attached == null)
            {
                tutorialText.text = tutorialReleased ? "Land in the water" : "Hold to grab";
                return;
            }

            tutorialText.text = player.body.position.x >= -.30f ? "Release to fly" : "Keep holding";
        }

        void OnApplicationPause(bool paused)
        {
            if (paused && Playing)
                Pause();
        }

        public void StartUnlocked()
        {
            if (campaign != null) chapter = campaign.chapters[campaign.LatestUnlocked];
            Load(Unlocked());
        }
        public void OpenEndless()
        {
            if (state != State.Title) return;
            state = State.Loading;
            // Endless is the economy mode (shop, droplets, ads, spin) in OctoEndless.
            // The segment-based endless in GeneratedKitchen stays available for campaign work, but Home no longer opens it.
            RequestedEndless = false;
            SceneManager.LoadSceneAsync("OctoEndless");
        }
        public void Levels()
        {
            if (state != State.Title)
                return;
            state = State.Levels;
            Display();
        }

        public void CloseLevels()
        {
            if (state != State.Levels)
                return;
            state = State.Title;
            Display();
        }
        public void Home() => Load(0);
        public void Retry() => Load(level);
        public void Next()
        {
            if (state != State.Won) return;
            if (level < CampaignCount) { Load(level + 1); return; }
            var next = NextChapter;
            if (next == null) return;
            chapter = next;
            campaign.Selected = campaign.IndexOf(next);
            Load(1);
}

        void Select(int number)
        {
            if (state == State.Levels && number <= Unlocked())
                Load(number);
        }

        public void Pause()
        {
            if (!Playing)
                return;
            state = State.Paused;
            controls.Cancel();
            Time.timeScale = 0;
            Display();
        }

        public void Resume()
        {
            if (state != State.Paused)
                return;
            controls.Cancel();
            Time.timeScale = 1;
            state = State.Playing;
            Display();
        }

        public void Settings()
        {
            if (state != State.Paused && state != State.Title)
                return;
            beforeSettings = state;
            state = State.Settings;
            Display();
        }

        public void CloseSettings()
        {
            if (state != State.Settings)
                return;
            state = beforeSettings;
            Display();
        }

        public void ToggleSound() => Toggle("sound", true);
        public void ToggleMusic() => Toggle("music", true);
        public void ToggleHaptics()
        {
            OctoHaptics.SetEnabled(!OctoHaptics.Enabled);
            if (OctoHaptics.Enabled) OctoHaptics.Play(HapticCue.Selection);
            RefreshSettings();
        }

        void Toggle(string key, bool defaultOn)
        {
            PlayerPrefs.SetInt(SavePrefix + key, Setting(key, defaultOn) ? 0 : 1);
            PlayerPrefs.Save();
            RefreshSettings();
        }

        void RefreshSettings()
        {
            effects.mute = !Setting("sound", true);
            music.mute = !Setting("music", true);
            soundSwitch.Show(!effects.mute);
            musicSwitch.Show(!music.mute);
            hapticsSwitch.Show(OctoHaptics.Enabled);
        }

        static bool Setting(string key, bool defaultOn) => PlayerPrefs.GetInt(SavePrefix + key, defaultOn ? 1 : 0) != 0;
        int Unlocked() => chapter != null ? chapter.Unlocked : Mathf.Clamp(PlayerPrefs.GetInt(CoursePrefix + "unlocked", 1), 1, Scenes.Length - 1);

        public void Released()
        {
            if (!Playing)
                return;
            tutorialReleased = true;
            Cue(Sound.Release);
        }

        public void Bounce(Vector2 at)
        {
            Cue(Sound.Bounce);
            Burst(at, 8);

        }

        public void SwitchOpened(Vector2 at)
        {
            Cue(Sound.Switch);
            Burst(at, 9);

        }

        public void UiClick() => Cue(Sound.Click);

        public void Collect(Vector2 at)
        {
            if (!Playing)
                return;
            collected++;
            if (ValidationSession) return;
            UpdateDrops();
            Cue(Sound.Drop);
Burst(at, 6);
        }

        public void Win(Vector2 at)
        {
            if (!Playing)
                return;
            state = State.Won;
            if (ValidationSession) return;
            controls.Cancel();
player.body.linearVelocity = Vector2.zero;
            player.body.simulated = false;
            player.Dive(at);
            if (endlessRun != null)
            {
                // Checkpoint: splash, bank it, continue with the next segment (no result screen).
                Cue(Sound.Splash);
                Burst(at, 24);
                endlessRun.SegmentCleared(collected);
                return;
            }
            if (chapter != null)
                chapter.Complete(level, collected);
            else if (!generatedPreview)
            {
                PlayerPrefs.SetInt(CoursePrefix + "best" + level,
Mathf.Max(collected, PlayerPrefs.GetInt(CoursePrefix + "best" + level, 0)));
                PlayerPrefs.SetInt(CoursePrefix + "unlocked", Mathf.Min(Scenes.Length - 1, Mathf.Max(level + 1, Unlocked())));
                PlayerPrefs.Save();
            }
            Cue(Sound.Splash);
            Burst(at, level == LevelCount ? 40 : 24);
            if (tutorial != null)
                tutorial.SetActive(false);
            bool chapterDone = level == CampaignCount;
            resultTitle.text = generatedPreview ? "Preview complete!" : chapterDone ? (chapter != null ? chapter.title : "Kitchen") + " complete!" : "Splash!";
            nextButton.gameObject.SetActive(!generatedPreview && (!chapterDone || NextChapter != null));
StartCoroutine(ShowResult());
        }

        IEnumerator ShowResult()
        {
            yield return new WaitForSecondsRealtime(.42f);
            if (state != State.Won)
                yield break;
            Display();
            for (int i = 0; i < rewardDrops.Length; i++)
                rewardDrops[i].color = i < collected ? Color.white : new Color(.29f, .6f, .54f, .31f);
            float t = 0;
            while (t < 1 && state == State.Won)
            {
                t += Time.unscaledDeltaTime * 3.5f;
                reward.localScale = Vector3.one * Mathf.Lerp(.58f, 1f, Mathf.SmoothStep(0, 1, t));
                yield return null;
            }
        }

        public void Fall()
        {
            if (!Playing)
                return;
            state = State.Lost;
            if (ValidationSession) return;
            if (endlessRun != null) endlessRun.RunOver();
            controls.Cancel();
Time.timeScale = 0;
            Cue(Sound.Fall);
            Display();
        }

        public void Cue(Sound cue)
        {
            if (ValidationSession) return;
            switch (cue)
            {
                case Sound.Hook: OctoHaptics.Play(HapticCue.Grab); break;
                case Sound.Release: OctoHaptics.Play(HapticCue.Release); break;
                case Sound.Bounce: OctoHaptics.Play(HapticCue.Bounce); break;
                case Sound.Splash: OctoHaptics.Play(HapticCue.Success); break;
                case Sound.Fall: OctoHaptics.Play(HapticCue.Failure); break;
                case Sound.Switch:
                case Sound.Click: OctoHaptics.Play(HapticCue.Selection); break;
            }
            int index = (int)cue;
if (effects.isActiveAndEnabled && index < clips.Length && clips[index] != null)
                effects.PlayOneShot(clips[index]);
        }

        void Burst(Vector2 at, int count)
        {
            if (ValidationSession) return;
            if (!droplets.isPlaying)
droplets.Play();
            droplets.transform.position = at;
            droplets.Emit(count);
        }

        void UpdateDrops()
        {
            dropCount.text = $"{collected} / 3";
        }

        void Load(int number)
        {
            if (state == State.Loading)
                return;
            state = State.Loading;
            if (controls != null)
                controls.Cancel();
            Time.timeScale = 1;
            if (level > 0 && number > 0 && music.isPlaying)
            {
                continuingTrack = music.clip;
                continuingSample = music.timeSamples;
            }
            // Retry during an endless run starts a fresh run (new seed); Home leaves endless.
            RequestedEndless = endlessRun != null && number > 0;
            if (RequestedEndless)
            {
                SceneManager.LoadSceneAsync("GeneratedKitchen");
                return;
            }
            if (chapter != null && number > 0)
            {
                RequestedGeneratedLevel = Mathf.Clamp(number, 1, chapter.Count);
                RequestedChapter = chapter;
                SceneManager.LoadSceneAsync("GeneratedKitchen");
            }
            else SceneManager.LoadSceneAsync(generatedPreview && number > 0 ? gameObject.scene.name : Scenes[number]);
        }

        void Display()
        {
            Set(homePanel, state == State.Title);
            Set(levelPanel, state == State.Levels);
            Set(hud, state == State.Playing);
            Set(pausePanel, state == State.Paused);
            Set(settingsPanel, state == State.Settings);
            Set(resultPanel, state == State.Won);
            Set(failPanel, state == State.Lost);
            var events = EventSystem.current;
            if (events == null)
                return;

            var menu = state switch
            {
                State.Title => homePanel,
                State.Levels => levelPanel,
                State.Paused => pausePanel,
                State.Settings => settingsPanel,
                State.Won => resultPanel,
                State.Lost => failPanel,
                _ => null
            };
            var first = menu == null ? null : System.Array.Find(menu.GetComponentsInChildren<Button>(),
                button => button.interactable && button.navigation.mode != Navigation.Mode.None);
            events.SetSelectedGameObject(first == null ? null : first.gameObject);
        }

        static void Set(GameObject panel, bool visible)
        {
            if (panel != null)
                panel.SetActive(visible);
        }
    }
}
