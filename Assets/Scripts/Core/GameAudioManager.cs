using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ThungLungVanMoc.Systems
{
    /// <summary>
    /// Persistent Chapter 1 Audio Manager (BGM dual-deck smooth crossfade + pooled varied SFX).
    /// - Automatically matches BGM to the active scene (Map1A Day/Night, Map1B, Map1C, Map1D).
    /// - On Map1A_MocKhe, dynamically crossfades between BGM_Map1A_MocKhe_Day (Sang/Trua/Chieu)
    ///   and BGM_Map1A_MocKhe_Night (Toi) synced with GameTimeOfDayManager.
    /// - Uses perceptual squared gain sliders and non-repeating randomized SFX pitch/clip pools.
    /// </summary>
    [DisallowMultipleComponent]
    public class GameAudioManager : MonoBehaviour
    {
        public static GameAudioManager Instance { get; private set; }

        [Header("Library")]
        [SerializeField] private Chapter1AudioLibrary audioLibrary;

        [Header("Mix Sliders (0..1 perceptual squared curve)")]
        [Range(0f, 1f)] [SerializeField] private float masterVolume = 1.0f;
        [Range(0f, 1f)] [SerializeField] private float bgmVolume = 0.72f;
        [Range(0f, 1f)] [SerializeField] private float sfxVolume = 0.90f;

        [Header("Crossfade Timings")]
        [SerializeField] private float sceneCrossfadeSeconds = 1.35f;
        [SerializeField] private float dayNightCrossfadeSeconds = 2.20f;
        [SerializeField] private int sfxPoolSize = 8;

        private AudioSource _bgmActive;
        private AudioSource _bgmFadeOut;
        private AudioSource[] _sfxPool;
        private int _sfxPoolCursor;

        private AudioClip _currentTargetClip;
        private float _fadeTimer;
        private float _fadeDuration;
        private float _fadeOutStartVol;
        private bool _isFading;

        private string _activeSceneName;
        private bool _lastMap1ANightState;
        private float _lastFootstepTime = -10f;
        private int _lastWalkFootstepIdx = -1;
        private int _lastSprintFootstepIdx = -1;
        private int _lastEnemyHitIdx = -1;

        public Chapter1AudioLibrary Library => audioLibrary;
        public string ActiveBgmClipName => _currentTargetClip != null ? _currentTargetClip.name : "None";
        public bool IsBgmPlaying => _bgmActive != null && _bgmActive.isPlaying;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        public void SetLibrary(Chapter1AudioLibrary library)
        {
            if (library != null) audioLibrary = library;
        }

        private float EffectiveBgmGain => Mathf.Clamp01(masterVolume) * Mathf.Clamp01(masterVolume)
                                        * Mathf.Clamp01(bgmVolume) * Mathf.Clamp01(bgmVolume);

        private float EffectiveSfxGain => Mathf.Clamp01(masterVolume) * Mathf.Clamp01(masterVolume)
                                        * Mathf.Clamp01(sfxVolume) * Mathf.Clamp01(sfxVolume);

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            if (Application.isPlaying)
            {
                transform.SetParent(null, worldPositionStays: true);
                DontDestroyOnLoad(gameObject);
            }

            EnsureLibraryLoaded();
            EnsureAudioSources();
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            if (Application.isPlaying)
            {
                EnsureLibraryLoaded();
                EnsureAudioSources();
                ApplyMusicForScene(SceneManager.GetActiveScene().name, initialStart: true);
            }
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void EnsureLibraryLoaded()
        {
            if (audioLibrary == null)
            {
                audioLibrary = Resources.Load<Chapter1AudioLibrary>("Chapter1AudioLibrary");
            }
        }

        private void EnsureAudioSources()
        {
            if (_bgmActive == null)
            {
                _bgmActive = CreateDeck("BGM_Deck_A", loop: true, priority: 32);
            }
            if (_bgmFadeOut == null)
            {
                _bgmFadeOut = CreateDeck("BGM_Deck_B", loop: true, priority: 33);
            }
            if (_sfxPool == null || _sfxPool.Length == 0)
            {
                int count = Mathf.Clamp(sfxPoolSize, 4, 16);
                _sfxPool = new AudioSource[count];
                for (int i = 0; i < count; i++)
                {
                    _sfxPool[i] = CreateDeck($"SFX_Voice_{i}", loop: false, priority: 128);
                }
            }
        }

        private AudioSource CreateDeck(string childName, bool loop, int priority)
        {
            Transform existing = transform.Find(childName);
            GameObject go = existing != null ? existing.gameObject : new GameObject(childName);
            if (existing == null) go.transform.SetParent(transform, false);

            AudioSource src = go.GetComponent<AudioSource>();
            if (src == null) src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = loop;
            src.spatialBlend = 0f; // Crisp 2D RPG mix
            src.priority = priority;
            src.volume = 0f;
            return src;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            ApplyMusicForScene(scene.name, initialStart: false);
        }

        private void Update()
        {
            if (!Application.isPlaying) return;

            // Smooth crossfade between BGM decks (unscaled time so pauses never freeze music fades)
            float targetGain = EffectiveBgmGain;
            if (_isFading)
            {
                _fadeTimer += Time.unscaledDeltaTime;
                float rawT = Mathf.Clamp01(_fadeTimer / Mathf.Max(0.05f, _fadeDuration));
                float t = rawT * rawT * (3f - 2f * rawT); // Smooth Hermite curve

                if (_bgmActive != null) _bgmActive.volume = targetGain * t;
                if (_bgmFadeOut != null) _bgmFadeOut.volume = _fadeOutStartVol * (1f - t);

                if (rawT >= 1f)
                {
                    _isFading = false;
                    if (_bgmActive != null) _bgmActive.volume = targetGain;
                    if (_bgmFadeOut != null)
                    {
                        _bgmFadeOut.volume = 0f;
                        _bgmFadeOut.Stop();
                        _bgmFadeOut.clip = null;
                    }
                }
            }
            else if (_bgmActive != null && _bgmActive.isPlaying)
            {
                _bgmActive.volume = targetGain;
            }

            // On Map 1A (Moc Khe Village), dynamically sync Day vs Night BGM with GameTimeOfDayManager!
            if (string.Equals(_activeSceneName, "Map1A_MocKhe", StringComparison.OrdinalIgnoreCase) &&
                GameTimeOfDayManager.Instance != null)
            {
                bool isNight = GameTimeOfDayManager.Instance.CurrentPeriod == TimePeriod.Toi;
                if (isNight != _lastMap1ANightState)
                {
                    _lastMap1ANightState = isNight;
                    AudioClip clip = isNight ? audioLibrary?.bgmMap1ANight : audioLibrary?.bgmMap1ADay;
                    if (clip != null) CrossfadeBgmTo(clip, dayNightCrossfadeSeconds);
                }
            }
        }

        public void ApplyMusicForScene(string sceneName, bool initialStart)
        {
            _activeSceneName = sceneName ?? string.Empty;
            EnsureLibraryLoaded();
            if (audioLibrary == null) return;

            AudioClip target = ResolveBgmForScene(_activeSceneName);
            if (target == null) return;

            float fade = initialStart ? 0.55f : sceneCrossfadeSeconds;
            CrossfadeBgmTo(target, fade);
        }

        private AudioClip ResolveBgmForScene(string sceneName)
        {
            if (audioLibrary == null || string.IsNullOrEmpty(sceneName)) return null;

            if (string.Equals(sceneName, "Map1A_MocKhe", StringComparison.OrdinalIgnoreCase))
            {
                bool isNight = GameTimeOfDayManager.Instance != null &&
                               GameTimeOfDayManager.Instance.CurrentPeriod == TimePeriod.Toi;
                _lastMap1ANightState = isNight;
                return isNight && audioLibrary.bgmMap1ANight != null
                    ? audioLibrary.bgmMap1ANight
                    : audioLibrary.bgmMap1ADay;
            }
            if (string.Equals(sceneName, "Map1B_SwordGlade", StringComparison.OrdinalIgnoreCase))
                return audioLibrary.bgmMap1BSwordGlade;
            if (string.Equals(sceneName, "Map1C_TempleGate", StringComparison.OrdinalIgnoreCase))
                return audioLibrary.bgmMap1CTempleGate;
            if (string.Equals(sceneName, "Map1D_BossArena", StringComparison.OrdinalIgnoreCase))
                return audioLibrary.bgmMap1DBossArena;

            return null;
        }

        public void CrossfadeBgmTo(AudioClip nextClip, float durationSeconds)
        {
            if (nextClip == null) return;
            EnsureAudioSources();

            if (_currentTargetClip == nextClip && _bgmActive != null && _bgmActive.isPlaying)
                return;

            // Swap decks so currently audible music smoothly fades out while new track fades in
            AudioSource prevActive = _bgmActive;
            _bgmActive = _bgmFadeOut;
            _bgmFadeOut = prevActive;

            _currentTargetClip = nextClip;
            _fadeOutStartVol = _bgmFadeOut != null && _bgmFadeOut.isPlaying ? _bgmFadeOut.volume : 0f;

            _bgmActive.clip = nextClip;
            _bgmActive.loop = true;
            _bgmActive.pitch = 1f;
            _bgmActive.volume = 0f;
            _bgmActive.Play();

            _fadeDuration = Mathf.Max(0.05f, durationSeconds);
            _fadeTimer = 0f;
            _isFading = true;
        }

        public void PlayFootstep(bool isSprint)
        {
            if (audioLibrary == null) return;
            float minGap = isSprint ? 0.14f : 0.20f;
            if (Time.time - _lastFootstepTime < minGap) return;
            _lastFootstepTime = Time.time;

            AudioClip[] pool = isSprint ? audioLibrary.sfxFootstepSprint : audioLibrary.sfxFootstepWalk;
            if (pool == null || pool.Length == 0) return;

            ref int lastIdx = ref (isSprint ? ref _lastSprintFootstepIdx : ref _lastWalkFootstepIdx);
            AudioClip clip = PickNonRepeating(pool, ref lastIdx);
            PlaySfxClip(clip, isSprint ? 0.56f : 0.42f, 0.94f, 1.06f);
        }

        public void PlayDash()
        {
            if (audioLibrary == null) return;
            PlaySfxClip(audioLibrary.sfxDash, 0.78f, 0.96f, 1.04f);
        }

        public void PlaySlash(int comboStep)
        {
            if (audioLibrary == null) return;
            AudioClip clip = comboStep == 2
                ? audioLibrary.sfxSlash3Heavy
                : (comboStep == 1 ? audioLibrary.sfxSlash2 : audioLibrary.sfxSlash1);
            float vol = comboStep == 2 ? 0.95f : 0.82f;
            PlaySfxClip(clip, vol, 0.96f, 1.04f);
        }

        public void PlayCombatHit(bool isHeavyOrCrit)
        {
            if (audioLibrary == null) return;
            if (isHeavyOrCrit && audioLibrary.sfxHitHeavy != null)
            {
                PlaySfxClip(audioLibrary.sfxHitHeavy, 0.96f, 0.96f, 1.04f);
                return;
            }

            AudioClip[] normalHits = { audioLibrary.sfxHitEnemy1, audioLibrary.sfxHitEnemy2 };
            AudioClip clip = PickNonRepeating(normalHits, ref _lastEnemyHitIdx);
            PlaySfxClip(clip, 0.85f, 0.94f, 1.06f);
        }

        public void PlaySwordDraw(float volumeScale = 1.0f)
        {
            if (audioLibrary == null) return;
            PlaySfxClip(audioLibrary.sfxSwordDraw, 0.86f * Mathf.Clamp01(volumeScale), 0.98f, 1.02f);
        }

        public void PlaySwordSheathe()
        {
            if (audioLibrary == null) return;
            PlaySfxClip(audioLibrary.sfxSwordSheathe, 0.65f, 0.97f, 1.03f);
        }

        public void PlayArenHurt()
        {
            if (audioLibrary == null) return;
            PlaySfxClip(audioLibrary.sfxArenHurt, 0.90f, 0.95f, 1.05f);
        }

        public void PlayEnemyDeath(string enemyName, bool isBoss)
        {
            if (audioLibrary == null) return;
            string lower = (enemyName ?? string.Empty).ToLowerInvariant();
            AudioClip clip;
            if (lower.Contains("wolf") && audioLibrary.sfxEnemyDeathWolf != null)
                clip = audioLibrary.sfxEnemyDeathWolf;
            else if (lower.Contains("wisp") && audioLibrary.sfxEnemyDeathWisp != null)
                clip = audioLibrary.sfxEnemyDeathWisp;
            else
                clip = audioLibrary.sfxEnemyDeathDissolve;

            float minPitch = isBoss ? 0.78f : 0.94f;
            float maxPitch = isBoss ? 0.86f : 1.06f;
            PlaySfxClip(clip, isBoss ? 1.0f : 0.86f, minPitch, maxPitch);
        }

        private void PlaySfxClip(AudioClip clip, float baseVolume, float pitchMin, float pitchMax)
        {
            if (clip == null) return;
            EnsureAudioSources();
            float finalVol = Mathf.Clamp01(baseVolume * UnityEngine.Random.Range(0.94f, 1.04f)) * EffectiveSfxGain;
            if (finalVol <= 0.001f) return;

            AudioSource src = NextSfxSource();
            src.pitch = UnityEngine.Random.Range(pitchMin, pitchMax);
            src.volume = finalVol;
            src.PlayOneShot(clip, 1f);
        }

        private AudioSource NextSfxSource()
        {
            for (int i = 0; i < _sfxPool.Length; i++)
            {
                int idx = (_sfxPoolCursor + i) % _sfxPool.Length;
                if (!_sfxPool[idx].isPlaying)
                {
                    _sfxPoolCursor = (idx + 1) % _sfxPool.Length;
                    return _sfxPool[idx];
                }
            }
            AudioSource fallback = _sfxPool[_sfxPoolCursor];
            _sfxPoolCursor = (_sfxPoolCursor + 1) % _sfxPool.Length;
            return fallback;
        }

        private static AudioClip PickNonRepeating(AudioClip[] clips, ref int lastIdx)
        {
            if (clips == null || clips.Length == 0) return null;
            if (clips.Length == 1) { lastIdx = 0; return clips[0]; }

            int idx = UnityEngine.Random.Range(0, clips.Length);
            if (idx == lastIdx) idx = (idx + 1) % clips.Length;
            lastIdx = idx;
            return clips[idx];
        }
    }
}
