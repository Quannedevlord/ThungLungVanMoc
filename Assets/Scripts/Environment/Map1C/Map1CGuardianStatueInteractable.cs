using ThungLungVanMoc.Player;
using ThungLungVanMoc.UI;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ThungLungVanMoc.Systems
{
    /// <summary>
    /// Attached to Map 1C's courtyard Guardian Statue (processed from Docs/Ref/guardian_statue_ref.png).
    /// - Supports lightweight [E] Quan sát lore inspection hinting at the Map 1D Boss ahead.
    /// - When 4/4 Void Seals break, reveals 3 very faint crisp cyan-violet shimmer accents nestled
    ///   at the exact visor, chest core, and shield rune coordinates + a soft low-intensity Light2D.
    /// ZERO neon glare; ZERO ??/??= on UnityEngine.Object.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Map1CGuardianStatueInteractable : MonoBehaviour, IPlayerInteractable
    {
        [Header("Exact Pixel-Aligned Rune Shimmer Offsets (relative to BottomCenter pivot 0.5, 0.04)")]
        [SerializeField] private Vector3 visorLocalPos = new Vector3(-0.078f, 2.284f, 0f);
        [SerializeField] private Vector3 chestLocalPos = new Vector3(-0.062f, 1.659f, 0f);
        [SerializeField] private Vector3 shieldLocalPos = new Vector3(-0.688f, 1.252f, 0f);
        [SerializeField] private float interactRadius = 2.05f;

        private SpriteRenderer _visorSr;
        private SpriteRenderer _chestSr;
        private SpriteRenderer _shieldSr;
        private Light2D _awakeLight;
        private bool _awakened;
        private bool _playerInRange;
        private float _animTime;
        private GUIStyle _promptStyle;

        private void Awake()
        {
            BuildShimmerNodes();
            SetAwakenedVisual(false);
        }

        private void BuildShimmerNodes()
        {
            Map1CAssetLibrary lib = Map1CAssetLibrary.LoadOptional();
            Sprite sp = (lib != null && lib.softSparkDiamond != null)
                ? lib.softSparkDiamond
                : EnemyVfxFactory.PixelDotSprite;
            Material mat = EnemyVfxFactory.UnlitSpriteMaterial;

            _visorSr = CreateShimmerNode("Statue_Glow_Visor", sp, mat, visorLocalPos, 0.16f);
            _chestSr = CreateShimmerNode("Statue_Glow_ChestCore", sp, mat, chestLocalPos, 0.24f);
            _shieldSr = CreateShimmerNode("Statue_Glow_ShieldRune", sp, mat, shieldLocalPos, 0.26f);

            Transform existingL = transform.Find("Statue_AwakenLight2D");
            GameObject lGo = existingL != null ? existingL.gameObject : new GameObject("Statue_AwakenLight2D");
            if (existingL == null) lGo.transform.SetParent(transform, false);
            lGo.transform.localPosition = new Vector3(-0.06f, 1.65f, 0f);
            _awakeLight = lGo.GetComponent<Light2D>();
            if (_awakeLight == null) _awakeLight = lGo.AddComponent<Light2D>();
            _awakeLight.lightType = Light2D.LightType.Point;
            _awakeLight.color = new Color(0.45f, 0.78f, 0.90f, 1f);
            _awakeLight.intensity = 0f;
            _awakeLight.pointLightInnerRadius = 0.20f;
            _awakeLight.pointLightOuterRadius = 2.40f;
            _awakeLight.falloffIntensity = 0.72f;
        }

        private SpriteRenderer CreateShimmerNode(string nodeName, Sprite sp, Material mat, Vector3 localPos, float scale)
        {
            Transform existing = transform.Find(nodeName);
            GameObject go = existing != null ? existing.gameObject : new GameObject(nodeName);
            if (existing == null) go.transform.SetParent(transform, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = new Vector3(scale, scale, 1f);
            SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
            if (sr == null) sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.sharedMaterial = mat;
            sr.sortingLayerName = "Y_Sorted";
            sr.sortingOrder = 2;
            sr.color = Color.clear;
            return sr;
        }

        public void SetAwakenedVisual(bool awakened)
        {
            _awakened = awakened;
            if (!awakened)
            {
                if (_visorSr != null) _visorSr.color = Color.clear;
                if (_chestSr != null) _chestSr.color = Color.clear;
                if (_shieldSr != null) _shieldSr.color = Color.clear;
                if (_awakeLight != null) _awakeLight.intensity = 0f;
            }
        }

        private void Update()
        {
            if (!Application.isPlaying) return;

            ArenPlayerController p = ArenPlayerController.Instance;
            _playerInRange = p != null && !p.IsDead &&
                             Vector2.Distance(p.transform.position, transform.position + new Vector3(0f, 0.35f, 0f)) <= interactRadius;

            if (!_awakened) return;
            _animTime += Time.deltaTime;
            float breathe = 0.72f + 0.28f * Mathf.Sin(_animTime * 1.9f);
            float pulse = 0.78f + 0.22f * Mathf.Sin(_animTime * 2.4f + 1.1f);

            if (_visorSr != null)
                _visorSr.color = new Color(0.35f, 0.83f, 0.83f, 0.56f * breathe);
            if (_chestSr != null)
                _chestSr.color = new Color(0.45f, 0.72f, 0.94f, 0.46f * pulse);
            if (_shieldSr != null)
                _shieldSr.color = new Color(0.42f, 0.25f, 0.72f, 0.44f * breathe);
            if (_awakeLight != null)
                _awakeLight.intensity = 0.26f * breathe;
        }

        public bool CanInteract(ArenPlayerController player) =>
            !EscMenuHud.IsMenuOpen && !DialogueBoxHud.IsDialogueOpen && !DialogueBoxHud.RecentlyClosed &&
            !SaveSlotMenuHud.IsMenuOpen && !Map1CTempleGateController.IsPlayingCutscene && !Map1CTempleGateController.IsAnyModalOpen;

        public string GetInteractPrompt() => "[E] Quan sát";

        public void Interact(ArenPlayerController player)
        {
            if (!CanInteract(player)) return;
            bool unlocked = PlayerProgressState.HasInstance && PlayerProgressState.Instance.Map1CAllSealsBroken;
            string line = unlocked
                ? "Bức tượng Hộ Vệ Cổ Điện dường như đang rung khẽ... Lõi ngực và đôi mắt sau mũ giáp ánh lên tia lam lạnh — Cổng Đền phía Bắc đã mở lối đến trước mặt ngài."
                : "Bức tượng Hộ Vệ Cổ Điện khắc hình hiệp sĩ hai sừng canh giữ Cổng Đền — lõi ngực và chiếc khiên cổ như đang ẩn chứa một luồng khí lạnh...";

            SpriteRenderer sr = GetComponent<SpriteRenderer>();
            DialogueBoxHud.Show(new DialogueSession
            {
                speakerName = "Tượng Hộ Vệ Cổ Điện",
                speakerTitle = "Tàn Tích Cổng Đền (Chương 1)",
                portraitSprite = sr != null ? sr.sprite : null,
                lines = new[] { line }
            });
        }

        private void OnGUI()
        {
            if (!Application.isPlaying || !_playerInRange || EscMenuHud.IsMenuOpen || DialogueBoxHud.IsDialogueOpen ||
                SaveSlotMenuHud.IsMenuOpen || Map1CTempleGateController.IsPlayingCutscene)
                return;

            if (_promptStyle == null)
            {
                _promptStyle = new GUIStyle(GUI.skin.box)
                {
                    font = GameFontProvider.UiBoldFont,
                    fontSize = 16,
                    fontStyle = FontStyle.Normal,
                    alignment = TextAnchor.MiddleCenter
                };
                _promptStyle.normal.textColor = new Color(0.95f, 0.90f, 0.78f, 1f);
            }
            const float w = 180f;
            const float h = 32f;
            GUI.Box(new Rect((Screen.width - w) * 0.5f, Screen.height - 76f, w, h), "[E] Quan sát", _promptStyle);
        }
    }
}
