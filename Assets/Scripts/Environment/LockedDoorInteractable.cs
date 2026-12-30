using ThungLungVanMoc.Player;
using ThungLungVanMoc.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace ThungLungVanMoc.Systems
{
    /// <summary>
    /// Diegetic locked-door interactable for non-enterable Map 1A village houses, barns, windmill, and wizard tower.
    /// Supports [E] and direct Left-Click within range, shows a subtle proximity padlock icon,
    /// plays a soft procedural lock-rattle SFX, and displays a warm contextual Vietnamese toast.
    /// Strictly Unity 6.3 LTS safe: zero ??/??= on UnityEngine.Object, New Input System ONLY.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LockedDoorInteractable : MonoBehaviour, IPlayerInteractable
    {
        private static AudioSource _sfxSource;
        private static AudioClip _lockRattleClip;
        private static Sprite _lockBadgeSprite;

        [SerializeField] private string promptLabel = "[E] Cửa bị khóa";
        [SerializeField] private string lockedMessage = "Cửa đã khóa — chủ nhà đang đi vắng.";
        [SerializeField] private float interactRadius = 1.55f;
        [SerializeField] private float badgeHeightOffset = 0.95f;

        private SpriteRenderer _badgeSr;
        private Transform _badgeTf;
        private float _lastRattleUnscaled = -10f;
        private float _shakeTimer;
        private Vector3 _badgeBaseLocalPos;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _sfxSource = null;
            _lockRattleClip = null;
            _lockBadgeSprite = null;
        }

        public void Configure(string message, string prompt = "[E] Cửa bị khóa", float radius = 1.55f, float badgeHeight = 0.95f)
        {
            if (!string.IsNullOrEmpty(message)) lockedMessage = message;
            if (!string.IsNullOrEmpty(prompt)) promptLabel = prompt;
            interactRadius = Mathf.Max(0.95f, radius);
            badgeHeightOffset = badgeHeight;

            BoxCollider2D bc;
            if (!TryGetComponent<BoxCollider2D>(out bc))
                bc = gameObject.AddComponent<BoxCollider2D>();
            bc.isTrigger = true;
            bc.size = new Vector2(1.40f, 1.00f);
        }

        private void Awake()
        {
            EnsureBadgeRenderer();
        }

        private void EnsureBadgeRenderer()
        {
            if (_badgeSr != null) return;
            Transform existing = transform.Find("_LockedDoorBadge");
            GameObject go = existing != null ? existing.gameObject : new GameObject("_LockedDoorBadge");
            go.transform.SetParent(transform, false);
            _badgeBaseLocalPos = new Vector3(0f, badgeHeightOffset, 0f);
            go.transform.localPosition = _badgeBaseLocalPos;
            _badgeTf = go.transform;

            if (!go.TryGetComponent<SpriteRenderer>(out _badgeSr))
                _badgeSr = go.AddComponent<SpriteRenderer>();
            _badgeSr.sprite = GetOrCreateLockBadgeSprite();
            _badgeSr.sharedMaterial = EnemyVfxFactory.UnlitSpriteMaterial;
            _badgeSr.sortingLayerName = "AtmosphereFX";
            _badgeSr.sortingOrder = 21;
            _badgeSr.color = new Color(0.95f, 0.88f, 0.72f, 0.95f);
            go.SetActive(false);
        }

        private void Update()
        {
            if (!Application.isPlaying) return;

            ArenPlayerController p = ArenPlayerController.Instance;
            bool inRange = false;
            bool blockedByUi = EscMenuHud.IsMenuOpen || DialogueBoxHud.IsDialogueOpen || SaveSlotMenuHud.IsMenuOpen ||
                               Map1AEconomyHud.IsOpen || IntroCutsceneController.IsPlaying || InteriorRoomController.ActiveRoom != null;

            if (p != null && !p.IsDead && !blockedByUi)
            {
                float dist = Vector2.Distance(p.transform.position, transform.position);
                inRange = dist <= interactRadius + 0.35f;

                // Optional direct Left-Click within range
                Mouse mouse = Mouse.current;
                Camera cam = Camera.main;
                if (inRange && mouse != null && cam != null && mouse.leftButton.wasPressedThisFrame &&
                    (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject()))
                {
                    Vector3 wp = cam.ScreenToWorldPoint(mouse.position.ReadValue());
                    if (Vector2.Distance(wp, transform.position + new Vector3(0f, 0.45f, 0f)) <= 0.85f)
                    {
                        Interact(p);
                    }
                }
            }

            if (_badgeTf != null)
            {
                bool show = inRange && !blockedByUi;
                if (_badgeTf.gameObject.activeSelf != show)
                    _badgeTf.gameObject.SetActive(show);

                if (show)
                {
                    float bob = Mathf.Sin(Time.time * 4.0f + transform.position.x * 0.4f) * 0.045f;
                    float shakeX = 0f;
                    if (_shakeTimer > 0f)
                    {
                        _shakeTimer = Mathf.Max(0f, _shakeTimer - Time.deltaTime);
                        shakeX = Mathf.Sin(_shakeTimer * 75f) * 0.07f;
                    }
                    _badgeTf.localPosition = _badgeBaseLocalPos + new Vector3(shakeX, bob, 0f);
                }
            }
        }

        public bool CanInteract(ArenPlayerController player)
        {
            if (player == null || player.IsDead) return false;
            if (InteriorRoomController.IsAnyTransitioning || InteriorRoomController.ActiveRoom != null) return false;
            if (EscMenuHud.IsMenuOpen || DialogueBoxHud.IsDialogueOpen || SaveSlotMenuHud.IsMenuOpen ||
                Map1AEconomyHud.IsOpen || IntroCutsceneController.IsPlaying) return false;
            return true;
        }

        public string GetInteractPrompt() => promptLabel;

        public void Interact(ArenPlayerController player)
        {
            if (!CanInteract(player)) return;
            if ((Time.unscaledTime - _lastRattleUnscaled) < 0.45f) return;
            _lastRattleUnscaled = Time.unscaledTime;
            _shakeTimer = 0.24f;

            PlayLockRattleSfx();
            EscMenuHud.ShowToast(lockedMessage, 2.5f);
        }

        private static void PlayLockRattleSfx()
        {
            if (GameAudioManager.Instance != null)
            {
                GameAudioManager.Instance.PlayWorldSfx(WorldSfxId.LockRattle, 0.85f, 0.94f, 1.06f);
                return;
            }
            if (_sfxSource == null)
            {
                GameObject go = new GameObject("[LockedDoorAudio]");
                DontDestroyOnLoad(go);
                _sfxSource = go.AddComponent<AudioSource>();
                _sfxSource.playOnAwake = false;
                _sfxSource.spatialBlend = 0f;
            }
            if (_lockRattleClip == null)
            {
                const int sr = 22050;
                const float dur = 0.24f;
                int n = Mathf.RoundToInt(sr * dur);
                float[] data = new float[n];
                System.Random rng = new System.Random(409);
                for (int i = 0; i < n; i++)
                {
                    float t = (float)i / sr;
                    // Soft double iron-latch clack + muted oak thud
                    float clack1 = Mathf.Exp(-Mathf.Abs(t - 0.03f) * 95f) * (Mathf.Sin(2f * Mathf.PI * 520f * t) * 0.5f + Mathf.Sin(2f * Mathf.PI * 1180f * t) * 0.35f);
                    float clack2 = Mathf.Exp(-Mathf.Abs(t - 0.12f) * 85f) * (Mathf.Sin(2f * Mathf.PI * 410f * t) * 0.55f + Mathf.Sin(2f * Mathf.PI * 940f * t) * 0.30f);
                    float wood = Mathf.Exp(-t * 22f) * Mathf.Sin(2f * Mathf.PI * 145f * t) * 0.30f;
                    float grain = (float)(rng.NextDouble() * 2.0 - 1.0) * (Mathf.Exp(-Mathf.Abs(t - 0.03f) * 110f) + Mathf.Exp(-Mathf.Abs(t - 0.12f) * 110f)) * 0.14f;
                    data[i] = Mathf.Clamp((clack1 + clack2 + wood + grain) * 0.55f, -0.9f, 0.9f);
                }
                _lockRattleClip = AudioClip.Create("sfx_door_lock_rattle", n, 1, sr, false);
                _lockRattleClip.SetData(data, 0);
            }

            float vol = GameAudioManager.Instance != null
                ? GameAudioManager.Instance.MasterVolume * GameAudioManager.Instance.SfxVolume * 0.62f
                : 0.50f;
            _sfxSource.pitch = Random.Range(0.94f, 1.06f);
            _sfxSource.PlayOneShot(_lockRattleClip, Mathf.Clamp01(vol));
        }

        private static Sprite GetOrCreateLockBadgeSprite()
        {
            if (_lockBadgeSprite != null) return _lockBadgeSprite;
            const int w = 12;
            const int h = 14;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };

            string[] art =
            {
                "....KKKK....",
                "...KSSSSK...",
                "..KSSKKSSK..",
                "..KSK..KSK..",
                "..KSK..KSK..",
                ".KKKKKKKKKK.",
                ".KGGGGGGGGK.",
                ".KGGKKKKGGK.",
                ".KGGBKKBGGK.",
                ".KGGKKKKGGK.",
                ".KGGGBBGGGK.",
                ".KBBBBBBBBK.",
                "..KKKKKKKK..",
                "............"
            };
            Color ink = new Color(0.14f, 0.10f, 0.08f, 1f);
            Color steel = new Color(0.74f, 0.78f, 0.84f, 1f);
            Color gold = new Color(0.92f, 0.74f, 0.34f, 1f);
            Color bronze = new Color(0.64f, 0.45f, 0.20f, 1f);

            for (int r = 0; r < h; r++)
            {
                string row = art[h - 1 - r];
                for (int c = 0; c < w; c++)
                {
                    char ch = row[c];
                    Color col = ch == 'K' ? ink : (ch == 'S' ? steel : (ch == 'G' ? gold : (ch == 'B' ? bronze : Color.clear)));
                    tex.SetPixel(c, r, col);
                }
            }
            tex.Apply(false, true);
            _lockBadgeSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 24f);
            return _lockBadgeSprite;
        }
    }
}
