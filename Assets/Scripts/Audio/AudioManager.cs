using System.Collections.Generic;
using StackTowerRush.Data;
using UnityEngine;
using UnityEngine.Audio;

namespace StackTowerRush.Audio
{
    /// <summary>
    /// Centralized audio controller managing pooled SFX playback, rate limiting, combo pitch escalation,
    /// music looping, and optional AudioMixer + gain-layer volume control.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Optional Audio Mixer")]
        [SerializeField] private AudioMixer audioMixer;
        [SerializeField] private AudioMixerGroup musicGroup;
        [SerializeField] private AudioMixerGroup sfxGroup;

        [Header("SFX Clips")]
        [SerializeField] private AudioClip tapClip;
        [SerializeField] private AudioClip blockMoveClip;
        [SerializeField] private AudioClip blockDropClip;
        [SerializeField] private AudioClip blockLandClip;
        [SerializeField] private AudioClip perfectHitClip;
        [SerializeField] private AudioClip blockSliceClip;
        [SerializeField] private AudioClip comboClip;
        [SerializeField] private AudioClip gameOverClip;
        [SerializeField] private AudioClip buttonClickClip;
        [SerializeField] private AudioClip gemCollectClip;

        [Header("Music Clips")]
        [SerializeField] private AudioClip menuMusicClip;
        [SerializeField] private AudioClip gameplayMusicClip;

        [Header("Volumes & Rate Limiting")]
        [Range(0f, 1f)] [SerializeField] private float masterSfxVolume = 0.85f;
        [Range(0f, 1f)] [SerializeField] private float masterMusicVolume = 0.42f;
        [SerializeField] private int sfxPoolSize = 8;
        [SerializeField] private float minSameClipInterval = 0.045f;

        private readonly List<AudioSource> _sfxPool = new List<AudioSource>();
        private readonly Dictionary<AudioClip, float> _lastPlayedTime = new Dictionary<AudioClip, float>();
        private AudioSource _musicSource;
        private int _poolCursor;
        private bool _soundEnabled = true;
        private bool _musicEnabled = true;

        public bool IsSoundEnabled => _soundEnabled;
        public bool IsMusicEnabled => _musicEnabled;
        public AudioSource MusicSource => _musicSource;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            InitializeSources();
            LoadFallbackClipsIfUnassigned();
            ApplyPreferencesFromSave();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void InitializeSources()
        {
            if (_musicSource == null)
            {
                var musicObj = new GameObject("MusicSource");
                musicObj.transform.SetParent(transform, false);
                _musicSource = musicObj.AddComponent<AudioSource>();
                _musicSource.loop = true;
                _musicSource.playOnAwake = false;
                _musicSource.spatialBlend = 0f;
                if (musicGroup != null) _musicSource.outputAudioMixerGroup = musicGroup;
            }

            while (_sfxPool.Count < Mathf.Max(2, sfxPoolSize))
            {
                var sfxObj = new GameObject($"SfxSource_{_sfxPool.Count}");
                sfxObj.transform.SetParent(transform, false);
                var src = sfxObj.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.loop = false;
                src.spatialBlend = 0f;
                if (sfxGroup != null) src.outputAudioMixerGroup = sfxGroup;
                _sfxPool.Add(src);
            }
        }

        private void LoadFallbackClipsIfUnassigned()
        {
            tapClip ??= Resources.Load<AudioClip>("Audio/SFX/tap");
            blockMoveClip ??= Resources.Load<AudioClip>("Audio/SFX/block_move");
            blockDropClip ??= Resources.Load<AudioClip>("Audio/SFX/block_drop");
            blockLandClip ??= Resources.Load<AudioClip>("Audio/SFX/block_land");
            perfectHitClip ??= Resources.Load<AudioClip>("Audio/SFX/perfect_hit");
            blockSliceClip ??= Resources.Load<AudioClip>("Audio/SFX/block_slice");
            comboClip ??= Resources.Load<AudioClip>("Audio/SFX/combo");
            gameOverClip ??= Resources.Load<AudioClip>("Audio/SFX/game_over");
            buttonClickClip ??= Resources.Load<AudioClip>("Audio/SFX/button_click");
            gemCollectClip ??= Resources.Load<AudioClip>("Audio/SFX/gem_collect");
            menuMusicClip ??= Resources.Load<AudioClip>("Audio/Music/menu_music");
            gameplayMusicClip ??= Resources.Load<AudioClip>("Audio/Music/gameplay_music");
        }

        public void ApplyPreferencesFromSave()
        {
            SaveData data = SaveManager.Data;
            SetSoundEnabled(data.soundEnabled);
            SetMusicEnabled(data.musicEnabled);
        }

        public void SetSoundEnabled(bool enabled)
        {
            _soundEnabled = enabled;
            if (audioMixer != null)
            {
                audioMixer.SetFloat("SFXVol", enabled ? 0f : -80f);
            }
        }

        public void SetMusicEnabled(bool enabled)
        {
            _musicEnabled = enabled;
            if (audioMixer != null)
            {
                audioMixer.SetFloat("MusicVol", enabled ? 0f : -80f);
            }

            if (_musicSource != null)
            {
                _musicSource.volume = enabled ? masterMusicVolume : 0f;
                if (enabled && _musicSource.clip != null && !_musicSource.isPlaying)
                {
                    _musicSource.Play();
                }
                else if (!enabled && _musicSource.isPlaying)
                {
                    _musicSource.Pause();
                }
            }
        }

        public void PlayMenuMusic() => PlayMusic(menuMusicClip);
        public void PlayGameplayMusic() => PlayMusic(gameplayMusicClip);

        public void PlayTap() => PlaySfx(tapClip, 0.65f, Random.Range(0.97f, 1.03f));
        public void PlayBlockMove() => PlaySfx(blockMoveClip, 0.35f, Random.Range(0.95f, 1.05f));
        public void PlayBlockDrop() => PlaySfx(blockDropClip, 0.70f, 1f);
        public void PlayBlockLand() => PlaySfx(blockLandClip, 0.80f, Random.Range(0.96f, 1.04f));
        public void PlayBlockSlice() => PlaySfx(blockSliceClip, 0.78f, Random.Range(0.95f, 1.05f));
        public void PlayGameOver() => PlaySfx(gameOverClip, 0.90f, 1f);
        public void PlayButtonClick() => PlaySfx(buttonClickClip, 0.75f, Random.Range(0.98f, 1.04f));
        public void PlayGemCollect() => PlaySfx(gemCollectClip, 0.85f, Random.Range(0.98f, 1.06f));

        public void PlayPerfectHit(int comboCount)
        {
            float pitch = 1f + Mathf.Clamp(comboCount - 1, 0, 10) * 0.055f;
            PlaySfx(perfectHitClip, 0.90f, pitch);
        }

        public void PlayCombo(int comboCount)
        {
            float pitch = 1f + Mathf.Clamp(comboCount - 2, 0, 8) * 0.045f;
            PlaySfx(comboClip, 0.85f, pitch);
        }

        public void PlayMusic(AudioClip clip)
        {
            if (_musicSource == null || clip == null) return;

            if (_musicSource.clip == clip && _musicSource.isPlaying)
            {
                _musicSource.volume = _musicEnabled ? masterMusicVolume : 0f;
                return;
            }

            _musicSource.clip = clip;
            _musicSource.volume = _musicEnabled ? masterMusicVolume : 0f;
            if (_musicEnabled)
            {
                _musicSource.Play();
            }
        }

        public void PlaySfx(AudioClip clip, float volumeScale = 1f, float pitch = 1f)
        {
            if (!_soundEnabled || clip == null || _sfxPool.Count == 0) return;

            float now = Time.unscaledTime;
            if (_lastPlayedTime.TryGetValue(clip, out float prevTime) && (now - prevTime) < minSameClipInterval)
            {
                return;
            }

            _lastPlayedTime[clip] = now;
            AudioSource source = _sfxPool[_poolCursor];
            _poolCursor = (_poolCursor + 1) % _sfxPool.Count;

            source.Stop();
            source.clip = clip;
            source.pitch = Mathf.Clamp(pitch, 0.5f, 2.0f);
            source.volume = Mathf.Clamp01(masterSfxVolume * volumeScale);
            source.Play();
        }
    }
}
