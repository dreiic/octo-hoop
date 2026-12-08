using System;
using PrimeTween;
using UnityEngine;

namespace OctoHook.Production
{
    public enum SoundCue { Latch, Release, Whoosh, Bounce, Coin, Win, Fail, UiClick }
    [Serializable] public struct SoundEntry { public SoundCue Cue; public AudioClip Clip; }
    public sealed class AudioManager : MonoBehaviour
    {
        [SerializeField] SaveManager save;
        [SerializeField] AudioSource music;
        [SerializeField] AudioClip menuMusic;
        AudioClip levelMusic, requestedMusic;
        Tween musicFade;
        float musicVolume;
        [SerializeField] SoundEntry[] sounds = Array.Empty<SoundEntry>();
        [SerializeField, Range(2, 16)] int poolSize = 8;
        [SerializeField, Range(0, 1)] float volume = .7f;
        [SerializeField] UnityEngine.Audio.AudioMixerGroup output;
        AudioSource[] pool;
        PlayerBridge player;
        int cursor;
        int dropletStreak;
        float lastDropletTime = float.NegativeInfinity;
        [Tooltip("Pickups closer together than this (seconds) climb the pitch ladder.")]
        [SerializeField, Min(.1f)] float dropletStreakWindow = .7f;
        [SerializeField, Range(0, 24)] int dropletMaxSemitones = 12;
        void Awake()
        {
            if (save == null) save = GetComponent<SaveManager>();
            if (music != null)
            {
                levelMusic = music.clip;
                musicVolume = music.volume;
            }
            pool = new AudioSource[poolSize];
            for (int i = 0; i < pool.Length; i++)
            {
                var root = new GameObject("SFX Voice " + i); root.transform.SetParent(transform, false);
                var source = root.AddComponent<AudioSource>(); source.playOnAwake = false; source.spatialBlend = 0;
                source.outputAudioMixerGroup = output; pool[i] = source;
            }
        }
        void Start()
        {
            SyncMusic();
            if (save != null) save.Changed += SyncMusic;
            if (GameManager.Instance == null) return;
            GameManager.Instance.PlayerBound += Bind;
            GameManager.Instance.StateChanged += State;
            SetMusic(GameManager.Instance.State);
            if (GameManager.Instance.Player != null) Bind(GameManager.Instance.Player);
        }
        void Bind(PlayerBridge bridge)
        {
            Unbind(); player = bridge;
            player.Latched += Latch; player.Released += Release; player.Bounced += Bounce; player.CoinCollected += Coin;
            player.ReleaseBoosted += Boost; player.Died += Died;
        }
        void Latch(Transform hook) => Play(SoundCue.Latch);
        void Release() { Play(SoundCue.Release); Play(SoundCue.Whoosh); }
        void Bounce(Vector2 point) => Play(SoundCue.Bounce);
        void Boost(float quality) => Play(SoundCue.Whoosh, 1.12f + .12f * quality);
        void Died() => Play(SoundCue.Fail);
        /// <summary>Back-to-back droplets climb a semitone each, so a clean arc sounds like a rising run.</summary>
        void Coin(int value)
        {
            float now = Time.unscaledTime;
            dropletStreak = now - lastDropletTime <= dropletStreakWindow ? Mathf.Min(dropletStreak + 1, dropletMaxSemitones) : 0;
            lastDropletTime = now;
            Play(SoundCue.Coin, Mathf.Pow(2f, dropletStreak / 12f), jitter: false);
        }
        void State(GameState state)
        {
            SetMusic(state);
        }
        void SetMusic(GameState state)
        {
            if (music == null) return;
            var clip = state == GameState.MainMenu && menuMusic != null ? menuMusic : levelMusic;
            if (clip == null || clip == requestedMusic) return;
            requestedMusic = clip;
            if (musicFade.isAlive) musicFade.Stop();
            if (!music.isPlaying || music.clip == clip)
                StartMusic();
            else
                musicFade = Tween.AudioVolume(music, 0f, .14f, Ease.OutSine, useUnscaledTime: true)
                    .OnComplete(this, target => target.StartMusic());
        }
        void StartMusic()
        {
            if (music.clip != requestedMusic || !music.isPlaying)
            {
                music.clip = requestedMusic;
                music.volume = 0;
                music.Play();
            }
            musicFade = Tween.AudioVolume(music, musicVolume, .28f, Ease.OutSine, useUnscaledTime: true);
        }
        public void Play(SoundCue cue, float pitchScale = 1, bool jitter = true)
        {
            if (save == null || !save.Data.SoundEnabled) return;
            AudioClip clip = null;
            foreach (var sound in sounds) if (sound.Cue == cue) { clip = sound.Clip; break; }
            if (clip == null) return;
            AudioSource voice = null;
            for (int i = 0; i < pool.Length; i++) if (!pool[i].isPlaying) { voice = pool[i]; break; }
            if (voice == null) { voice = pool[cursor++ % pool.Length]; voice.Stop(); }
            voice.clip = clip; voice.volume = volume; voice.pitch = (jitter ? UnityEngine.Random.Range(.92f, 1.08f) : 1f) * pitchScale; voice.Play();
        }
        void SyncMusic() { if (music != null && save != null) music.mute = !save.Data.SoundEnabled; }
        void Unbind()
        {
            if (player == null) return;
            player.Latched -= Latch; player.Released -= Release; player.Bounced -= Bounce; player.CoinCollected -= Coin;
            player.ReleaseBoosted -= Boost; player.Died -= Died;
        }
        void OnDestroy()
        {
            Unbind();
            if (musicFade.isAlive) musicFade.Stop();
            if (save != null) save.Changed -= SyncMusic;
            if (GameManager.Instance != null) { GameManager.Instance.PlayerBound -= Bind; GameManager.Instance.StateChanged -= State; }
        }
    }
}
