using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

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
        private bool _isMuted;

        private AudioClip _uiHoverClip;
        private AudioClip _uiClickClip;
        private AudioClip _uiBackClip;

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
        private int _lastGrassFootstepIdx = -1;
        private int _lastStoneFootstepIdx = -1;
        private int _lastWoodFootstepIdx = -1;
        private int _lastEnemyHitIdx = -1;

        // Cached per-scene walkable surface zones (zero allocations during gameplay!)
        private Tilemap _plazaStoneTilemap;
        private readonly List<Rect> _woodZones = new List<Rect>(8);
        private readonly List<Rect> _stoneZones = new List<Rect>(12);
        private bool _defaultStoneScene;

        public Chapter1AudioLibrary Library => audioLibrary;
        public string ActiveBgmClipName => _currentTargetClip != null ? _currentTargetClip.name : "None";
        public bool IsBgmPlaying => _bgmActive != null && _bgmActive.isPlaying;
        public FootstepSurface LastFootstepSurface { get; private set; } = FootstepSurface.Grass;
        public string LastPlayedSfxName { get; private set; } = "None";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        public void SetLibrary(Chapter1AudioLibrary library)
        {
            if (library != null) audioLibrary = library;
        }

        public float MasterVolume => masterVolume;
        public float BgmVolume => bgmVolume;
        public float SfxVolume => sfxVolume;
        public bool IsMuted => _isMuted;

        public void ApplySettingsMix(float master, float bgm, float sfx, bool muted)
        {
            masterVolume = Mathf.Clamp01(master);
            bgmVolume = Mathf.Clamp01(bgm);
            sfxVolume = Mathf.Clamp01(sfx);
            _isMuted = muted;
            if (!_isFading && _bgmActive != null && _bgmActive.isPlaying)
            {
                _bgmActive.volume = EffectiveBgmGain;
            }
        }

        private float EffectiveBgmGain => _isMuted ? 0f : Mathf.Clamp01(masterVolume) * Mathf.Clamp01(masterVolume)
                                        * Mathf.Clamp01(bgmVolume) * Mathf.Clamp01(bgmVolume);

        private float EffectiveSfxGain => _isMuted ? 0f : Mathf.Clamp01(masterVolume) * Mathf.Clamp01(masterVolume)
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
            GameSettingsManager.EnsureInitialized();
            ApplySettingsMix(GameSettingsManager.MasterVolume, GameSettingsManager.BgmVolume,
                GameSettingsManager.SfxVolume, GameSettingsManager.MasterMuted);
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            if (Application.isPlaying)
            {
                EnsureLibraryLoaded();
                EnsureAudioSources();
                string activeScene = SceneManager.GetActiveScene().name;
                CacheSceneFootstepSurfaces(activeScene);
                ApplyMusicForScene(activeScene, initialStart: true);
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
            CacheSceneFootstepSurfaces(scene.name);
            ApplyMusicForScene(scene.name, initialStart: false);
        }

        /// <summary>
        /// Scans current scene once on load to cache exact Wood (bridges/piers/wood stairs) and
        /// Stone (cobble plazas, stone bridges/stairs, shrine dais, temple courtyard, boss arena) footprints.
        /// </summary>
        public void CacheSceneFootstepSurfaces(string sceneName)
        {
            _plazaStoneTilemap = null;
            _woodZones.Clear();
            _stoneZones.Clear();
            _defaultStoneScene = string.Equals(sceneName, "Map1D_BossArena", StringComparison.OrdinalIgnoreCase);

            GameObject plazaObj = GameObject.Find("Tilemap_Plaza");
            if (plazaObj != null)
            {
                _plazaStoneTilemap = plazaObj.GetComponent<Tilemap>();
            }

            SpriteRenderer[] srs = FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < srs.Length; i++)
            {
                SpriteRenderer sr = srs[i];
                if (sr == null || sr.sprite == null) continue;
                string goLower = sr.gameObject.name.ToLowerInvariant();
                string spLower = sr.sprite.name.ToLowerInvariant();
                if (goLower.StartsWith("_castshadow", StringComparison.Ordinal)) continue;

                // Wood decks: wooden bridges, lakeside wooden pier, wooden stairs
                if (goLower.Contains("pier_spiritlake") || spLower.Contains("wood_pier"))
                {
                    // Tightly match walkable wooden plank deck (excluding underwater pilings below & posts above)
                    Bounds b = sr.bounds;
                    _woodZones.Add(Rect.MinMaxRect(b.min.x + 0.16f, b.min.y + 0.50f, b.max.x - 0.10f, b.max.y - 0.60f));
                    continue;
                }
                if (spLower.Contains("bridge_wood") || spLower.Contains("stair_wood") ||
                    goLower.Contains("bridge_wood") || goLower.Contains("stair_wood"))
                {
                    Bounds b = sr.bounds;
                    _woodZones.Add(Rect.MinMaxRect(b.min.x + 0.08f, b.min.y + 0.06f, b.max.x - 0.08f, b.max.y - 0.06f));
                    continue;
                }

                // Stone decks: stone bridges, stone stairs, Map 1B octagonal shrine dais, Map 1C temple courtyard & teleport dais
                if (spLower.Contains("bridge_stone") || spLower.Contains("stair_stone") ||
                    goLower.Contains("bridge_stone") || goLower.Contains("stair_stone") ||
                    spLower.Contains("shrine_dais") || goLower.Contains("shrine_dais") ||
                    goLower.Contains("courtyard_plaza") || spLower.Contains("courtyard_plaza") ||
                    spLower.Contains("teleport_dais") || spLower.Contains("dais_1c_teleport"))
                {
                    Bounds b = sr.bounds;
                    float inset = spLower.Contains("shrine_dais") ? 0.30f : 0.10f;
                    _stoneZones.Add(Rect.MinMaxRect(b.min.x + inset, b.min.y + inset, b.max.x - inset, b.max.y - inset));
                }
            }
        }

        public FootstepSurface ResolveFootstepSurface(Vector2 worldPos)
        {
            // 1. Wood bridges, wooden pier, wood stairs sit above ground/water -> highest priority
            for (int i = 0; i < _woodZones.Count; i++)
            {
                if (_woodZones[i].Contains(worldPos))
                    return FootstepSurface.Wood;
            }

            // 2. Cobble Plaza Tilemap (Central Plaza + East Market Plaza on Map 1A)
            if (_plazaStoneTilemap != null)
            {
                Vector3Int cell = _plazaStoneTilemap.WorldToCell(new Vector3(worldPos.x, worldPos.y, 0f));
                if (_plazaStoneTilemap.HasTile(cell))
                    return FootstepSurface.Stone;
            }

            // 3. Stone bridges, stone stairs, shrine dais, temple courtyard
            for (int i = 0; i < _stoneZones.Count; i++)
            {
                if (_stoneZones[i].Contains(worldPos))
                    return FootstepSurface.Stone;
            }

            // 4. Full-stone maps (Map 1D floating temple arena) vs grassy outdoor maps
            return _defaultStoneScene ? FootstepSurface.Stone : FootstepSurface.Grass;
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

            if (string.Equals(sceneName, "MainMenu", StringComparison.OrdinalIgnoreCase))
                return audioLibrary.bgmMap1ADay;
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
            PlayFootstepForSurface(isSprint, FootstepSurface.Grass);
        }

        public void PlayFootstep(bool isSprint, Vector2 worldPos)
        {
            FootstepSurface surface = ResolveFootstepSurface(worldPos);
            PlayFootstepForSurface(isSprint, surface);
        }

        public void PlayFootstepForSurface(bool isSprint, FootstepSurface surface)
        {
            if (audioLibrary == null) return;
            float minGap = isSprint ? 0.135f : 0.195f;
            if (Time.time - _lastFootstepTime < minGap) return;
            _lastFootstepTime = Time.time;

            LastFootstepSurface = surface;
            AudioClip[] pool;
            float vol;
            switch (surface)
            {
                case FootstepSurface.Stone:
                    pool = isSprint ? audioLibrary.sfxStepStoneSprint : audioLibrary.sfxStepStoneWalk;
                    vol = isSprint ? 0.62f : 0.46f;
                    break;
                case FootstepSurface.Wood:
                    pool = isSprint ? audioLibrary.sfxStepWoodSprint : audioLibrary.sfxStepWoodWalk;
                    vol = isSprint ? 0.68f : 0.52f;
                    break;
                default:
                    pool = isSprint ? audioLibrary.sfxStepGrassSprint : audioLibrary.sfxStepGrassWalk;
                    vol = isSprint ? 0.64f : 0.48f;
                    break;
            }

            if (pool == null || pool.Length == 0)
            {
                pool = isSprint ? audioLibrary.sfxFootstepSprint : audioLibrary.sfxFootstepWalk;
            }
            if (pool == null || pool.Length == 0) return;

            AudioClip clip;
            if (surface == FootstepSurface.Stone)
                clip = PickNonRepeating(pool, ref _lastStoneFootstepIdx);
            else if (surface == FootstepSurface.Wood)
                clip = PickNonRepeating(pool, ref _lastWoodFootstepIdx);
            else
                clip = PickNonRepeating(pool, ref _lastGrassFootstepIdx);

            PlaySfxClip(clip, vol, 0.94f, 1.06f);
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

        public void PlayUiHover()
        {
            EnsureUiClips();
            PlaySfxClip(_uiHoverClip, 0.34f, 0.97f, 1.03f);
        }

        public void PlayUiClick()
        {
            EnsureUiClips();
            PlaySfxClip(_uiClickClip, 0.48f, 0.98f, 1.02f);
        }

        public void PlayUiBack()
        {
            EnsureUiClips();
            PlaySfxClip(_uiBackClip, 0.44f, 0.96f, 1.02f);
        }

        private void EnsureUiClips()
        {
            if (_uiHoverClip == null) _uiHoverClip = BuildToneClip("UI_Hover", 0.048f, 640f, 760f, 0.28f);
            if (_uiClickClip == null) _uiClickClip = BuildToneClip("UI_Click", 0.085f, 520f, 780f, 0.42f);
            if (_uiBackClip == null) _uiBackClip = BuildToneClip("UI_Back", 0.095f, 440f, 290f, 0.38f);
        }

        private static AudioClip BuildToneClip(string clipName, float duration, float startHz, float endHz, float peakAmp)
        {
            const int sampleRate = 22050;
            int count = Mathf.Max(64, Mathf.RoundToInt(sampleRate * duration));
            float[] data = new float[count];
            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                float env = Mathf.Min(1f, t * 28f) * Mathf.Pow(1f - t, 2.2f);
                float freq = Mathf.Lerp(startHz, endHz, t);
                phase += (2f * Mathf.PI * freq) / sampleRate;
                float s = Mathf.Sin(phase) * 0.72f + Mathf.Sin(phase * 2.0f) * 0.22f + Mathf.Sin(phase * 3.0f) * 0.06f;
                data[i] = s * env * peakAmp;
            }
            AudioClip clip = AudioClip.Create(clipName, count, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private void PlaySfxClip(AudioClip clip, float baseVolume, float pitchMin, float pitchMax)
        {
            if (clip == null) return;
            EnsureAudioSources();
            float finalVol = Mathf.Clamp01(baseVolume * UnityEngine.Random.Range(0.94f, 1.04f)) * EffectiveSfxGain;
            if (finalVol <= 0.001f) return;

            LastPlayedSfxName = clip.name;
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
