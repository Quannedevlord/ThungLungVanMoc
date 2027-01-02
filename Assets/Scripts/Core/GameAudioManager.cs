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
        private AudioSource _uiSfxSource;
        private AudioClip[] _runtimeUiFallbackClips;
        private AudioClip _runtimePotionSipClip;
        private AudioClip _runtimeFoodEatClip;
        private float _lastSliderTickUnscaled = -10f;
        private float _lastUiClickUnscaled = -10f;
        private int _sfxPoolCursor;

        private AudioClip _currentTargetClip;
        private float _fadeTimer;
        private float _fadeDuration;
        private float _fadeOutStartVol;
        private bool _isFading;
        private float _bgmDuckFactor = 1f;
        private float _bgmDuckHoldTimer;
        private float _bgmDuckTarget = 1f;

        // Dual-deck seamless looping ambience channel (1.2s smooth crossfade beneath BGM)
        private AudioSource _ambActive;
        private AudioSource _ambFadeOut;
        private AmbienceId _activeAmbience = AmbienceId.None;
        private bool _ambIsFading;
        private float _ambFadeTimer;
        private float _ambFadeDuration = 1.20f;
        private float _ambFadeOutStartVol;
        private string _activeIndoorRoomId = string.Empty;
        private bool _isIndoorsAudio;
        private float _indoorBgmFactor = 1f;
        private FootstepSurface _indoorFootstepSurface = FootstepSurface.Wood;

        private string _activeSceneName;
        private bool _lastMap1ANightState;
        private float _lastFootstepTime = -10f;
        private int _lastGrassFootstepIdx = -1;
        private int _lastStoneFootstepIdx = -1;
        private int _lastWoodFootstepIdx = -1;
        private int _lastEnemyHitIdx = -1;

        private const string PrefMasterVol = "Audio_MasterVol";
        private const string PrefBgmVol = "Audio_BgmVol";
        private const string PrefSfxVol = "Audio_SfxVol";

        // Cached per-scene walkable surface zones (zero allocations during gameplay!)
        private readonly List<Tilemap> _woodTilemaps = new List<Tilemap>(4);
        private readonly List<Tilemap> _stoneTilemaps = new List<Tilemap>(4);
        private readonly List<Tilemap> _mixedDetailTilemaps = new List<Tilemap>(4);
        private readonly HashSet<TileBase> _stoneTileAssets = new HashSet<TileBase>();
        private readonly HashSet<TileBase> _woodTileAssets = new HashSet<TileBase>();
        private readonly List<Rect> _woodZones = new List<Rect>(8);
        private readonly List<Rect> _stoneZones = new List<Rect>(16);
        private bool _defaultStoneScene;

        public Chapter1AudioLibrary Library => audioLibrary;
        public string ActiveBgmClipName => _currentTargetClip != null ? _currentTargetClip.name : "None";
        public bool IsBgmPlaying => _bgmActive != null && _bgmActive.isPlaying;
        public FootstepSurface LastFootstepSurface { get; private set; } = FootstepSurface.Grass;
        public string LastPlayedSfxName { get; private set; } = "None";

        public void SetMasterVolume(float value)
        {
            masterVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(PrefMasterVol, masterVolume);
            PlayerPrefs.Save();
            GameSettingsManager.SetAudio(masterVolume, bgmVolume, sfxVolume, _isMuted, GameSettingsManager.MuteWhenUnfocused);
            if (_bgmActive != null && _bgmActive.isPlaying && !_isFading) _bgmActive.volume = EffectiveBgmGain;
        }

        public void SetBgmVolume(float value)
        {
            bgmVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(PrefBgmVol, bgmVolume);
            PlayerPrefs.Save();
            GameSettingsManager.SetAudio(masterVolume, bgmVolume, sfxVolume, _isMuted, GameSettingsManager.MuteWhenUnfocused);
            if (_bgmActive != null && _bgmActive.isPlaying && !_isFading) _bgmActive.volume = EffectiveBgmGain;
        }

        public void SetSfxVolume(float value)
        {
            sfxVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(PrefSfxVol, sfxVolume);
            PlayerPrefs.Save();
            GameSettingsManager.SetAudio(masterVolume, bgmVolume, sfxVolume, _isMuted, GameSettingsManager.MuteWhenUnfocused);
        }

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
                                        * Mathf.Clamp01(bgmVolume) * Mathf.Clamp01(bgmVolume) * _bgmDuckFactor * _indoorBgmFactor;

        public void SetIndoorAudioContext(bool indoors, FootstepSurface indoorSurface = FootstepSurface.Wood, string roomId = "")
        {
            _isIndoorsAudio = indoors;
            _indoorFootstepSurface = indoorSurface;
            _activeIndoorRoomId = indoors ? (roomId ?? string.Empty) : string.Empty;
            SyncAmbienceForCurrentContext();
        }

        private float EffectiveAmbienceGain => _isMuted ? 0f : Mathf.Clamp01(masterVolume) * Mathf.Clamp01(sfxVolume) * 0.38f;

        /// <summary>
        /// Smoothly ducks active BGM during dramatic boss howls or micro-cutscenes without touching player sliders.
        /// Automatically recovers back to 1.0f after holdSeconds (or immediately via ClearBgmDuckImmediate).
        /// </summary>
        public void DuckBgmTemporary(float targetFactor, float holdSeconds)
        {
            _bgmDuckTarget = Mathf.Clamp(targetFactor, 0.15f, 1f);
            _bgmDuckHoldTimer = Mathf.Max(_bgmDuckHoldTimer, Mathf.Max(0.1f, holdSeconds));
        }

        public void ClearBgmDuckImmediate()
        {
            _bgmDuckHoldTimer = 0f;
            _bgmDuckTarget = 1f;
            _bgmDuckFactor = 1f;
        }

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

            if (PlayerPrefs.HasKey(PrefMasterVol)) masterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefMasterVol, masterVolume));
            if (PlayerPrefs.HasKey(PrefBgmVol)) bgmVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefBgmVol, bgmVolume));
            if (PlayerPrefs.HasKey(PrefSfxVol)) sfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefSfxVol, sfxVolume));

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
                SyncAmbienceForCurrentContext();
            }
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private void OnDestroy()
        {
            if (_runtimeUiFallbackClips != null)
            {
                for (int i = 0; i < _runtimeUiFallbackClips.Length; i++)
                    if (_runtimeUiFallbackClips[i] != null) Destroy(_runtimeUiFallbackClips[i]);
                _runtimeUiFallbackClips = null;
            }
            if (_runtimePotionSipClip != null) { Destroy(_runtimePotionSipClip); _runtimePotionSipClip = null; }
            if (_runtimeFoodEatClip != null) { Destroy(_runtimeFoodEatClip); _runtimeFoodEatClip = null; }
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
            if (_ambActive == null)
            {
                _ambActive = CreateDeck("AMB_Deck_A", loop: true, priority: 48);
                _ambActive.ignoreListenerPause = true;
            }
            if (_ambFadeOut == null)
            {
                _ambFadeOut = CreateDeck("AMB_Deck_B", loop: true, priority: 49);
                _ambFadeOut.ignoreListenerPause = true;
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
            if (_uiSfxSource == null)
            {
                _uiSfxSource = CreateDeck("UI_SFX_Voice", loop: false, priority: 64);
                _uiSfxSource.ignoreListenerPause = true;
                _uiSfxSource.spatialBlend = 0f;
                _uiSfxSource.volume = 1f;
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
            _isIndoorsAudio = false;
            _indoorBgmFactor = 1f;
            _activeIndoorRoomId = string.Empty;
            ClearBgmDuckImmediate();
            CacheSceneFootstepSurfaces(scene.name);
            ApplyMusicForScene(scene.name, initialStart: false);
            SyncAmbienceForCurrentContext();
        }

        /// <summary>
        /// Scans current scene once on load to cache exact Wood (wooden bridges, piers, stairs, root bridges)
        /// and Stone (cobble plazas, sandstone overlooks, pebble paths, stone bridges/stairs, ruin stonework,
        /// shrine/waystone daises, boss arenas) footprints across ALL maps with zero per-step allocations.
        /// </summary>
        public void CacheSceneFootstepSurfaces(string sceneName)
        {
            _woodTilemaps.Clear();
            _stoneTilemaps.Clear();
            _mixedDetailTilemaps.Clear();
            _stoneTileAssets.Clear();
            _woodTileAssets.Clear();
            _woodZones.Clear();
            _stoneZones.Clear();

            bool isSakuraMap = string.Equals(sceneName, "Map_SakuraSanctuary", StringComparison.OrdinalIgnoreCase);
            _defaultStoneScene = string.Equals(sceneName, "Map1D_BossArena", StringComparison.OrdinalIgnoreCase);

            // 1. Scan all active Tilemaps for Wood, Stone, and Mixed Detail floor layers
            Tilemap[] allTilemaps = FindObjectsByType<Tilemap>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < allTilemaps.Length; i++)
            {
                Tilemap tm = allTilemaps[i];
                if (tm == null) continue;
                string tmLower = tm.gameObject.name.ToLowerInvariant();

                // Skip non-walkable / decorative barrier tilemaps
                if (tmLower.Contains("cliff") || tmLower.Contains("water") || tmLower.Contains("chasm") ||
                    tmLower.Contains("balustrade") || tmLower.Contains("collider") || tmLower.Contains("innercurve"))
                    continue;

                if (tmLower.Contains("rootbridge") || tmLower.Contains("woodbridge") ||
                    tmLower.Contains("woodfloor") || tmLower.Contains("boardwalk"))
                {
                    _woodTilemaps.Add(tm);
                    continue;
                }

                if (tmLower == "tilemap_plaza" || tmLower.Contains("overlookbalcony") ||
                    tmLower.Contains("stonefloor") || tmLower.Contains("terrace") ||
                    (isSakuraMap && tmLower == "tilemap_road"))
                {
                    _stoneTilemaps.Add(tm);
                    continue;
                }

                if (tmLower == "tilemap_grounddetail" || tmLower == "tilemap_road")
                {
                    // Pre-classify unique TileBase assets in this detail tilemap once so runtime lookup is O(1) zero-alloc
                    bool hasClassified = false;
                    BoundsInt bounds = tm.cellBounds;
                    TileBase[] allTiles = tm.GetTilesBlock(bounds);
                    for (int t = 0; t < allTiles.Length; t++)
                    {
                        TileBase tb = allTiles[t];
                        if (tb == null) continue;
                        if (_stoneTileAssets.Contains(tb) || _woodTileAssets.Contains(tb))
                        {
                            hasClassified = true;
                            continue;
                        }
                        string tn = tb.name.ToLowerInvariant();
                        if (tn.Contains("wood") || tn.Contains("plank") || tn.Contains("root_bridge") || tn.Contains("boardwalk"))
                        {
                            _woodTileAssets.Add(tb);
                            hasClassified = true;
                        }
                        else if (tn.Contains("ruin") || tn.Contains("cobble") || tn.Contains("stone") ||
                                 tn.Contains("terrace") || tn.Contains("floor_mossy") || tn.Contains("floor_void") ||
                                 tn.Contains("flagstone") || tn.Contains("brick") || tn.Contains("plaza"))
                        {
                            _stoneTileAssets.Add(tb);
                            hasClassified = true;
                        }
                    }
                    if (hasClassified) _mixedDetailTilemaps.Add(tm);
                }
            }

            // 2. Scan SpriteRenderers for walkable wooden bridges/piers/stairs and stone bridges/daises/courtyards
            SpriteRenderer[] srs = FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < srs.Length; i++)
            {
                SpriteRenderer sr = srs[i];
                if (sr == null || sr.sprite == null) continue;
                string goLower = sr.gameObject.name.ToLowerInvariant();
                string spLower = sr.sprite.name.ToLowerInvariant();
                if (goLower.StartsWith("_castshadow", StringComparison.Ordinal)) continue;

                // Wood pier on Map 1A Spirit Lake
                if (goLower.Contains("pier_spiritlake") || spLower.Contains("wood_pier"))
                {
                    Bounds b = sr.bounds;
                    _woodZones.Add(Rect.MinMaxRect(b.min.x + 0.16f, b.min.y + 0.50f, b.max.x - 0.10f, b.max.y - 0.60f));
                    continue;
                }

                // Sakura Sanctuary flat rustic wooden bridge: stone abutments on outer 0.72u ends, wooden planks in middle!
                if (spLower.Contains("sakura_wood_bridge") || goLower.Contains("rusticwoodenbridge"))
                {
                    Bounds b = sr.bounds;
                    float deckMinY = b.min.y + 0.52f;
                    float deckMaxY = b.max.y - 0.42f;
                    _woodZones.Add(Rect.MinMaxRect(b.min.x + 0.72f, deckMinY, b.max.x - 0.72f, deckMaxY));
                    _stoneZones.Add(Rect.MinMaxRect(b.min.x, deckMinY, b.min.x + 0.72f, deckMaxY));
                    _stoneZones.Add(Rect.MinMaxRect(b.max.x - 0.72f, deckMinY, b.max.x, deckMaxY));
                    continue;
                }

                // General wooden bridges, wooden stairs, boardwalks
                if (spLower.Contains("bridge_wood") || spLower.Contains("wood_bridge") ||
                    spLower.Contains("stair_wood") || spLower.Contains("wood_stair") ||
                    goLower.Contains("bridge_wood") || goLower.Contains("wood_bridge") ||
                    goLower.Contains("woodenbridge") || goLower.Contains("stair_wood") ||
                    goLower.Contains("boardwalk") || spLower.Contains("boardwalk"))
                {
                    Bounds b = sr.bounds;
                    _woodZones.Add(Rect.MinMaxRect(b.min.x + 0.08f, b.min.y + 0.06f, b.max.x - 0.08f, b.max.y - 0.06f));
                    continue;
                }

                // Stone decks: stone bridges, stone stairs, shrine/waystone/portal daises, temple courtyards, boss floor seals
                if (spLower.Contains("bridge_stone") || spLower.Contains("stone_bridge") ||
                    spLower.Contains("stair_stone") || goLower.Contains("bridge_stone") ||
                    goLower.Contains("stair_stone") || spLower.Contains("shrine_dais") ||
                    goLower.Contains("shrine_dais") || goLower.Contains("blossomdais") ||
                    goLower.Contains("waystonedais") || goLower.Contains("portaldais") ||
                    spLower.Contains("waystone_portal") || spLower.Contains("portal_dais") ||
                    goLower.Contains("courtyard_plaza") || spLower.Contains("courtyard_plaza") ||
                    spLower.Contains("teleport_dais") || spLower.Contains("dais_1c_") ||
                    spLower.Contains("dais_1d_") || goLower.Contains("arena_centralrootseal"))
                {
                    Bounds b = sr.bounds;
                    float inset = (spLower.Contains("shrine_dais") || goLower.Contains("blossomdais") || goLower.Contains("waystonedais")) ? 0.28f : 0.10f;
                    _stoneZones.Add(Rect.MinMaxRect(b.min.x + inset, b.min.y + inset, b.max.x - inset, b.max.y - inset));
                }
            }
        }

        public FootstepSurface ResolveFootstepSurface(Vector2 worldPos)
        {
            if (_isIndoorsAudio)
                return _indoorFootstepSurface;

            Vector3 p3 = new Vector3(worldPos.x, worldPos.y, 0f);

            // 1. Wood bridges, wooden pier, wood stairs sit above ground/water -> highest priority
            for (int i = 0; i < _woodZones.Count; i++)
            {
                if (_woodZones[i].Contains(worldPos))
                    return FootstepSurface.Wood;
            }
            for (int i = 0; i < _woodTilemaps.Count; i++)
            {
                Tilemap tm = _woodTilemaps[i];
                if (tm != null && tm.HasTile(tm.WorldToCell(p3)))
                    return FootstepSurface.Wood;
            }

            // 2. Pure Stone Tilemaps (Cobble Plazas, Sandstone Overlook Balcony, Sakura Pebble Garden Paths)
            for (int i = 0; i < _stoneTilemaps.Count; i++)
            {
                Tilemap tm = _stoneTilemaps[i];
                if (tm != null && tm.HasTile(tm.WorldToCell(p3)))
                    return FootstepSurface.Stone;
            }

            // 3. Stone bridges, stone stairs, shrine/waystone/portal daises, temple courtyards
            for (int i = 0; i < _stoneZones.Count; i++)
            {
                if (_stoneZones[i].Contains(worldPos))
                    return FootstepSurface.Stone;
            }

            // 4. Mixed ground-detail tilemaps (ruin stone patches in Chapter 2A/2B/2C/2D, stone paths, wood tiles)
            for (int i = 0; i < _mixedDetailTilemaps.Count; i++)
            {
                Tilemap tm = _mixedDetailTilemaps[i];
                if (tm == null) continue;
                TileBase tb = tm.GetTile(tm.WorldToCell(p3));
                if (tb == null) continue;
                if (_woodTileAssets.Contains(tb)) return FootstepSurface.Wood;
                if (_stoneTileAssets.Contains(tb)) return FootstepSurface.Stone;
            }

            // 5. Full-stone maps (Map 1D floating temple arena) vs grassy outdoor maps
            return _defaultStoneScene ? FootstepSurface.Stone : FootstepSurface.Grass;
        }

        private void Update()
        {
            if (!Application.isPlaying) return;

            float targetIndoor = _isIndoorsAudio ? 0.64f : 1.0f;
            _indoorBgmFactor = Mathf.MoveTowards(_indoorBgmFactor, targetIndoor, Time.unscaledDeltaTime * 2.4f);

            // Temporary non-destructive BGM ducking for heroic ceremony SFX (never alters player's Music slider!)
            if (_bgmDuckHoldTimer > 0f)
            {
                _bgmDuckHoldTimer = Mathf.Max(0f, _bgmDuckHoldTimer - Time.unscaledDeltaTime);
                _bgmDuckFactor = Mathf.MoveTowards(_bgmDuckFactor, _bgmDuckTarget, Time.unscaledDeltaTime * 5.5f);
            }
            else if (_bgmDuckFactor < 0.999f)
            {
                _bgmDuckFactor = Mathf.MoveTowards(_bgmDuckFactor, 1f, Time.unscaledDeltaTime * 1.45f);
            }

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

            // On Map 1A, Sakura Sanctuary & Map 1B, dynamically sync Day vs Night BGM & Ambience with GameTimeOfDayManager!
            if (GameTimeOfDayManager.Instance != null)
            {
                bool isNight = GameTimeOfDayManager.Instance.CurrentPeriod == TimePeriod.Toi;
                bool isSakuraScene = string.Equals(_activeSceneName, "Map_SakuraSanctuary", StringComparison.OrdinalIgnoreCase);
                bool isPeacefulDayNightBgmScene =
                    string.Equals(_activeSceneName, "Map1A_MocKhe", StringComparison.OrdinalIgnoreCase) ||
                    isSakuraScene;
                if (isPeacefulDayNightBgmScene && isNight != _lastMap1ANightState)
                {
                    _lastMap1ANightState = isNight;
                    AudioClip clip;
                    if (isSakuraScene)
                    {
                        clip = isNight
                            ? (audioLibrary?.bgmSakuraSanctuaryNight != null ? audioLibrary.bgmSakuraSanctuaryNight : audioLibrary?.bgmSakuraSanctuaryDay)
                            : audioLibrary?.bgmSakuraSanctuaryDay;
                        if (clip == null) clip = isNight ? audioLibrary?.bgmMap1ANight : audioLibrary?.bgmMap1ADay;
                    }
                    else
                    {
                        clip = isNight ? audioLibrary?.bgmMap1ANight : audioLibrary?.bgmMap1ADay;
                    }
                    if (clip != null) CrossfadeBgmTo(clip, dayNightCrossfadeSeconds);
                    SyncAmbienceForCurrentContext();
                }
                else if (string.Equals(_activeSceneName, "Map1B_SwordGlade", StringComparison.OrdinalIgnoreCase))
                {
                    AmbienceId expected = isNight ? AmbienceId.VillageNight : AmbienceId.VillageDay;
                    if (!_isIndoorsAudio && _activeAmbience != expected)
                        CrossfadeAmbienceTo(expected, 1.25f);
                }
            }

            TickAmbienceCrossfade();
        }

        public void SyncAmbienceForCurrentContext()
        {
            EnsureLibraryLoaded();
            AmbienceId desired = ResolveDesiredAmbience();
            if (desired != _activeAmbience)
            {
                CrossfadeAmbienceTo(desired, 1.20f);
            }
        }

        private AmbienceId ResolveDesiredAmbience()
        {
            if (_isIndoorsAudio)
            {
                if (string.Equals(_activeIndoorRoomId, "Apothecary", StringComparison.OrdinalIgnoreCase))
                    return AmbienceId.CauldronSimmer;
                return AmbienceId.FireplaceHearth;
            }
            if (string.Equals(_activeSceneName, "Map_SakuraSanctuary", StringComparison.OrdinalIgnoreCase))
            {
                // Keep Thảo Nguyên Anh Đào serene without village bird chirping ambience!
                return AmbienceId.None;
            }
            if (string.Equals(_activeSceneName, "Map1A_MocKhe", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(_activeSceneName, "Map1B_SwordGlade", StringComparison.OrdinalIgnoreCase))
            {
                bool isNight = GameTimeOfDayManager.Instance != null && GameTimeOfDayManager.Instance.CurrentPeriod == TimePeriod.Toi;
                return isNight ? AmbienceId.VillageNight : AmbienceId.VillageDay;
            }
            return AmbienceId.None;
        }

        public void CrossfadeAmbienceTo(AmbienceId id, float fadeDuration = 1.20f)
        {
            EnsureLibraryLoaded();
            EnsureAudioSources();
            _activeAmbience = id;
            AudioClip nextClip = (audioLibrary != null && id != AmbienceId.None) ? audioLibrary.GetAmbienceClip(id) : null;

            if (_ambActive != null && _ambActive.clip == nextClip && (nextClip == null || _ambActive.isPlaying))
                return;

            AudioSource prev = _ambActive;
            _ambActive = _ambFadeOut;
            _ambFadeOut = prev;

            _ambFadeOutStartVol = _ambFadeOut != null ? _ambFadeOut.volume : 0f;
            if (_ambActive != null)
            {
                _ambActive.Stop();
                _ambActive.clip = nextClip;
                _ambActive.loop = true;
                _ambActive.volume = 0f;
                if (nextClip != null) _ambActive.Play();
            }

            _ambFadeDuration = Mathf.Max(0.15f, fadeDuration);
            _ambFadeTimer = 0f;
            _ambIsFading = true;
        }

        private void TickAmbienceCrossfade()
        {
            float targetGain = EffectiveAmbienceGain;
            if (_ambIsFading)
            {
                _ambFadeTimer += Time.unscaledDeltaTime;
                float rawT = Mathf.Clamp01(_ambFadeTimer / Mathf.Max(0.05f, _ambFadeDuration));
                float t = rawT * rawT * (3f - 2f * rawT);

                if (_ambActive != null && _ambActive.clip != null) _ambActive.volume = targetGain * t;
                if (_ambFadeOut != null) _ambFadeOut.volume = _ambFadeOutStartVol * (1f - t);

                if (rawT >= 1f)
                {
                    _ambIsFading = false;
                    if (_ambActive != null && _ambActive.clip != null) _ambActive.volume = targetGain;
                    if (_ambFadeOut != null)
                    {
                        _ambFadeOut.volume = 0f;
                        _ambFadeOut.Stop();
                        _ambFadeOut.clip = null;
                    }
                }
            }
            else if (_ambActive != null && _ambActive.isPlaying)
            {
                _ambActive.volume = targetGain;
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
                return audioLibrary.bgmMainMenu != null ? audioLibrary.bgmMainMenu : audioLibrary.bgmMap1ADay;
            if (string.Equals(sceneName, "Map_SakuraSanctuary", StringComparison.OrdinalIgnoreCase))
            {
                bool isNight = GameTimeOfDayManager.Instance != null &&
                               GameTimeOfDayManager.Instance.CurrentPeriod == TimePeriod.Toi;
                _lastMap1ANightState = isNight;
                AudioClip clip = isNight
                    ? (audioLibrary.bgmSakuraSanctuaryNight != null ? audioLibrary.bgmSakuraSanctuaryNight : audioLibrary.bgmSakuraSanctuaryDay)
                    : audioLibrary.bgmSakuraSanctuaryDay;
                if (clip != null) return clip;
                return isNight && audioLibrary.bgmMap1ANight != null
                    ? audioLibrary.bgmMap1ANight
                    : audioLibrary.bgmMap1ADay;
            }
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
            if (string.Equals(sceneName, "Map2A_WhisperingOutskirts", StringComparison.OrdinalIgnoreCase))
                return audioLibrary.bgmMap2AWhisperingOutskirts != null ? audioLibrary.bgmMap2AWhisperingOutskirts : audioLibrary.bgmMap1CTempleGate;
            if (string.Equals(sceneName, "Map2B_DeepWhisperingWoods", StringComparison.OrdinalIgnoreCase))
                return audioLibrary.bgmMap2BDeepWoods != null ? audioLibrary.bgmMap2BDeepWoods : audioLibrary.bgmMap1CTempleGate;
            if (string.Equals(sceneName, "Map2C_RootSanctuaryApproach", StringComparison.OrdinalIgnoreCase))
                return audioLibrary.bgmMap2CRootSanctuary != null ? audioLibrary.bgmMap2CRootSanctuary : audioLibrary.bgmMap1CTempleGate;
            if (string.Equals(sceneName, "Map2D_AncientTreeArena", StringComparison.OrdinalIgnoreCase))
                return audioLibrary.bgmMap2DAncientTreeBoss != null ? audioLibrary.bgmMap2DAncientTreeBoss : audioLibrary.bgmMap1DBossArena;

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
                    vol = isSprint ? 0.78f : 0.62f;
                    break;
                case FootstepSurface.Wood:
                    pool = isSprint ? audioLibrary.sfxStepWoodSprint : audioLibrary.sfxStepWoodWalk;
                    vol = isSprint ? 0.86f : 0.70f;
                    break;
                default:
                    pool = isSprint ? audioLibrary.sfxStepGrassSprint : audioLibrary.sfxStepGrassWalk;
                    vol = isSprint ? 0.64f : 0.50f;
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

        private readonly System.Collections.Generic.Dictionary<int, float> _clipLastPlayTime = new System.Collections.Generic.Dictionary<int, float>();
        private float _activeCombatVoiceWindow;
        private int _activeCombatVoiceCount;

        public void PlayCombatHit(bool isHeavyOrCrit)
        {
            if (audioLibrary == null) return;
            // Anti-fatigue: voice cap + brief per-clip cooldown during multi-mob sweeps
            float now = Time.unscaledTime;
            if (now - _activeCombatVoiceWindow > 0.22f)
            {
                _activeCombatVoiceWindow = now;
                _activeCombatVoiceCount = 0;
            }
            if (_activeCombatVoiceCount >= 5) return;

            if (isHeavyOrCrit && audioLibrary.sfxHitHeavy != null)
            {
                if (!CanPlayClipWithCooldown(audioLibrary.sfxHitHeavy, 0.14f)) return;
                _activeCombatVoiceCount++;
                PlaySfxClip(audioLibrary.sfxHitHeavy, 0.94f, 0.92f, 1.08f);
                return;
            }

            AudioClip[] normalHits = { audioLibrary.sfxHitEnemy1, audioLibrary.sfxHitEnemy2 };
            AudioClip clip = PickNonRepeating(normalHits, ref _lastEnemyHitIdx);
            if (!CanPlayClipWithCooldown(clip, 0.18f)) return;
            _activeCombatVoiceCount++;
            PlaySfxClip(clip, 0.84f, 0.92f, 1.08f);
        }

        private bool CanPlayClipWithCooldown(AudioClip clip, float cooldownSec)
        {
            if (clip == null) return false;
            float now = Time.unscaledTime;
            int id = clip.GetInstanceID();
            if (_clipLastPlayTime.TryGetValue(id, out float prev) && (now - prev) < cooldownSec)
                return false;
            _clipLastPlayTime[id] = now;
            return true;
        }

        public void PlaySwordDraw(float volumeScale = 1.0f)
        {
            if (audioLibrary == null) return;
            PlaySfxClip(audioLibrary.sfxSwordDraw, 0.90f * Mathf.Clamp01(volumeScale), 0.97f, 1.03f);
        }

        public void PlayAltarSwordPull()
        {
            EnsureLibraryLoaded();
            if (audioLibrary == null) return;
            AudioClip clip = audioLibrary.sfxAltarSwordPull != null ? audioLibrary.sfxAltarSwordPull : audioLibrary.sfxSwordDraw;
            if (clip == null) return;
            // Temporarily duck BGM slightly so the sacred stone-unseal + steel ring + crystal arpeggio shine!
            _bgmDuckTarget = 0.46f;
            _bgmDuckHoldTimer = 1.55f;
            PlaySfxClip(clip, 1.0f, 0.995f, 1.005f);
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

        public void PlaySkillSfx(string skillId, bool isSecondaryImpact = false)
        {
            EnsureLibraryLoaded();
            if (audioLibrary == null) return;

            switch (skillId)
            {
                case "skill_piercing_dash":
                    PlaySfxClip(audioLibrary.sfxDash != null ? audioLibrary.sfxDash : audioLibrary.sfxSlash3Heavy, 0.92f, 1.06f, 1.14f);
                    if (audioLibrary.sfxSlash3Heavy != null)
                        PlaySfxClip(audioLibrary.sfxSlash3Heavy, 0.72f, 1.04f, 1.12f);
                    break;
                case "skill_whirlwind":
                    PlaySfxClip(audioLibrary.sfxSkillWhirlwind != null ? audioLibrary.sfxSkillWhirlwind : audioLibrary.sfxSlash2, 0.94f, 0.95f, 1.05f);
                    break;
                case "skill_leap_slash":
                    if (isSecondaryImpact)
                        PlaySfxClip(audioLibrary.sfxSkillLeapSlam != null ? audioLibrary.sfxSkillLeapSlam : audioLibrary.sfxHitHeavy, 0.98f, 0.94f, 1.04f);
                    else
                        PlaySfxClip(audioLibrary.sfxDash != null ? audioLibrary.sfxDash : audioLibrary.sfxSlash1, 0.76f, 1.10f, 1.18f);
                    break;
                case "skill_guard":
                    if (isSecondaryImpact)
                        PlaySfxClip(audioLibrary.sfxSkillGuardBlock != null ? audioLibrary.sfxSkillGuardBlock : audioLibrary.sfxSwordDraw, 0.92f, 0.96f, 1.06f);
                    else
                        PlaySfxClip(audioLibrary.sfxSkillGuardCast != null ? audioLibrary.sfxSkillGuardCast : audioLibrary.sfxSwordDraw, 0.92f, 0.97f, 1.03f);
                    break;
                case "skill_sword_wave":
                    PlaySfxClip(audioLibrary.sfxSkillSwordWave != null ? audioLibrary.sfxSkillSwordWave : audioLibrary.sfxSlash3Heavy, 0.94f, 0.96f, 1.04f);
                    break;
            }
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

        public void PlayUiSfx(UiSfxId id)
        {
            float now = Time.unscaledTime;
            if (id == UiSfxId.Slider_Tick)
            {
                if (now - _lastSliderTickUnscaled < 0.06f) return;
                _lastSliderTickUnscaled = now;
            }
            else if (id == UiSfxId.Click)
            {
                if (now - _lastUiClickUnscaled < 0.03f) return;
                _lastUiClickUnscaled = now;
            }

            EnsureLibraryLoaded();
            EnsureAudioSources();
            if (_uiSfxSource == null) return;

            AudioClip clip = audioLibrary != null ? audioLibrary.GetUiClip(id) : null;
            if (clip == null) clip = GetOrBuildRuntimeUiClip(id);
            if (clip == null) return;

            float baseGain = id switch
            {
                UiSfxId.Slider_Tick => 0.85f,
                UiSfxId.Click => 0.92f,
                UiSfxId.Tab_Switch => 0.94f,
                UiSfxId.Campfire_Save => 1.00f,
                UiSfxId.Teleport => 1.00f,
                _ => 0.96f
            };

            // Gentle perceptual curve (pow 1.35) lets crisp UI taps sit clearly above squared-curve BGM while respecting Master x SFX!
            float uiMix = _isMuted ? 0f : Mathf.Pow(Mathf.Clamp01(masterVolume) * Mathf.Clamp01(sfxVolume), 1.35f);
            float finalVol = Mathf.Clamp01(baseGain * uiMix);
            if (finalVol <= 0.001f) return;

            _uiSfxSource.ignoreListenerPause = true;
            _uiSfxSource.pitch = id == UiSfxId.Slider_Tick
                ? UnityEngine.Random.Range(0.97f, 1.03f)
                : UnityEngine.Random.Range(0.985f, 1.015f);
            _uiSfxSource.volume = 1f;
            _uiSfxSource.PlayOneShot(clip, finalVol);
        }

        private AudioClip GetOrBuildRuntimeUiClip(UiSfxId id)
        {
            int idx = (int)id;
            if (_runtimeUiFallbackClips == null) _runtimeUiFallbackClips = new AudioClip[11];
            if (idx < 0 || idx >= _runtimeUiFallbackClips.Length) return null;
            if (_runtimeUiFallbackClips[idx] != null) return _runtimeUiFallbackClips[idx];

            const int sr = 44100;
            float dur = id switch
            {
                UiSfxId.Menu_Open => 0.18f,
                UiSfxId.Menu_Close => 0.14f,
                UiSfxId.Tab_Switch => 0.10f,
                UiSfxId.Click => 0.06f,
                UiSfxId.Skill_Upgrade => 0.26f,
                UiSfxId.Skill_Refund => 0.20f,
                UiSfxId.Skill_Equip => 0.12f,
                UiSfxId.Slider_Tick => 0.04f,
                UiSfxId.Error => 0.16f,
                UiSfxId.Campfire_Save => 0.45f,
                UiSfxId.Teleport => 0.35f,
                _ => 0.08f
            };
            float[] buf = new float[Mathf.Max(64, Mathf.RoundToInt(dur * sr))];

            void AddWood(float t0, float freq, float amp, float dec)
            {
                int s0 = Mathf.FloorToInt(t0 * sr);
                int len = Mathf.Min(buf.Length - s0, Mathf.FloorToInt(dec * 5f * sr));
                for (int i = 0; i < len; i++)
                {
                    float t = i / (float)sr;
                    float env = Mathf.Exp(-t / dec) * (1f - Mathf.Exp(-t / 0.002f));
                    float f = freq * (1f + 0.12f * Mathf.Exp(-t / 0.012f));
                    float w = Mathf.Sin(6.283185f * f * t) * 0.72f + Mathf.Sin(6.283185f * f * 2.15f * t) * 0.24f;
                    buf[s0 + i] += w * env * amp;
                }
            }
            void AddChime(float t0, float freq, float amp, float dec)
            {
                int s0 = Mathf.FloorToInt(t0 * sr);
                int len = Mathf.Min(buf.Length - s0, Mathf.FloorToInt(dec * 4.8f * sr));
                for (int i = 0; i < len; i++)
                {
                    float t = i / (float)sr;
                    float env = Mathf.Exp(-t / dec) * (1f - Mathf.Exp(-t / 0.006f));
                    float w = Mathf.Sin(6.283185f * freq * t) * 0.72f + Mathf.Sin(6.283185f * freq * 2f * t) * 0.22f;
                    buf[s0 + i] += w * env * amp;
                }
            }

            switch (id)
            {
                case UiSfxId.Menu_Open:     AddWood(0f, 240f, 0.48f, 0.025f); AddWood(0.03f, 360f, 0.34f, 0.022f); break;
                case UiSfxId.Menu_Close:    AddWood(0f, 240f, 0.32f, 0.018f); AddWood(0.03f, 165f, 0.50f, 0.028f); break;
                case UiSfxId.Tab_Switch:    AddWood(0f, 320f, 0.38f, 0.016f); break;
                case UiSfxId.Click:         AddWood(0f, 430f, 0.44f, 0.011f); break;
                case UiSfxId.Skill_Upgrade: AddChime(0.004f, 587.33f, 0.44f, 0.065f); AddChime(0.072f, 880f, 0.52f, 0.08f); break;
                case UiSfxId.Skill_Refund:  AddChime(0.004f, 440f, 0.40f, 0.052f); AddChime(0.064f, 329.63f, 0.46f, 0.068f); break;
                case UiSfxId.Skill_Equip:   AddWood(0f, 290f, 0.42f, 0.016f); AddChime(0.014f, 740f, 0.34f, 0.028f); break;
                case UiSfxId.Slider_Tick:   AddWood(0f, 520f, 0.34f, 0.008f); break;
                case UiSfxId.Error:         AddWood(0f, 165f, 0.46f, 0.022f); AddWood(0.068f, 132f, 0.50f, 0.028f); break;
                case UiSfxId.Campfire_Save: AddChime(0.01f, 392f, 0.38f, 0.12f); AddChime(0.075f, 493.88f, 0.36f, 0.13f); AddChime(0.145f, 587.33f, 0.44f, 0.15f); break;
                case UiSfxId.Teleport:      AddChime(0.02f, 523.25f, 0.30f, 0.09f); AddChime(0.09f, 659.25f, 0.34f, 0.10f); AddChime(0.15f, 783.99f, 0.38f, 0.11f); break;
            }

            // Normalize runtime fallback buffer to ~-2.5 dBFS (0.75) so fallback SFX are equally crisp
            float peak = 0.0001f;
            for (int i = 0; i < buf.Length; i++) peak = Mathf.Max(peak, Mathf.Abs(buf[i]));
            float norm = 0.75f / peak;
            for (int i = 0; i < buf.Length; i++) buf[i] = Mathf.Clamp(buf[i] * norm, -0.95f, 0.95f);

            AudioClip clip = AudioClip.Create($"UI_Fallback_{id}", buf.Length, 1, sr, false);
            clip.SetData(buf, 0);
            _runtimeUiFallbackClips[idx] = clip;
            return clip;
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

        /// <summary>
        /// Plays any pre-rendered 44.1 kHz World / Economy foley clip cleanly in 2D unscaled time
        /// (works both during active gameplay and when Time.timeScale == 0 inside Forge/Shop/Lore modals!).
        /// </summary>
        public void PlayWorldSfx(WorldSfxId id, float baseVol = 0.86f, float pitchMin = 0.96f, float pitchMax = 1.04f)
        {
            EnsureLibraryLoaded();
            EnsureAudioSources();
            if (_uiSfxSource == null || _isMuted) return;

            AudioClip clip = audioLibrary != null ? audioLibrary.GetWorldSfx(id) : null;
            if (clip == null) return;

            float mix = Mathf.Pow(Mathf.Clamp01(masterVolume) * Mathf.Clamp01(sfxVolume), 1.25f);
            float finalVol = Mathf.Clamp01(baseVol * mix);
            if (finalVol <= 0.001f) return;

            LastPlayedSfxName = clip.name;
            _uiSfxSource.ignoreListenerPause = true;
            _uiSfxSource.spatialBlend = 0f;
            _uiSfxSource.pitch = UnityEngine.Random.Range(pitchMin, pitchMax);
            _uiSfxSource.volume = 1f;
            _uiSfxSource.PlayOneShot(clip, finalVol);
        }

        /// <summary>
        /// Plays authentic 44.1 kHz foley for potions (sfx_potion_sip), tea (sfx_tea_chime), and bread (sfx_food_crunch),
        /// falling back cleanly only if library clip is not yet imported.
        /// </summary>
        public void PlayConsumableSfx(ItemDefinitionSO def)
        {
            EnsureLibraryLoaded();
            EnsureAudioSources();
            if (_uiSfxSource == null || _isMuted) return;

            bool isFood = def != null && def.consumableGroup == ConsumableGroup.Food;
            bool isTea = def != null && string.Equals(def.itemId, "con_moc_khe_tea", StringComparison.Ordinal);

            AudioClip clip = null;
            if (audioLibrary != null)
            {
                clip = isTea ? audioLibrary.sfxTeaChime
                     : (isFood ? audioLibrary.sfxFoodCrunch : audioLibrary.sfxPotionSip);
            }
            if (clip == null)
                clip = isFood ? GetOrBuildFoodEatClip() : GetOrBuildPotionSipClip();
            if (clip == null) return;

            float uiMix = Mathf.Pow(Mathf.Clamp01(masterVolume) * Mathf.Clamp01(sfxVolume), 1.25f);
            float finalVol = Mathf.Clamp01((isFood ? 0.80f : 0.84f) * uiMix);
            if (finalVol <= 0.001f) return;
            _uiSfxSource.ignoreListenerPause = true;
            _uiSfxSource.pitch = UnityEngine.Random.Range(0.95f, 1.05f);
            _uiSfxSource.volume = 1f;
            _uiSfxSource.PlayOneShot(clip, finalVol);
        }

        private AudioClip GetOrBuildPotionSipClip()
        {
            if (_runtimePotionSipClip != null) return _runtimePotionSipClip;
            const int sr = 22050;
            const float dur = 0.28f;
            int n = Mathf.RoundToInt(sr * dur);
            float[] buf = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float u = i / (float)n;
                // Gentle rising twin bubble pops + soft airy glug
                float b1 = Mathf.Exp(-Mathf.Pow((u - 0.18f) * 9f, 2f)) * Mathf.Sin(6.283185f * (380f + u * 620f) * t);
                float b2 = Mathf.Exp(-Mathf.Pow((u - 0.56f) * 8f, 2f)) * Mathf.Sin(6.283185f * (520f + u * 740f) * t);
                float shimmer = Mathf.Exp(-Mathf.Max(0f, u - 0.5f) * 8f) * Mathf.Sin(6.283185f * 1046f * t) * (u > 0.45f ? 0.28f : 0f);
                buf[i] = Mathf.Clamp((b1 * 0.55f + b2 * 0.60f + shimmer) * 0.65f, -0.9f, 0.9f);
            }
            _runtimePotionSipClip = AudioClip.Create("SFX_Fallback_PotionSip", n, 1, sr, false);
            _runtimePotionSipClip.SetData(buf, 0);
            return _runtimePotionSipClip;
        }

        private AudioClip GetOrBuildFoodEatClip()
        {
            if (_runtimeFoodEatClip != null) return _runtimeFoodEatClip;
            const int sr = 22050;
            const float dur = 0.26f;
            int n = Mathf.RoundToInt(sr * dur);
            float[] buf = new float[n];
            System.Random rng = new System.Random(4242);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float u = i / (float)n;
                // Soft double crunch + warm pentatonic comfort chime
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                float c1 = Mathf.Exp(-Mathf.Pow((u - 0.14f) * 14f, 2f)) * noise * 0.34f;
                float c2 = Mathf.Exp(-Mathf.Pow((u - 0.42f) * 14f, 2f)) * noise * 0.28f;
                float chime = u > 0.35f ? Mathf.Exp(-(u - 0.35f) * 6.5f) * Mathf.Sin(6.283185f * 659.25f * t) * 0.42f : 0f;
                buf[i] = Mathf.Clamp(c1 + c2 + chime, -0.9f, 0.9f);
            }
            _runtimeFoodEatClip = AudioClip.Create("SFX_Fallback_FoodEat", n, 1, sr, false);
            _runtimeFoodEatClip.SetData(buf, 0);
            return _runtimeFoodEatClip;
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

        public void PlayClipOneShot(AudioClip clip, float baseVolume = 0.9f, float pitchMin = 0.96f, float pitchMax = 1.04f)
        {
            PlaySfxClip(clip, baseVolume, pitchMin, pitchMax);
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
