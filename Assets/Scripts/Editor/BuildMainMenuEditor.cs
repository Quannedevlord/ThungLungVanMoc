using System;
using System.Collections.Generic;
using ThungLungVanMoc.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Video;

namespace ThungLungVanMoc.EditorTools
{
    /// <summary>
    /// Builds Assets/Scenes/MainMenu.unity using Assets/Sprites/Environment/Backgrounds/BG game.png
    /// and a cohesive 9-sliced medieval pixel-art uGUI hierarchy (Title, Continue/NewGame/Settings/Quit,
    /// 3-tab Settings panel, Confirm New Game dialog, InputSystemUIInputModule, and Chapter 1 BGM).
    /// Also registers MainMenu.unity at index 0 in EditorBuildSettings.
    /// Menu: ThungLungVanMoc/0. Build Main Menu Scene
    /// </summary>
    public static class BuildMainMenuEditor
    {
        private const string MenuScenePath = "Assets/Scenes/MainMenu.unity";
        private const string BgPath = "Assets/Sprites/Environment/Backgrounds/BG game.png";
        private const string BgVideoPath = "Assets/Video/ThungLungVanMoc_MainMenu_Loop.mp4";
        private const string UiAtlasPath = "Assets/Sprites/UI/MainMenu/ui_medieval_menu_atlas.png";
        private const string ScrimPath = "Assets/Sprites/UI/MainMenu/ui_left_scrim_grad.png";

        // Shared medieval color tokens (kept in one place for easy restyling)
        private static readonly Color ColGoldSun = new Color(1.00f, 0.89f, 0.52f, 1f);
        private static readonly Color ColIvory = new Color(0.99f, 0.96f, 0.88f, 1f);
        private static readonly Color ColCream = new Color(0.94f, 0.90f, 0.80f, 1f);
        private static readonly Color ColMuted = new Color(0.76f, 0.72f, 0.65f, 0.92f);
        private static readonly Color ColInk = new Color(0.08f, 0.05f, 0.10f, 0.94f);
        private static readonly Color ColKeyBg = new Color(0.22f, 0.18f, 0.28f, 0.94f);

        private static Dictionary<string, Sprite> _uiSprites;
        private static Font _displayFont;
        private static Font _uiBoldFont;
        private static Font _uiBodyFont;

        [MenuItem("ThungLungVanMoc/0. Build Main Menu Scene", priority = 0)]
        public static void BuildMainMenuScene()
        {
            // Preserve any unsaved user edits in currently open scenes before creating MainMenu!
            EditorSceneManager.SaveOpenScenes();

            EnsureScrimTextureAsset();
            EnsureUiAtlasSliced();
            _uiSprites = LoadSheetSprites(UiAtlasPath);
            _displayFont = GameFontSetupEditor.EnsureFontConfigured() ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _uiBoldFont = AssetDatabase.LoadAssetAtPath<Font>(GameFontSetupEditor.UiBoldFontPath) ?? _displayFont;
            _uiBodyFont = AssetDatabase.LoadAssetAtPath<Font>(GameFontSetupEditor.UiBodyFontPath) ?? _uiBoldFont;

            Sprite bgSprite = LoadFirstSprite(BgPath);
            Sprite scrimSprite = LoadFirstSprite(ScrimPath);
            if (bgSprite == null)
            {
                Debug.LogError($"[BuildMainMenuEditor] Khong tim thay sprite background tai: {BgPath}");
                return;
            }

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. Main Camera (clean sky backdrop color matching BG game.png)
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            Camera cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.16f, 0.42f, 0.72f, 1f);
            camGo.AddComponent<AudioListener>();
            UniversalAdditionalCameraData camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = false;

            // 2. Single EventSystem with New Input System UI Module (Project uses activeInputHandler = 1)
            GameObject esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();

            // 3. Persistent Chapter 1 Audio Manager (plays Map 1A peaceful daytime BGM on MainMenu)
            Chapter1AudioSetupEditor.AttachAudioSystemToActiveScene();

            // 4. Root Canvas (1920x1080 ScaleWithScreenSize, Match 0.5)
            GameObject canvasGo = new GameObject("MainMenuCanvas");
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = true;
            canvas.sortingOrder = 10;

            UnityEngine.UI.CanvasScaler scaler = canvasGo.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<UnityEngine.UI.GraphicRaycaster>();
            MainMenuController controller = canvasGo.AddComponent<MainMenuController>();

            // =========================================================================
            // LAYER 1: Full-Screen Background (BG game.png) + Left Scrim + Ambient Motes
            // =========================================================================
            RectTransform bgRoot = CreateFullStretch(canvasGo.transform, "BackgroundLayer");

            GameObject bgArtGo = new GameObject("BackgroundArt");
            bgArtGo.transform.SetParent(bgRoot, false);
            RectTransform bgArtRt = bgArtGo.AddComponent<RectTransform>();
            StretchRect(bgArtRt);
            UnityEngine.UI.Image bgImg = bgArtGo.AddComponent<UnityEngine.UI.Image>();
            bgImg.sprite = bgSprite;
            bgImg.color = Color.white;
            bgImg.raycastTarget = false;
            UnityEngine.UI.AspectRatioFitter arf = bgArtGo.AddComponent<UnityEngine.UI.AspectRatioFitter>();
            arf.aspectMode = UnityEngine.UI.AspectRatioFitter.AspectMode.EnvelopeParent;
            arf.aspectRatio = bgSprite.rect.width / Mathf.Max(1f, bgSprite.rect.height);

            // Looping Main Menu Video Background (plays seamlessly over static fallback art, audio muted so GameAudioManager owns BGM)
            VideoClip bgVideoClip = AssetDatabase.LoadAssetAtPath<VideoClip>(BgVideoPath);
            if (bgVideoClip != null)
            {
                GameObject bgVidGo = new GameObject("BackgroundVideo");
                bgVidGo.transform.SetParent(bgRoot, false);
                RectTransform bgVidRt = bgVidGo.AddComponent<RectTransform>();
                StretchRect(bgVidRt);
                UnityEngine.UI.RawImage vidRaw = bgVidGo.AddComponent<UnityEngine.UI.RawImage>();
                vidRaw.color = new Color(1f, 1f, 1f, 0f);
                vidRaw.raycastTarget = false;
                UnityEngine.UI.AspectRatioFitter vidArf = bgVidGo.AddComponent<UnityEngine.UI.AspectRatioFitter>();
                vidArf.aspectMode = UnityEngine.UI.AspectRatioFitter.AspectMode.EnvelopeParent;
                vidArf.aspectRatio = bgVideoClip.height > 0 ? (float)bgVideoClip.width / bgVideoClip.height : (16f / 9f);
                VideoPlayer vp = bgVidGo.AddComponent<VideoPlayer>();
                vp.playOnAwake = false;
                vp.isLooping = true;
                vp.clip = bgVideoClip;
                vp.audioOutputMode = VideoAudioOutputMode.None;
                vp.renderMode = VideoRenderMode.RenderTexture;
                MainMenuVideoBackground vidCtrl = bgVidGo.AddComponent<MainMenuVideoBackground>();
                vidCtrl.Configure(bgVideoClip, vidRaw, vidArf, vp);
            }

            // Soft left-side atmospheric scrim so title & buttons pop cleanly over bright sky without dimming the Great Oak
            GameObject scrimGo = new GameObject("LeftReadabilityScrim");
            scrimGo.transform.SetParent(bgRoot, false);
            RectTransform scrimRt = scrimGo.AddComponent<RectTransform>();
            scrimRt.anchorMin = new Vector2(0f, 0f);
            scrimRt.anchorMax = new Vector2(0.58f, 1f);
            scrimRt.offsetMin = Vector2.zero;
            scrimRt.offsetMax = Vector2.zero;
            UnityEngine.UI.Image scrimImg = scrimGo.AddComponent<UnityEngine.UI.Image>();
            scrimImg.sprite = scrimSprite;
            scrimImg.color = Color.white;
            scrimImg.raycastTarget = false;

            RectTransform motesRt = CreateFullStretch(bgRoot, "AmbientMotes");

            // =========================================================================
            // LAYER 2: Left-Side Title Crest & Main Navigation Column (clears village windmill below!)
            // =========================================================================
            GameObject mainColGo = new GameObject("MainColumn");
            mainColGo.transform.SetParent(canvasGo.transform, false);
            RectTransform mainColRt = mainColGo.AddComponent<RectTransform>();
            mainColRt.anchorMin = new Vector2(0f, 1f);
            mainColRt.anchorMax = new Vector2(0f, 1f);
            mainColRt.pivot = new Vector2(0f, 1f);
            mainColRt.anchoredPosition = new Vector2(88f, -64f);
            mainColRt.sizeDelta = new Vector2(560f, 640f);
            CanvasGroup mainColGroup = mainColGo.AddComponent<CanvasGroup>();

            UnityEngine.UI.VerticalLayoutGroup mainVlg = mainColGo.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            mainVlg.childAlignment = TextAnchor.UpperLeft;
            mainVlg.spacing = 22f;
            mainVlg.childControlWidth = true;
            mainVlg.childControlHeight = false;
            mainVlg.childForceExpandWidth = false;
            mainVlg.childForceExpandHeight = false;

            // 2a. Title Crest Block
            GameObject titleBlock = new GameObject("TitleBlock");
            titleBlock.transform.SetParent(mainColRt, false);
            RectTransform titleRt = titleBlock.AddComponent<RectTransform>();
            titleRt.sizeDelta = new Vector2(560f, 232f);
            UnityEngine.UI.LayoutElement titleLe = titleBlock.AddComponent<UnityEngine.UI.LayoutElement>();
            titleLe.preferredWidth = 560f;
            titleLe.preferredHeight = 232f;

            UnityEngine.UI.Text chapterTag = CreateText(titleBlock.transform, "ChapterSubtitle",
                "CHƯƠNG I  ·  LÀNG MỘC KHÊ", 24, FontStyle.Normal, ColGoldSun, TextAnchor.MiddleLeft);
            SetTopLeftRect(chapterTag.rectTransform, 4f, 0f, 520f, 32f);

            UnityEngine.UI.Text titleText = CreateText(titleBlock.transform, "GameTitle",
                "THUNG LŨNG\nVẠN MỘC", 70, FontStyle.Bold, ColIvory, TextAnchor.UpperLeft,
                outlineDist: 2.2f, shadowDist: 4.0f);
            titleText.lineSpacing = 1.02f;
            SetTopLeftRect(titleText.rectTransform, 0f, 32f, 580f, 160f);

            GameObject ornGo = new GameObject("TitleOrnament");
            ornGo.transform.SetParent(titleBlock.transform, false);
            UnityEngine.UI.Image ornImg = ornGo.AddComponent<UnityEngine.UI.Image>();
            ornImg.sprite = GetUiSprite("ui_title_ornament");
            ornImg.preserveAspect = true;
            ornImg.raycastTarget = false;
            SetTopLeftRect(ornImg.rectTransform, 0f, 190f, 424f, 40f);

            // 2b. Primary 4-Button Stack (Tiếp tục, Chơi mới, Cài đặt, Thoát)
            GameObject btnStack = new GameObject("MenuButtonsStack");
            btnStack.transform.SetParent(mainColRt, false);
            RectTransform btnStackRt = btnStack.AddComponent<RectTransform>();
            btnStackRt.sizeDelta = new Vector2(436f, 354f);
            UnityEngine.UI.LayoutElement stackLe = btnStack.AddComponent<UnityEngine.UI.LayoutElement>();
            stackLe.preferredWidth = 436f;
            stackLe.preferredHeight = 354f;

            UnityEngine.UI.VerticalLayoutGroup btnVlg = btnStack.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            btnVlg.childAlignment = TextAnchor.UpperLeft;
            btnVlg.spacing = 14f;
            btnVlg.childControlWidth = true;
            btnVlg.childControlHeight = false;
            btnVlg.childForceExpandWidth = false;
            btnVlg.childForceExpandHeight = false;

            UnityEngine.UI.Button continueBtn = CreateMainMenuButton(btnStackRt, "ContinueButton",
                "TIẾP TỤC", "Chưa có dữ liệu lưu", "icon_continue", out UnityEngine.UI.Text continueSubText);
            UnityEngine.UI.Button newGameBtn = CreateMainMenuButton(btnStackRt, "NewGameButton",
                "CHƠI MỚI", null, "icon_play", out _);
            UnityEngine.UI.Button settingsBtn = CreateMainMenuButton(btnStackRt, "SettingsButton",
                "CÀI ĐẶT", null, "icon_settings", out _);
            UnityEngine.UI.Button quitBtn = CreateMainMenuButton(btnStackRt, "QuitButton",
                "THOÁT", null, "icon_quit", out _, isBackAction: true);

            // =========================================================================
            // LAYER 3: Bottom Safe-Area Info Bar (dark-oak pills ensure >8:1 contrast over bright flowers!)
            // =========================================================================
            GameObject bottomBar = new GameObject("BottomInfoBar");
            bottomBar.transform.SetParent(canvasGo.transform, false);
            RectTransform botRt = bottomBar.AddComponent<RectTransform>();
            botRt.anchorMin = new Vector2(0f, 0f);
            botRt.anchorMax = new Vector2(1f, 0f);
            botRt.pivot = new Vector2(0.5f, 0f);
            botRt.anchoredPosition = new Vector2(0f, 18f);
            botRt.sizeDelta = new Vector2(-80f, 42f);

            CreateBottomPill(botRt, "VersionPill", "v1.0  ·  Thung Lũng Vạn Mộc", alignRight: false, width: 320f);
            CreateBottomPill(botRt, "NavHintPill", "↑↓ Di chuyển   ·   Enter Xác nhận   ·   Esc Quay lại", alignRight: true, width: 540f);

            // =========================================================================
            // LAYER 4: Modal Backdrop (dims background & traps pointer clicks)
            // =========================================================================
            GameObject backdropGo = new GameObject("ModalBackdrop");
            backdropGo.transform.SetParent(canvasGo.transform, false);
            RectTransform backdropRt = backdropGo.AddComponent<RectTransform>();
            StretchRect(backdropRt);
            UnityEngine.UI.Image backdropImg = backdropGo.AddComponent<UnityEngine.UI.Image>();
            backdropImg.color = new Color(0.04f, 0.04f, 0.08f, 0.76f);
            backdropImg.raycastTarget = true;
            backdropGo.SetActive(false);

            // =========================================================================
            // LAYER 5: Settings Modal Panel (1380x780, 3 Tabs: Âm thanh / Hiển thị / Trò chơi)
            // =========================================================================
            SettingsRefs setRefs = BuildSettingsPanel(canvasGo.transform);

            // =========================================================================
            // LAYER 6: Confirm New Game Modal Dialog (660x320)
            // =========================================================================
            ConfirmRefs confirmRefs = BuildConfirmNewGameDialog(canvasGo.transform);

            // =========================================================================
            // LAYER 7: Smooth Scene Fade Curtain (topmost)
            // =========================================================================
            GameObject fadeGo = new GameObject("FadeCurtain");
            fadeGo.transform.SetParent(canvasGo.transform, false);
            RectTransform fadeRt = fadeGo.AddComponent<RectTransform>();
            StretchRect(fadeRt);
            UnityEngine.UI.Image fadeImg = fadeGo.AddComponent<UnityEngine.UI.Image>();
            fadeImg.color = new Color(0.04f, 0.04f, 0.07f, 1f);
            fadeImg.raycastTarget = false;
            CanvasGroup fadeGroup = fadeGo.AddComponent<CanvasGroup>();
            fadeGroup.alpha = 0f;
            fadeGroup.interactable = false;
            fadeGroup.blocksRaycasts = false;

            // Wire all SerializedFields on MainMenuController cleanly
            SerializedObject so = new SerializedObject(controller);
            so.FindProperty("mainColumnGroup").objectReferenceValue = mainColGroup;
            so.FindProperty("modalBackdrop").objectReferenceValue = backdropGo;
            so.FindProperty("settingsPanel").objectReferenceValue = setRefs.panelGo;
            so.FindProperty("confirmNewGamePanel").objectReferenceValue = confirmRefs.panelGo;
            so.FindProperty("fadeCurtainGroup").objectReferenceValue = fadeGroup;

            so.FindProperty("continueButton").objectReferenceValue = continueBtn;
            so.FindProperty("continueSubLabel").objectReferenceValue = continueSubText;
            so.FindProperty("newGameButton").objectReferenceValue = newGameBtn;
            so.FindProperty("settingsButton").objectReferenceValue = settingsBtn;
            so.FindProperty("quitButton").objectReferenceValue = quitBtn;

            so.FindProperty("confirmStartButton").objectReferenceValue = confirmRefs.startBtn;
            so.FindProperty("confirmCancelButton").objectReferenceValue = confirmRefs.cancelBtn;

            so.FindProperty("tabAudioButton").objectReferenceValue = setRefs.tabAudioBtn;
            so.FindProperty("tabDisplayButton").objectReferenceValue = setRefs.tabDisplayBtn;
            so.FindProperty("tabGameplayButton").objectReferenceValue = setRefs.tabGameplayBtn;
            so.FindProperty("tabAudioPage").objectReferenceValue = setRefs.pageAudio;
            so.FindProperty("tabDisplayPage").objectReferenceValue = setRefs.pageDisplay;
            so.FindProperty("tabGameplayPage").objectReferenceValue = setRefs.pageGameplay;
            so.FindProperty("tabActiveSprite").objectReferenceValue = GetUiSprite("ui_tab_active");
            so.FindProperty("tabInactiveSprite").objectReferenceValue = GetUiSprite("ui_tab_inactive");

            so.FindProperty("masterVolumeSlider").objectReferenceValue = setRefs.masterSlider;
            so.FindProperty("masterVolumeValueText").objectReferenceValue = setRefs.masterValText;
            so.FindProperty("bgmVolumeSlider").objectReferenceValue = setRefs.bgmSlider;
            so.FindProperty("bgmVolumeValueText").objectReferenceValue = setRefs.bgmValText;
            so.FindProperty("sfxVolumeSlider").objectReferenceValue = setRefs.sfxSlider;
            so.FindProperty("sfxVolumeValueText").objectReferenceValue = setRefs.sfxValText;
            so.FindProperty("masterMuteToggle").objectReferenceValue = setRefs.masterMuteToggle;
            so.FindProperty("muteUnfocusedToggle").objectReferenceValue = setRefs.muteUnfocusedToggle;

            so.FindProperty("displayModePrevButton").objectReferenceValue = setRefs.displayModePrev;
            so.FindProperty("displayModeNextButton").objectReferenceValue = setRefs.displayModeNext;
            so.FindProperty("displayModeValueText").objectReferenceValue = setRefs.displayModeVal;
            so.FindProperty("resolutionPrevButton").objectReferenceValue = setRefs.resPrev;
            so.FindProperty("resolutionNextButton").objectReferenceValue = setRefs.resNext;
            so.FindProperty("resolutionValueText").objectReferenceValue = setRefs.resVal;
            so.FindProperty("vsyncToggle").objectReferenceValue = setRefs.vsyncToggle;
            so.FindProperty("fpsPrevButton").objectReferenceValue = setRefs.fpsPrev;
            so.FindProperty("fpsNextButton").objectReferenceValue = setRefs.fpsNext;
            so.FindProperty("fpsValueText").objectReferenceValue = setRefs.fpsVal;
            so.FindProperty("qualityPrevButton").objectReferenceValue = setRefs.qualityPrev;
            so.FindProperty("qualityNextButton").objectReferenceValue = setRefs.qualityNext;
            so.FindProperty("qualityValueText").objectReferenceValue = setRefs.qualityVal;

            so.FindProperty("shakePrevButton").objectReferenceValue = setRefs.shakePrev;
            so.FindProperty("shakeNextButton").objectReferenceValue = setRefs.shakeNext;
            so.FindProperty("shakeValueText").objectReferenceValue = setRefs.shakeVal;
            so.FindProperty("damageNumbersToggle").objectReferenceValue = setRefs.dmgToggle;
            so.FindProperty("clockHudToggle").objectReferenceValue = setRefs.clockToggle;

            so.FindProperty("resetDefaultsButton").objectReferenceValue = setRefs.resetBtn;
            so.FindProperty("closeSettingsButton").objectReferenceValue = setRefs.closeBtn;

            so.FindProperty("backgroundArtRect").objectReferenceValue = bgArtRt;
            so.FindProperty("motesContainer").objectReferenceValue = motesRt;
            so.ApplyModifiedPropertiesWithoutUndo();

            EnsureFolderPath("Assets/Scenes");
            EditorSceneManager.MarkSceneDirty(scene);
            bool saved = EditorSceneManager.SaveScene(scene, MenuScenePath);
            RegisterMainMenuInBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[BuildMainMenuEditor] Built MainMenu scene: {MenuScenePath} | saved={saved}");
        }

        // =========================================================================
        // Settings Panel Builder
        // =========================================================================

        private struct SettingsRefs
        {
            public GameObject panelGo;
            public UnityEngine.UI.Button tabAudioBtn, tabDisplayBtn, tabGameplayBtn;
            public GameObject pageAudio, pageDisplay, pageGameplay;
            public UnityEngine.UI.Slider masterSlider, bgmSlider, sfxSlider;
            public UnityEngine.UI.Text masterValText, bgmValText, sfxValText;
            public UnityEngine.UI.Toggle masterMuteToggle, muteUnfocusedToggle;
            public UnityEngine.UI.Button displayModePrev, displayModeNext, resPrev, resNext, fpsPrev, fpsNext, qualityPrev, qualityNext;
            public UnityEngine.UI.Text displayModeVal, resVal, fpsVal, qualityVal;
            public UnityEngine.UI.Toggle vsyncToggle;
            public UnityEngine.UI.Button shakePrev, shakeNext;
            public UnityEngine.UI.Text shakeVal;
            public UnityEngine.UI.Toggle dmgToggle, clockToggle;
            public UnityEngine.UI.Button resetBtn, closeBtn;
        }

        private static SettingsRefs BuildSettingsPanel(Transform canvasParent)
        {
            SettingsRefs r = new SettingsRefs();

            GameObject panel = new GameObject("SettingsPanel");
            panel.transform.SetParent(canvasParent, false);
            RectTransform prt = panel.AddComponent<RectTransform>();
            prt.anchorMin = new Vector2(0.5f, 0.5f);
            prt.anchorMax = new Vector2(0.5f, 0.5f);
            prt.pivot = new Vector2(0.5f, 0.5f);
            prt.anchoredPosition = Vector2.zero;
            prt.sizeDelta = new Vector2(1380f, 800f);

            UnityEngine.UI.Image pImg = panel.AddComponent<UnityEngine.UI.Image>();
            pImg.sprite = GetUiSprite("ui_panel_dark");
            pImg.type = UnityEngine.UI.Image.Type.Sliced;
            pImg.pixelsPerUnitMultiplier = 0.5f;
            pImg.color = Color.white;
            pImg.raycastTarget = true;

            // Header bar (y = 28..96 from top)
            GameObject header = CreatePanelRow(panel.transform, "SettingsHeader", 44f, 28f, -44f, 68f, stretchTop: true);
            CreateIcon(header.transform, "HeaderGearIcon", "icon_settings", 0f, 12f, 44f, 44f);
            UnityEngine.UI.Text hdrTitle = CreateText(header.transform, "HeaderTitle", "CÀI ĐẶT", 38, FontStyle.Bold, ColGoldSun, TextAnchor.MiddleLeft, 2.0f, 3.0f);
            SetTopLeftRect(hdrTitle.rectTransform, 58f, 6f, 420f, 56f);

            UnityEngine.UI.Text hdrHint = CreateText(header.transform, "HeaderHint", "Mọi thiết lập được lưu tự động", 18, FontStyle.Normal, ColMuted, TextAnchor.MiddleRight);
            hdrHint.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            hdrHint.rectTransform.anchorMax = new Vector2(1f, 1f);
            hdrHint.rectTransform.offsetMin = Vector2.zero;
            hdrHint.rectTransform.offsetMax = Vector2.zero;

            // Tab bar (y = 108..168 from top)
            GameObject tabBar = CreatePanelRow(panel.transform, "SettingsTabBar", 44f, 108f, -44f, 60f, stretchTop: true);
            UnityEngine.UI.HorizontalLayoutGroup tabHlg = tabBar.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            tabHlg.spacing = 16f;
            tabHlg.childControlWidth = true;
            tabHlg.childControlHeight = true;
            tabHlg.childForceExpandWidth = true;
            tabHlg.childForceExpandHeight = true;

            r.tabAudioBtn = CreateTabButton(tabBar.transform, "TabAudioButton", "Âm thanh", "icon_audio", true);
            r.tabDisplayBtn = CreateTabButton(tabBar.transform, "TabDisplayButton", "Hiển thị", "icon_display", false);
            r.tabGameplayBtn = CreateTabButton(tabBar.transform, "TabGameplayButton", "Trò chơi & Điều khiển", "icon_gameplay", false);

            // Inner Content Inset Box (fills y = 182..682)
            GameObject contentBox = new GameObject("SettingsContentInset");
            contentBox.transform.SetParent(panel.transform, false);
            RectTransform cbrt = contentBox.AddComponent<RectTransform>();
            cbrt.anchorMin = new Vector2(0f, 0f);
            cbrt.anchorMax = new Vector2(1f, 1f);
            cbrt.offsetMin = new Vector2(44f, 108f);
            cbrt.offsetMax = new Vector2(-44f, -182f);
            UnityEngine.UI.Image cbImg = contentBox.AddComponent<UnityEngine.UI.Image>();
            cbImg.sprite = GetUiSprite("ui_panel_inset");
            cbImg.type = UnityEngine.UI.Image.Type.Sliced;
            cbImg.pixelsPerUnitMultiplier = 0.5f;
            cbImg.raycastTarget = false;

            // --- TAB 1: AUDIO PAGE ---
            r.pageAudio = CreateSettingsPage(contentBox.transform, "Page_Audio", 16f);
            BuildSliderRow(r.pageAudio.transform, "Row_MasterVolume", "Âm lượng tổng",
                "Điều chỉnh toàn bộ nhạc nền và hiệu ứng trong game", out r.masterSlider, out r.masterValText);
            BuildSliderRow(r.pageAudio.transform, "Row_BgmVolume", "Nhạc nền (BGM)",
                "Nhạc theo bản đồ và chu kỳ Ngày / Đêm tại Làng Mộc Khê", out r.bgmSlider, out r.bgmValText);
            BuildSliderRow(r.pageAudio.transform, "Row_SfxVolume", "Hiệu ứng âm thanh (SFX)",
                "Tiếng bước chân theo bề mặt, chém kiếm, lướt né và menu", out r.sfxSlider, out r.sfxValText);
            r.masterMuteToggle = BuildToggleRow(r.pageAudio.transform, "Row_MasterMute", "Tắt toàn bộ âm thanh",
                "Tắt nhanh mọi nguồn phát âm thanh đầu ra");
            r.muteUnfocusedToggle = BuildToggleRow(r.pageAudio.transform, "Row_MuteUnfocused", "Tắt âm khi ẩn cửa sổ",
                "Tự động tắt tiếng khi bạn chuyển sang cửa sổ ứng dụng khác");

            // --- TAB 2: DISPLAY PAGE ---
            r.pageDisplay = CreateSettingsPage(contentBox.transform, "Page_Display", 16f);
            BuildStepperRow(r.pageDisplay.transform, "Row_DisplayMode", "Chế độ màn hình",
                "Toàn màn hình, Không viền (Borderless) hoặc Cửa sổ", out r.displayModePrev, out r.displayModeNext, out r.displayModeVal);
            BuildStepperRow(r.pageDisplay.transform, "Row_Resolution", "Độ phân giải",
                "Kích thước khung hình khi chạy bản game độc lập", out r.resPrev, out r.resNext, out r.resVal);
            r.vsyncToggle = BuildToggleRow(r.pageDisplay.transform, "Row_VSync", "Đồng bộ dọc (V-Sync)",
                "Giảm xé hình và giữ chuyển động mượt theo tần số quét");
            BuildStepperRow(r.pageDisplay.transform, "Row_FpsLimit", "Giới hạn khung hình (FPS)",
                "Giới hạn tốc độ khung hình tối đa khi tắt V-Sync", out r.fpsPrev, out r.fpsNext, out r.fpsVal);
            BuildStepperRow(r.pageDisplay.transform, "Row_Quality", "Chất lượng đồ họa",
                "Mức độ chi tiết xử lý ánh sáng và hiệu ứng URP 2D", out r.qualityPrev, out r.qualityNext, out r.qualityVal);
            r.pageDisplay.SetActive(false);

            // --- TAB 3: GAMEPLAY & CONTROLS PAGE (Two Balanced Columns) ---
            r.pageGameplay = new GameObject("Page_Gameplay");
            r.pageGameplay.transform.SetParent(contentBox.transform, false);
            RectTransform gprt = r.pageGameplay.AddComponent<RectTransform>();
            gprt.anchorMin = Vector2.zero;
            gprt.anchorMax = Vector2.one;
            gprt.offsetMin = new Vector2(28f, 24f);
            gprt.offsetMax = new Vector2(-28f, -24f);

            UnityEngine.UI.HorizontalLayoutGroup gpHlg = r.pageGameplay.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            gpHlg.spacing = 28f;
            gpHlg.childControlWidth = true;
            gpHlg.childControlHeight = true;
            gpHlg.childForceExpandWidth = false;
            gpHlg.childForceExpandHeight = true;

            // Left column: Gameplay options
            GameObject gpLeft = new GameObject("GameplayOptionsColumn");
            gpLeft.transform.SetParent(gprt, false);
            gpLeft.AddComponent<RectTransform>();
            UnityEngine.UI.LayoutElement gpLeftLe = gpLeft.AddComponent<UnityEngine.UI.LayoutElement>();
            gpLeftLe.flexibleWidth = 1.15f;
            UnityEngine.UI.VerticalLayoutGroup gpLeftVlg = gpLeft.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            gpLeftVlg.spacing = 18f;
            gpLeftVlg.childAlignment = TextAnchor.UpperLeft;
            gpLeftVlg.childControlWidth = true;
            gpLeftVlg.childControlHeight = false;
            gpLeftVlg.childForceExpandWidth = true;
            gpLeftVlg.childForceExpandHeight = false;

            BuildStepperRow(gpLeft.transform, "Row_ScreenShake", "Rung màn hình",
                "Cường độ rung camera khi tung đòn đánh trúng quái", out r.shakePrev, out r.shakeNext, out r.shakeVal, compact: true);
            r.dmgToggle = BuildToggleRow(gpLeft.transform, "Row_DamageNumbers", "Hiện số sát thương",
                "Hiển thị số sát thương và tổng combo trên đầu quái", compact: true);
            r.clockToggle = BuildToggleRow(gpLeft.transform, "Row_ClockHud", "Hiện đồng hồ Ngày / Đêm",
                "Hiển thị khung thời gian Sáng / Trưa / Chiều / Tối ở góc phải", compact: true);

            // Balanced tip card aligning bottom edge of left column with Controls card on right
            GameObject tipCard = new GameObject("GameplayTipCard");
            tipCard.transform.SetParent(gpLeft.transform, false);
            tipCard.AddComponent<RectTransform>().sizeDelta = new Vector2(0f, 88f);
            UnityEngine.UI.LayoutElement tipLe = tipCard.AddComponent<UnityEngine.UI.LayoutElement>();
            tipLe.preferredHeight = 88f;
            UnityEngine.UI.Image tipBg = tipCard.AddComponent<UnityEngine.UI.Image>();
            tipBg.color = new Color(0.86f, 0.70f, 0.32f, 0.085f);
            tipBg.raycastTarget = false;
            UnityEngine.UI.Outline tipOl = tipCard.AddComponent<UnityEngine.UI.Outline>();
            tipOl.effectColor = new Color(0.76f, 0.60f, 0.28f, 0.42f);
            tipOl.effectDistance = new Vector2(1.5f, -1.5f);

            UnityEngine.UI.Text tipTxt = CreateText(tipCard.transform, "TipText",
                "Mẹo phiêu lưu: Tiến trình chơi tự động lưu mỗi khi bạn vào hoặc chuyển bản đồ. Nhấn phím E để rút Kiếm Cổ tại Rừng Kiếm Cổ (Map 1B).",
                16, FontStyle.Normal, ColCream, TextAnchor.MiddleLeft, 1.0f, 1.0f);
            tipTxt.horizontalOverflow = HorizontalWrapMode.Wrap;
            tipTxt.verticalOverflow = VerticalWrapMode.Truncate;
            tipTxt.lineSpacing = 1.25f;
            tipTxt.rectTransform.anchorMin = Vector2.zero;
            tipTxt.rectTransform.anchorMax = Vector2.one;
            tipTxt.rectTransform.offsetMin = new Vector2(18f, 10f);
            tipTxt.rectTransform.offsetMax = new Vector2(-18f, -10f);

            // Right column: Controls Cheat-Sheet Card
            GameObject gpRight = new GameObject("ControlsReferenceCard");
            gpRight.transform.SetParent(gprt, false);
            gpRight.AddComponent<RectTransform>();
            UnityEngine.UI.LayoutElement gpRightLe = gpRight.AddComponent<UnityEngine.UI.LayoutElement>();
            gpRightLe.flexibleWidth = 0.95f;
            UnityEngine.UI.Image ctrlBg = gpRight.AddComponent<UnityEngine.UI.Image>();
            ctrlBg.sprite = GetUiSprite("ui_panel_inset");
            ctrlBg.type = UnityEngine.UI.Image.Type.Sliced;
            ctrlBg.pixelsPerUnitMultiplier = 0.5f;
            ctrlBg.color = new Color(0.86f, 0.84f, 0.92f, 1f);
            ctrlBg.raycastTarget = false;

            UnityEngine.UI.VerticalLayoutGroup ctrlVlg = gpRight.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            ctrlVlg.padding = new RectOffset(22, 22, 18, 18);
            ctrlVlg.spacing = 10f;
            ctrlVlg.childAlignment = TextAnchor.UpperLeft;
            ctrlVlg.childControlWidth = true;
            ctrlVlg.childControlHeight = false;
            ctrlVlg.childForceExpandWidth = true;
            ctrlVlg.childForceExpandHeight = false;

            UnityEngine.UI.Text ctrlHdr = CreateText(gpRight.transform, "ControlsTitle", "BẢNG PHÍM ĐIỀU KHIỂN", 22, FontStyle.Bold, ColGoldSun, TextAnchor.MiddleLeft);
            UnityEngine.UI.LayoutElement ctrlHdrLe = ctrlHdr.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
            ctrlHdrLe.preferredHeight = 32f;

            // Crisp golden divider hairline beneath Controls heading
            GameObject ctrlDiv = new GameObject("ControlsDivider");
            ctrlDiv.transform.SetParent(gpRight.transform, false);
            ctrlDiv.AddComponent<RectTransform>().sizeDelta = new Vector2(0f, 2f);
            UnityEngine.UI.LayoutElement divLe = ctrlDiv.AddComponent<UnityEngine.UI.LayoutElement>();
            divLe.preferredHeight = 2f;
            UnityEngine.UI.Image divImg = ctrlDiv.AddComponent<UnityEngine.UI.Image>();
            divImg.color = new Color(0.84f, 0.68f, 0.34f, 0.55f);
            divImg.raycastTarget = false;

            (string key, string desc)[] binds =
            {
                ("W A S D / ↑↓←→", "Di chuyển 8 hướng"),
                ("Shift", "Chạy nhanh"),
                ("Space", "Lướt né (Dash)"),
                ("Chuột trái / J", "Chém kiếm (sau khi nhặt kiếm)"),
                ("E", "Tương tác / Nói chuyện"),
                ("F5 – F8 / F9", "Chuyển Sáng-Tối / Dừng giờ"),
                ("Esc", "Đóng bảng cài đặt / Quay lại")
            };
            for (int i = 0; i < binds.Length; i++)
            {
                BuildKeybindLine(gpRight.transform, $"KeybindRow_{i}", binds[i].key, binds[i].desc);
            }
            r.pageGameplay.SetActive(false);

            // Footer Bar (bottom 86px of panel)
            GameObject footer = new GameObject("SettingsFooter");
            footer.transform.SetParent(panel.transform, false);
            RectTransform frt = footer.AddComponent<RectTransform>();
            frt.anchorMin = new Vector2(0f, 0f);
            frt.anchorMax = new Vector2(1f, 0f);
            frt.pivot = new Vector2(0.5f, 0f);
            frt.anchoredPosition = new Vector2(0f, 24f);
            frt.sizeDelta = new Vector2(-88f, 64f);

            r.resetBtn = CreateActionButton(footer.transform, "ResetDefaultsButton", "Khôi phục mặc định", 280f, 58f, isBackAction: false);
            RectTransform resetRt = (RectTransform)r.resetBtn.transform;
            resetRt.anchorMin = new Vector2(0f, 0.5f);
            resetRt.anchorMax = new Vector2(0f, 0.5f);
            resetRt.pivot = new Vector2(0f, 0.5f);
            resetRt.anchoredPosition = Vector2.zero;

            r.closeBtn = CreateActionButton(footer.transform, "CloseSettingsButton", "Lưu & Đóng", 240f, 58f, isBackAction: true);
            RectTransform closeRt = (RectTransform)r.closeBtn.transform;
            closeRt.anchorMin = new Vector2(1f, 0.5f);
            closeRt.anchorMax = new Vector2(1f, 0.5f);
            closeRt.pivot = new Vector2(1f, 0.5f);
            closeRt.anchoredPosition = Vector2.zero;

            panel.SetActive(false);
            r.panelGo = panel;
            return r;
        }

        private struct ConfirmRefs
        {
            public GameObject panelGo;
            public UnityEngine.UI.Button startBtn, cancelBtn;
        }

        private static ConfirmRefs BuildConfirmNewGameDialog(Transform canvasParent)
        {
            GameObject panel = new GameObject("ConfirmNewGamePanel");
            panel.transform.SetParent(canvasParent, false);
            RectTransform prt = panel.AddComponent<RectTransform>();
            prt.anchorMin = new Vector2(0.5f, 0.5f);
            prt.anchorMax = new Vector2(0.5f, 0.5f);
            prt.pivot = new Vector2(0.5f, 0.5f);
            prt.sizeDelta = new Vector2(680f, 320f);

            UnityEngine.UI.Image pImg = panel.AddComponent<UnityEngine.UI.Image>();
            pImg.sprite = GetUiSprite("ui_panel_dark");
            pImg.type = UnityEngine.UI.Image.Type.Sliced;
            pImg.pixelsPerUnitMultiplier = 0.5f;
            pImg.raycastTarget = true;

            UnityEngine.UI.Text heading = CreateText(panel.transform, "ConfirmTitle", "BẮT ĐẦU HÀNH TRÌNH MỚI?", 30, FontStyle.Bold, ColGoldSun, TextAnchor.MiddleCenter, 2.0f, 3.0f);
            heading.rectTransform.anchorMin = new Vector2(0f, 1f);
            heading.rectTransform.anchorMax = new Vector2(1f, 1f);
            heading.rectTransform.pivot = new Vector2(0.5f, 1f);
            heading.rectTransform.anchoredPosition = new Vector2(0f, -34f);
            heading.rectTransform.sizeDelta = new Vector2(-64f, 44f);

            UnityEngine.UI.Text body = CreateText(panel.transform, "ConfirmBody",
                "Tiến trình đã lưu trước đó sẽ được thay thế bằng lượt chơi mới từ Làng Mộc Khê. Bạn có chắc muốn tiếp tục?",
                21, FontStyle.Normal, ColCream, TextAnchor.MiddleCenter);
            body.horizontalOverflow = HorizontalWrapMode.Wrap;
            body.verticalOverflow = VerticalWrapMode.Overflow;
            body.lineSpacing = 1.25f;
            body.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            body.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            body.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            body.rectTransform.anchoredPosition = new Vector2(0f, 8f);
            body.rectTransform.sizeDelta = new Vector2(-88f, 96f);

            GameObject row = new GameObject("ConfirmButtonRow");
            row.transform.SetParent(panel.transform, false);
            RectTransform rowRt = row.AddComponent<RectTransform>();
            rowRt.anchorMin = new Vector2(0.5f, 0f);
            rowRt.anchorMax = new Vector2(0.5f, 0f);
            rowRt.pivot = new Vector2(0.5f, 0f);
            rowRt.anchoredPosition = new Vector2(0f, 34f);
            rowRt.sizeDelta = new Vector2(520f, 62f);

            UnityEngine.UI.HorizontalLayoutGroup hlg = row.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            hlg.spacing = 24f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            UnityEngine.UI.Button startBtn = CreateActionButton(row.transform, "ConfirmStartButton", "Bắt đầu mới", 240f, 60f, isBackAction: false);
            UnityEngine.UI.Button cancelBtn = CreateActionButton(row.transform, "ConfirmCancelButton", "Quay lại", 240f, 60f, isBackAction: true);

            panel.SetActive(false);
            return new ConfirmRefs { panelGo = panel, startBtn = startBtn, cancelBtn = cancelBtn };
        }

        // =========================================================================
        // Reusable Medieval Widget Factories
        // =========================================================================

        private static UnityEngine.UI.Button CreateMainMenuButton(
            Transform parent, string name, string title, string subtitle, string iconKey,
            out UnityEngine.UI.Text subLabelOut, bool isBackAction = false)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(436f, 76f);

            UnityEngine.UI.LayoutElement le = go.AddComponent<UnityEngine.UI.LayoutElement>();
            le.preferredWidth = 436f;
            le.preferredHeight = 76f;

            UnityEngine.UI.Image bg = go.AddComponent<UnityEngine.UI.Image>();
            bg.sprite = GetUiSprite("ui_btn_normal");
            bg.type = UnityEngine.UI.Image.Type.Sliced;
            bg.pixelsPerUnitMultiplier = 0.5f;
            bg.raycastTarget = true;

            UnityEngine.UI.Button btn = go.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = bg;
            btn.transition = UnityEngine.UI.Selectable.Transition.None; // Driven crisply by MenuButtonStyleFX

            // Left gold chevron indicator (visible on hover / gamepad focus)
            GameObject chevGo = CreateIcon(go.transform, "SelectIndicator", "icon_chev_r", 14f, 0f, 22f, 22f, centerY: true);
            chevGo.SetActive(false);

            // Button icon
            GameObject iconGo = CreateIcon(go.transform, "ButtonIcon", iconKey, 46f, 0f, 34f, 34f, centerY: true);
            UnityEngine.UI.Image iconImg = iconGo.GetComponent<UnityEngine.UI.Image>();

            // Primary Vietnamese label
            UnityEngine.UI.Text mainLbl = CreateText(go.transform, "Label", title, 28, FontStyle.Bold, ColCream, TextAnchor.MiddleLeft, 1.8f, 2.2f);
            mainLbl.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            mainLbl.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            mainLbl.rectTransform.pivot = new Vector2(0f, 0.5f);
            mainLbl.rectTransform.offsetMin = new Vector2(96f, subtitle != null ? -4f : -22f);
            mainLbl.rectTransform.offsetMax = new Vector2(-24f, subtitle != null ? 32f : 22f);

            subLabelOut = null;
            if (subtitle != null)
            {
                subLabelOut = CreateText(go.transform, "SubLabel", subtitle, 16, FontStyle.Normal, ColMuted, TextAnchor.MiddleLeft, 1.2f, 1.2f);
                subLabelOut.rectTransform.anchorMin = new Vector2(0f, 0.5f);
                subLabelOut.rectTransform.anchorMax = new Vector2(1f, 0.5f);
                subLabelOut.rectTransform.pivot = new Vector2(0f, 0.5f);
                subLabelOut.rectTransform.offsetMin = new Vector2(96f, -30f);
                subLabelOut.rectTransform.offsetMax = new Vector2(-24f, -4f);
            }

            MenuButtonStyleFX fx = go.AddComponent<MenuButtonStyleFX>();
            fx.Configure(
                GetUiSprite("ui_btn_normal"), GetUiSprite("ui_btn_hover"),
                GetUiSprite("ui_btn_pressed"), GetUiSprite("ui_btn_disabled"),
                bg, mainLbl, subLabelOut, iconImg, chevGo, isBackAction);

            return btn;
        }

        private static UnityEngine.UI.Button CreateTabButton(Transform parent, string name, string label, string iconKey, bool active)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();

            UnityEngine.UI.Image bg = go.AddComponent<UnityEngine.UI.Image>();
            bg.sprite = GetUiSprite(active ? "ui_tab_active" : "ui_tab_inactive");
            bg.type = UnityEngine.UI.Image.Type.Sliced;
            bg.pixelsPerUnitMultiplier = 0.5f;
            bg.raycastTarget = true;

            UnityEngine.UI.Button btn = go.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = bg;
            btn.transition = UnityEngine.UI.Selectable.Transition.ColorTint;
            UnityEngine.UI.ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.08f, 1.04f, 0.96f, 1f);
            cb.selectedColor = new Color(1.10f, 1.05f, 0.94f, 1f);
            cb.pressedColor = new Color(0.88f, 0.84f, 0.78f, 1f);
            btn.colors = cb;

            UnityEngine.UI.HorizontalLayoutGroup hlg = go.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.spacing = 12f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            GameObject iconGo = new GameObject("TabIcon");
            iconGo.transform.SetParent(go.transform, false);
            RectTransform irt = iconGo.AddComponent<RectTransform>();
            irt.sizeDelta = new Vector2(30f, 30f);
            UnityEngine.UI.LayoutElement iconLe = iconGo.AddComponent<UnityEngine.UI.LayoutElement>();
            iconLe.preferredWidth = 30f;
            iconLe.preferredHeight = 30f;
            UnityEngine.UI.Image iImg = iconGo.AddComponent<UnityEngine.UI.Image>();
            iImg.sprite = GetUiSprite(iconKey);
            iImg.preserveAspect = true;
            iImg.raycastTarget = false;

            UnityEngine.UI.Text lbl = CreateText(go.transform, "TabLabel", label, 23, FontStyle.Bold, active ? ColIvory : ColMuted, TextAnchor.MiddleLeft);
            lbl.rectTransform.sizeDelta = new Vector2(0f, 40f);
            UnityEngine.UI.LayoutElement lblLe = lbl.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
            lblLe.preferredHeight = 40f;

            return btn;
        }

        private static UnityEngine.UI.Button CreateActionButton(Transform parent, string name, string label, float width, float height, bool isBackAction)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(width, height);

            UnityEngine.UI.Image bg = go.AddComponent<UnityEngine.UI.Image>();
            bg.sprite = GetUiSprite("ui_btn_normal");
            bg.type = UnityEngine.UI.Image.Type.Sliced;
            bg.pixelsPerUnitMultiplier = 0.5f;
            bg.raycastTarget = true;

            UnityEngine.UI.Button btn = go.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = bg;
            btn.transition = UnityEngine.UI.Selectable.Transition.None;

            UnityEngine.UI.Text lbl = CreateText(go.transform, "Label", label, 22, FontStyle.Bold, ColCream, TextAnchor.MiddleCenter, 1.5f, 2.0f);
            StretchRect(lbl.rectTransform);

            MenuButtonStyleFX fx = go.AddComponent<MenuButtonStyleFX>();
            fx.Configure(GetUiSprite("ui_btn_normal"), GetUiSprite("ui_btn_hover"),
                GetUiSprite("ui_btn_pressed"), GetUiSprite("ui_btn_disabled"),
                bg, lbl, null, null, null, isBackAction);

            return btn;
        }

        private static GameObject CreateSettingsPage(Transform parent, string name, float spacing)
        {
            GameObject page = new GameObject(name);
            page.transform.SetParent(parent, false);
            RectTransform rt = page.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(32f, 24f);
            rt.offsetMax = new Vector2(-32f, -24f);

            UnityEngine.UI.VerticalLayoutGroup vlg = page.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            vlg.spacing = spacing;
            vlg.childAlignment = TextAnchor.UpperLeft;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            return page;
        }

        private static GameObject BuildSettingRowShell(Transform parent, string name, string title, string desc, float height, out Transform rightSlot, float textSplitX = 0.56f)
        {
            GameObject row = new GameObject(name);
            row.transform.SetParent(parent, false);
            row.AddComponent<RectTransform>().sizeDelta = new Vector2(0f, height);
            UnityEngine.UI.LayoutElement le = row.AddComponent<UnityEngine.UI.LayoutElement>();
            le.preferredHeight = height;

            UnityEngine.UI.Image rowBg = row.AddComponent<UnityEngine.UI.Image>();
            rowBg.color = new Color(1f, 0.96f, 0.88f, 0.045f);
            rowBg.raycastTarget = false;

            UnityEngine.UI.Text titleTxt = CreateText(row.transform, "Title", title, 23, FontStyle.Bold, ColIvory, TextAnchor.MiddleLeft);
            titleTxt.horizontalOverflow = HorizontalWrapMode.Wrap;
            titleTxt.rectTransform.anchorMin = new Vector2(0f, 0.54f);
            titleTxt.rectTransform.anchorMax = new Vector2(textSplitX, 1f);
            titleTxt.rectTransform.offsetMin = new Vector2(20f, 0f);
            titleTxt.rectTransform.offsetMax = new Vector2(-12f, -6f);

            UnityEngine.UI.Text descTxt = CreateText(row.transform, "Description", desc, 16, FontStyle.Normal, ColMuted, TextAnchor.UpperLeft, 1.0f, 1.0f);
            descTxt.horizontalOverflow = HorizontalWrapMode.Wrap;
            descTxt.verticalOverflow = VerticalWrapMode.Truncate;
            descTxt.lineSpacing = 1.15f;
            descTxt.rectTransform.anchorMin = new Vector2(0f, 0f);
            descTxt.rectTransform.anchorMax = new Vector2(textSplitX, 0.54f);
            descTxt.rectTransform.offsetMin = new Vector2(20f, 6f);
            descTxt.rectTransform.offsetMax = new Vector2(-12f, -2f);

            GameObject slot = new GameObject("ControlSlot");
            slot.transform.SetParent(row.transform, false);
            RectTransform srt = slot.AddComponent<RectTransform>();
            srt.anchorMin = new Vector2(textSplitX, 0f);
            srt.anchorMax = new Vector2(1f, 1f);
            srt.offsetMin = new Vector2(10f, 8f);
            srt.offsetMax = new Vector2(-18f, -8f);
            rightSlot = slot.transform;
            return row;
        }

        private static void BuildSliderRow(Transform parent, string name, string title, string desc,
            out UnityEngine.UI.Slider sliderOut, out UnityEngine.UI.Text valueTextOut)
        {
            BuildSettingRowShell(parent, name, title, desc, 78f, out Transform slot);

            GameObject sliderGo = new GameObject("Slider");
            sliderGo.transform.SetParent(slot, false);
            RectTransform srt = sliderGo.AddComponent<RectTransform>();
            srt.anchorMin = new Vector2(0f, 0.5f);
            srt.anchorMax = new Vector2(1f, 0.5f);
            srt.pivot = new Vector2(0f, 0.5f);
            srt.offsetMin = new Vector2(0f, -18f);
            srt.offsetMax = new Vector2(-104f, 18f);

            UnityEngine.UI.Slider slider = sliderGo.AddComponent<UnityEngine.UI.Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.wholeNumbers = false;

            // Track background
            GameObject bgGo = new GameObject("Background");
            bgGo.transform.SetParent(sliderGo.transform, false);
            RectTransform bgRt = bgGo.AddComponent<RectTransform>();
            bgRt.anchorMin = new Vector2(0f, 0.25f);
            bgRt.anchorMax = new Vector2(1f, 0.75f);
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;
            UnityEngine.UI.Image bgImg = bgGo.AddComponent<UnityEngine.UI.Image>();
            bgImg.sprite = GetUiSprite("ui_slider_track");
            bgImg.type = UnityEngine.UI.Image.Type.Sliced;
            bgImg.pixelsPerUnitMultiplier = 0.5f;

            // Fill Area
            GameObject fillArea = new GameObject("Fill Area");
            fillArea.transform.SetParent(sliderGo.transform, false);
            RectTransform faRt = fillArea.AddComponent<RectTransform>();
            faRt.anchorMin = new Vector2(0f, 0.25f);
            faRt.anchorMax = new Vector2(1f, 0.75f);
            faRt.offsetMin = new Vector2(4f, 0f);
            faRt.offsetMax = new Vector2(-4f, 0f);

            GameObject fillGo = new GameObject("Fill");
            fillGo.transform.SetParent(fillArea.transform, false);
            RectTransform fillRt = fillGo.AddComponent<RectTransform>();
            StretchRect(fillRt);
            UnityEngine.UI.Image fillImg = fillGo.AddComponent<UnityEngine.UI.Image>();
            fillImg.sprite = GetUiSprite("ui_slider_fill");
            fillImg.type = UnityEngine.UI.Image.Type.Sliced;
            fillImg.pixelsPerUnitMultiplier = 0.5f;
            fillImg.raycastTarget = false;

            // Handle Slide Area
            GameObject handleArea = new GameObject("Handle Slide Area");
            handleArea.transform.SetParent(sliderGo.transform, false);
            RectTransform haRt = handleArea.AddComponent<RectTransform>();
            haRt.anchorMin = Vector2.zero;
            haRt.anchorMax = Vector2.one;
            haRt.offsetMin = new Vector2(16f, 0f);
            haRt.offsetMax = new Vector2(-16f, 0f);

            GameObject handleGo = new GameObject("Handle");
            handleGo.transform.SetParent(handleArea.transform, false);
            RectTransform handleRt = handleGo.AddComponent<RectTransform>();
            handleRt.sizeDelta = new Vector2(36f, 36f);
            UnityEngine.UI.Image handleImg = handleGo.AddComponent<UnityEngine.UI.Image>();
            handleImg.sprite = GetUiSprite("ui_slider_knob");
            handleImg.preserveAspect = true;

            slider.fillRect = fillRt;
            slider.handleRect = handleRt;
            slider.targetGraphic = handleImg;
            slider.direction = UnityEngine.UI.Slider.Direction.LeftToRight;

            // Percentage readout on right
            UnityEngine.UI.Text valTxt = CreateText(slot, "ValueLabel", "100%", 22, FontStyle.Bold, ColGoldSun, TextAnchor.MiddleRight);
            valTxt.rectTransform.anchorMin = new Vector2(1f, 0f);
            valTxt.rectTransform.anchorMax = new Vector2(1f, 1f);
            valTxt.rectTransform.pivot = new Vector2(1f, 0.5f);
            valTxt.rectTransform.anchoredPosition = Vector2.zero;
            valTxt.rectTransform.sizeDelta = new Vector2(88f, 0f);

            sliderOut = slider;
            valueTextOut = valTxt;
        }

        private static UnityEngine.UI.Toggle BuildToggleRow(Transform parent, string name, string title, string desc, bool compact = false)
        {
            BuildSettingRowShell(parent, name, title, desc, compact ? 104f : 76f, out Transform slot, compact ? 0.78f : 0.56f);

            GameObject togGo = new GameObject("Toggle");
            togGo.transform.SetParent(slot, false);
            RectTransform trt = togGo.AddComponent<RectTransform>();
            trt.anchorMin = new Vector2(1f, 0.5f);
            trt.anchorMax = new Vector2(1f, 0.5f);
            trt.pivot = new Vector2(1f, 0.5f);
            trt.anchoredPosition = Vector2.zero;
            trt.sizeDelta = new Vector2(48f, 48f);

            UnityEngine.UI.Image offImg = togGo.AddComponent<UnityEngine.UI.Image>();
            offImg.sprite = GetUiSprite("ui_toggle_off");
            offImg.preserveAspect = true;
            offImg.raycastTarget = true;

            GameObject checkGo = new GameObject("Checkmark");
            checkGo.transform.SetParent(togGo.transform, false);
            RectTransform crt = checkGo.AddComponent<RectTransform>();
            StretchRect(crt);
            UnityEngine.UI.Image onImg = checkGo.AddComponent<UnityEngine.UI.Image>();
            onImg.sprite = GetUiSprite("ui_toggle_on");
            onImg.preserveAspect = true;
            onImg.raycastTarget = false;

            UnityEngine.UI.Toggle tog = togGo.AddComponent<UnityEngine.UI.Toggle>();
            tog.targetGraphic = offImg;
            tog.graphic = onImg;
            tog.isOn = true;
            return tog;
        }

        private static void BuildStepperRow(Transform parent, string name, string title, string desc,
            out UnityEngine.UI.Button prevOut, out UnityEngine.UI.Button nextOut, out UnityEngine.UI.Text valOut, bool compact = false)
        {
            BuildSettingRowShell(parent, name, title, desc, compact ? 108f : 76f, out Transform slot, compact ? 0.54f : 0.56f);

            float stepperW = compact ? 228f : 340f;
            GameObject box = new GameObject("Stepper");
            box.transform.SetParent(slot, false);
            RectTransform brt = box.AddComponent<RectTransform>();
            brt.anchorMin = new Vector2(1f, 0.5f);
            brt.anchorMax = new Vector2(1f, 0.5f);
            brt.pivot = new Vector2(1f, 0.5f);
            brt.anchoredPosition = Vector2.zero;
            brt.sizeDelta = new Vector2(stepperW, 50f);

            prevOut = CreateChevronButton(box.transform, "PrevButton", "icon_chev_l", isLeft: true);
            nextOut = CreateChevronButton(box.transform, "NextButton", "icon_chev_r", isLeft: false);

            GameObject valFrame = new GameObject("ValueFrame");
            valFrame.transform.SetParent(box.transform, false);
            RectTransform vfrt = valFrame.AddComponent<RectTransform>();
            vfrt.anchorMin = new Vector2(0f, 0f);
            vfrt.anchorMax = new Vector2(1f, 1f);
            vfrt.offsetMin = new Vector2(56f, 0f);
            vfrt.offsetMax = new Vector2(-56f, 0f);
            UnityEngine.UI.Image vfImg = valFrame.AddComponent<UnityEngine.UI.Image>();
            vfImg.sprite = GetUiSprite("ui_panel_inset");
            vfImg.type = UnityEngine.UI.Image.Type.Sliced;
            vfImg.pixelsPerUnitMultiplier = 0.5f;
            vfImg.raycastTarget = false;

            valOut = CreateText(valFrame.transform, "ValueText", "Giá trị", 20, FontStyle.Bold, ColGoldSun, TextAnchor.MiddleCenter);
            StretchRect(valOut.rectTransform);
        }

        private static UnityEngine.UI.Button CreateChevronButton(Transform parent, string name, string iconKey, bool isLeft)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(isLeft ? 0f : 1f, 0.5f);
            rt.anchorMax = new Vector2(isLeft ? 0f : 1f, 0.5f);
            rt.pivot = new Vector2(isLeft ? 0f : 1f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(48f, 48f);

            UnityEngine.UI.Image bg = go.AddComponent<UnityEngine.UI.Image>();
            bg.sprite = GetUiSprite("ui_btn_normal");
            bg.type = UnityEngine.UI.Image.Type.Sliced;
            bg.pixelsPerUnitMultiplier = 0.5f;
            bg.raycastTarget = true;

            UnityEngine.UI.Button btn = go.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = bg;
            btn.transition = UnityEngine.UI.Selectable.Transition.None;

            GameObject iconGo = new GameObject("Icon");
            iconGo.transform.SetParent(go.transform, false);
            RectTransform irt = iconGo.AddComponent<RectTransform>();
            irt.anchorMin = new Vector2(0.5f, 0.5f);
            irt.anchorMax = new Vector2(0.5f, 0.5f);
            irt.sizeDelta = new Vector2(24f, 24f);
            UnityEngine.UI.Image iImg = iconGo.AddComponent<UnityEngine.UI.Image>();
            iImg.sprite = GetUiSprite(iconKey);
            iImg.preserveAspect = true;
            iImg.raycastTarget = false;

            MenuButtonStyleFX fx = go.AddComponent<MenuButtonStyleFX>();
            fx.Configure(GetUiSprite("ui_btn_normal"), GetUiSprite("ui_btn_hover"),
                GetUiSprite("ui_btn_pressed"), GetUiSprite("ui_btn_disabled"),
                bg, null, null, iImg, null, backAction: false);

            return btn;
        }

        private static void BuildKeybindLine(Transform parent, string name, string keyCap, string actionDesc)
        {
            GameObject row = new GameObject(name);
            row.transform.SetParent(parent, false);
            row.AddComponent<RectTransform>().sizeDelta = new Vector2(0f, 38f);
            UnityEngine.UI.LayoutElement le = row.AddComponent<UnityEngine.UI.LayoutElement>();
            le.preferredHeight = 38f;

            // Keycap badge
            GameObject badge = new GameObject("KeyBadge");
            badge.transform.SetParent(row.transform, false);
            RectTransform brt = badge.AddComponent<RectTransform>();
            brt.anchorMin = new Vector2(0f, 0.5f);
            brt.anchorMax = new Vector2(0f, 0.5f);
            brt.pivot = new Vector2(0f, 0.5f);
            brt.sizeDelta = new Vector2(174f, 34f);
            UnityEngine.UI.Image bImg = badge.AddComponent<UnityEngine.UI.Image>();
            bImg.color = ColKeyBg;
            bImg.raycastTarget = false;

            UnityEngine.UI.Outline bOl = badge.AddComponent<UnityEngine.UI.Outline>();
            bOl.effectColor = new Color(0.72f, 0.56f, 0.28f, 0.75f);
            bOl.effectDistance = new Vector2(1.5f, -1.5f);

            UnityEngine.UI.Text keyTxt = CreateText(badge.transform, "KeyText", keyCap, 16, FontStyle.Bold, ColGoldSun, TextAnchor.MiddleCenter);
            StretchRect(keyTxt.rectTransform);

            UnityEngine.UI.Text descTxt = CreateText(row.transform, "ActionDesc", actionDesc, 18, FontStyle.Normal, ColCream, TextAnchor.MiddleLeft);
            descTxt.rectTransform.anchorMin = new Vector2(0f, 0f);
            descTxt.rectTransform.anchorMax = new Vector2(1f, 1f);
            descTxt.rectTransform.offsetMin = new Vector2(188f, 0f);
            descTxt.rectTransform.offsetMax = Vector2.zero;
        }

        private static void CreateBottomPill(Transform parent, string name, string text, bool alignRight, float width)
        {
            GameObject pill = new GameObject(name);
            pill.transform.SetParent(parent, false);
            RectTransform prt = pill.AddComponent<RectTransform>();
            prt.anchorMin = new Vector2(alignRight ? 1f : 0f, 0.5f);
            prt.anchorMax = new Vector2(alignRight ? 1f : 0f, 0.5f);
            prt.pivot = new Vector2(alignRight ? 1f : 0f, 0.5f);
            prt.anchoredPosition = Vector2.zero;
            prt.sizeDelta = new Vector2(width, 38f);

            UnityEngine.UI.Image bg = pill.AddComponent<UnityEngine.UI.Image>();
            bg.sprite = GetUiSprite("ui_panel_inset");
            bg.type = UnityEngine.UI.Image.Type.Sliced;
            bg.pixelsPerUnitMultiplier = 0.5f;
            bg.color = new Color(0.82f, 0.80f, 0.88f, 0.96f);
            bg.raycastTarget = false;

            UnityEngine.UI.Text lbl = CreateText(pill.transform, "Text", text, 17, FontStyle.Bold, ColIvory, TextAnchor.MiddleCenter, 1.3f, 1.5f);
            StretchRect(lbl.rectTransform);
        }

        // =========================================================================
        // Low-level RectTransform & Text Helpers
        // =========================================================================

        private static RectTransform CreateFullStretch(Transform parent, string name)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            StretchRect(rt);
            return rt;
        }

        private static GameObject CreatePanelRow(Transform parent, string name, float left, float top, float rightOffset, float height, bool stretchTop)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, stretchTop ? 1f : 0f);
            rt.anchorMax = new Vector2(1f, stretchTop ? 1f : 0f);
            rt.pivot = new Vector2(0.5f, stretchTop ? 1f : 0f);
            rt.offsetMin = new Vector2(left, stretchTop ? -(top + height) : top);
            rt.offsetMax = new Vector2(rightOffset, stretchTop ? -top : top + height);
            return go;
        }

        private static GameObject CreateIcon(Transform parent, string name, string key, float x, float y, float w, float h, bool centerY = false)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, centerY ? 0.5f : 1f);
            rt.anchorMax = new Vector2(0f, centerY ? 0.5f : 1f);
            rt.pivot = new Vector2(0f, centerY ? 0.5f : 1f);
            rt.anchoredPosition = new Vector2(x, centerY ? y : -y);
            rt.sizeDelta = new Vector2(w, h);
            UnityEngine.UI.Image img = go.AddComponent<UnityEngine.UI.Image>();
            img.sprite = GetUiSprite(key);
            img.preserveAspect = true;
            img.raycastTarget = false;
            return go;
        }

        private static UnityEngine.UI.Text CreateText(Transform parent, string name, string content,
            int fontSize, FontStyle style, Color color, TextAnchor align, float outlineDist = 1.4f, float shadowDist = 0f)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();

            CrispUiText txt = go.AddComponent<CrispUiText>();
            bool useDisplayHeavy = fontSize >= 28 || name == "GameTitle" || name == "SettingsTitle" || name == "ConfirmTitle";
            bool wantsBold = (style & FontStyle.Bold) != 0;

            Font chosenFont = useDisplayHeavy
                ? _displayFont
                : (wantsBold ? _uiBoldFont : _uiBodyFont);
            bool isRobotoFont = chosenFont != null && chosenFont.name.IndexOf("Roboto", StringComparison.OrdinalIgnoreCase) >= 0;

            txt.font = chosenFont;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.fontStyle = isRobotoFont ? ((style & FontStyle.Italic) != 0 ? FontStyle.Italic : FontStyle.Normal) : style;
            txt.color = color;
            txt.alignment = align;
            txt.horizontalOverflow = HorizontalWrapMode.Overflow;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.raycastTarget = false;

            // Giant main title gets a crisp dark outline + deep shadow to pop cleanly over sunlit sky clouds
            if (fontSize >= 56 && outlineDist > 0.01f)
            {
                UnityEngine.UI.Outline ol = go.AddComponent<UnityEngine.UI.Outline>();
                ol.effectColor = ColInk;
                ol.effectDistance = new Vector2(outlineDist, -outlineDist);
            }

            // Crisp drop shadow (no muddy 4-way outline on body/button text)
            float shDist = shadowDist > 0.01f ? shadowDist : (fontSize >= 28 ? 1.8f : (fontSize >= 22 ? 1.4f : 1.15f));
            UnityEngine.UI.Shadow uiShadow = go.AddComponent<UnityEngine.UI.Shadow>();
            uiShadow.effectColor = new Color(0.04f, 0.02f, 0.06f, 0.88f);
            uiShadow.effectDistance = new Vector2(shDist, -shDist);
            return txt;
        }

        private static void SetTopLeftRect(RectTransform rt, float x, float yFromTop, float w, float h)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -yFromTop);
            rt.sizeDelta = new Vector2(w, h);
        }

        private static void StretchRect(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        // =========================================================================
        // Sprite Slicing, Scrim Asset & Build Settings Registration
        // =========================================================================

        private static void EnsureScrimTextureAsset()
        {
            EnsureFolderPath("Assets/Sprites/UI/MainMenu");
            string fullPath = System.IO.Path.Combine(Application.dataPath, "Sprites/UI/MainMenu/ui_left_scrim_grad.png");
            if (!System.IO.File.Exists(fullPath))
            {
                const int w = 128, h = 4;
                Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                for (int x = 0; x < w; x++)
                {
                    float t = x / (float)(w - 1);
                    // Smooth falloff: rich readable twilight-forest tint on far left -> 0 alpha past midpoint
                    float a = Mathf.Pow(Mathf.Clamp01(1f - t), 1.75f) * 0.62f;
                    Color c = new Color(0.07f, 0.10f, 0.16f, a);
                    for (int y = 0; y < h; y++) tex.SetPixel(x, y, c);
                }
                tex.Apply();
                System.IO.File.WriteAllBytes(fullPath, tex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(ScrimPath, ImportAssetOptions.ForceUpdate);
            }

            TextureImporter imp = AssetImporter.GetAtPath(ScrimPath) as TextureImporter;
            if (imp != null)
            {
                bool dirty = false;
                if (imp.textureType != TextureImporterType.Sprite) { imp.textureType = TextureImporterType.Sprite; dirty = true; }
                if (imp.spriteImportMode != SpriteImportMode.Single) { imp.spriteImportMode = SpriteImportMode.Single; dirty = true; }
                if (imp.filterMode != FilterMode.Bilinear) { imp.filterMode = FilterMode.Bilinear; dirty = true; }
                if (imp.wrapMode != TextureWrapMode.Clamp) { imp.wrapMode = TextureWrapMode.Clamp; dirty = true; }
                if (imp.mipmapEnabled) { imp.mipmapEnabled = false; dirty = true; }
                if (imp.textureCompression != TextureImporterCompression.Uncompressed) { imp.textureCompression = TextureImporterCompression.Uncompressed; dirty = true; }
                if (dirty) imp.SaveAndReimport();
            }
        }

        private static void EnsureUiAtlasSliced()
        {
            if (AssetDatabase.LoadAssetAtPath<Texture2D>(UiAtlasPath) == null)
            {
                AssetDatabase.ImportAsset(UiAtlasPath, ImportAssetOptions.ForceUpdate);
            }
            TextureImporter imp = AssetImporter.GetAtPath(UiAtlasPath) as TextureImporter;
            if (imp == null) return;

            bool dirty = false;
            if (imp.textureType != TextureImporterType.Sprite) { imp.textureType = TextureImporterType.Sprite; dirty = true; }
            if (imp.spriteImportMode != SpriteImportMode.Multiple) { imp.spriteImportMode = SpriteImportMode.Multiple; dirty = true; }
            if (Mathf.Abs(imp.spritePixelsPerUnit - 100f) > 0.01f) { imp.spritePixelsPerUnit = 100f; dirty = true; }
            if (imp.filterMode != FilterMode.Point) { imp.filterMode = FilterMode.Point; dirty = true; }
            if (imp.textureCompression != TextureImporterCompression.Uncompressed) { imp.textureCompression = TextureImporterCompression.Uncompressed; dirty = true; }
            if (imp.mipmapEnabled) { imp.mipmapEnabled = false; dirty = true; }
            if (!imp.alphaIsTransparency) { imp.alphaIsTransparency = true; dirty = true; }
            if (imp.wrapMode != TextureWrapMode.Clamp) { imp.wrapMode = TextureWrapMode.Clamp; dirty = true; }
            if (imp.npotScale != TextureImporterNPOTScale.None) { imp.npotScale = TextureImporterNPOTScale.None; dirty = true; }
            if (dirty)
            {
                imp.SaveAndReimport();
                imp = AssetImporter.GetAtPath(UiAtlasPath) as TextureImporter;
                if (imp == null) return;
            }

            // Unity Texture coords are bottom-up (atlas height = 256 -> unityY = 256 - pilY - h)
            Vector4 b10 = new Vector4(10f, 10f, 10f, 10f);
            Vector4 b8 = new Vector4(8f, 8f, 8f, 8f);
            Vector4 b4 = new Vector4(4f, 4f, 4f, 4f);

            List<SpriteRect> rects = new List<SpriteRect>
            {
                MakeRect("ui_panel_dark",     0, 192, 64, 64, b10),
                MakeRect("ui_panel_inset",   64, 192, 64, 64, b8),
                MakeRect("ui_btn_normal",   128, 208, 96, 48, b10),
                MakeRect("ui_btn_hover",    224, 208, 96, 48, b10),
                MakeRect("ui_btn_pressed",  320, 208, 96, 48, b10),
                MakeRect("ui_btn_disabled", 416, 208, 96, 48, b10),

                MakeRect("ui_tab_active",     0, 156, 80, 36, b8),
                MakeRect("ui_tab_inactive",  80, 156, 80, 36, b8),
                MakeRect("ui_slider_track", 160, 176, 64, 16, b4),
                MakeRect("ui_slider_fill",  160, 156, 64, 16, b4),
                MakeRect("ui_slider_knob",  232, 168, 24, 24, Vector4.zero),
                MakeRect("ui_toggle_off",   264, 160, 32, 32, Vector4.zero),
                MakeRect("ui_toggle_on",    304, 160, 32, 32, Vector4.zero),
                MakeRect("ui_title_ornament", 0, 132, 192, 20, Vector4.zero),

                MakeRect("icon_play",         0,  96, 32, 32, Vector4.zero),
                MakeRect("icon_continue",    36,  96, 32, 32, Vector4.zero),
                MakeRect("icon_settings",    72,  96, 32, 32, Vector4.zero),
                MakeRect("icon_quit",       108,  96, 32, 32, Vector4.zero),
                MakeRect("icon_audio",      144,  96, 32, 32, Vector4.zero),
                MakeRect("icon_display",    180,  96, 32, 32, Vector4.zero),
                MakeRect("icon_gameplay",   216,  96, 32, 32, Vector4.zero),
                MakeRect("icon_chev_l",     252,  96, 32, 32, Vector4.zero),
                MakeRect("icon_chev_r",     288,  96, 32, 32, Vector4.zero),
            };

            SpriteDataProviderFactories factory = new SpriteDataProviderFactories();
            factory.Init();
            ISpriteEditorDataProvider dp = factory.GetSpriteEditorDataProviderFromObject(imp);
            if (dp == null) return;
            dp.InitSpriteEditorDataProvider();

            Dictionary<string, GUID> existingIds = new Dictionary<string, GUID>(StringComparer.Ordinal);
            SpriteRect[] existing = dp.GetSpriteRects();
            if (existing != null)
            {
                for (int i = 0; i < existing.Length; i++)
                    if (!string.IsNullOrEmpty(existing[i].name))
                        existingIds[existing[i].name] = existing[i].spriteID;
            }
            for (int i = 0; i < rects.Count; i++)
            {
                SpriteRect sr = rects[i];
                sr.spriteID = existingIds.TryGetValue(sr.name, out GUID id) && !id.Empty() ? id : GUID.Generate();
                rects[i] = sr;
            }

            dp.SetSpriteRects(rects.ToArray());
            ISpriteNameFileIdDataProvider nameId = dp.GetDataProvider<ISpriteNameFileIdDataProvider>();
            if (nameId != null)
            {
                List<SpriteNameFileIdPair> pairs = new List<SpriteNameFileIdPair>(rects.Count);
                for (int i = 0; i < rects.Count; i++)
                    pairs.Add(new SpriteNameFileIdPair(rects[i].name, rects[i].spriteID));
                nameId.SetNameFileIdPairs(pairs);
            }
            dp.Apply();
            imp.SaveAndReimport();
        }

        private static SpriteRect MakeRect(string name, float x, float y, float w, float h, Vector4 border)
        {
            return new SpriteRect
            {
                name = name,
                rect = new Rect(x, y, w, h),
                alignment = SpriteAlignment.Center,
                pivot = new Vector2(0.5f, 0.5f),
                border = border
            };
        }

        private static void RegisterMainMenuInBuildSettings()
        {
            List<EditorBuildSettingsScene> updated = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(MenuScenePath, true)
            };

            EditorBuildSettingsScene[] current = EditorBuildSettings.scenes;
            if (current != null)
            {
                for (int i = 0; i < current.Length; i++)
                {
                    if (string.Equals(current[i].path, MenuScenePath, StringComparison.OrdinalIgnoreCase))
                        continue;
                    updated.Add(current[i]);
                }
            }
            EditorBuildSettings.scenes = updated.ToArray();
        }

        private static Sprite GetUiSprite(string key)
        {
            if (_uiSprites != null && _uiSprites.TryGetValue(key, out Sprite sp)) return sp;
            return null;
        }

        private static Sprite LoadFirstSprite(string assetPath)
        {
            UnityEngine.Object[] all = AssetDatabase.LoadAllAssetsAtPath(assetPath);
            if (all != null)
            {
                for (int i = 0; i < all.Length; i++)
                    if (all[i] is Sprite s) return s;
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        private static Dictionary<string, Sprite> LoadSheetSprites(string assetPath)
        {
            Dictionary<string, Sprite> map = new Dictionary<string, Sprite>(StringComparer.Ordinal);
            UnityEngine.Object[] all = AssetDatabase.LoadAllAssetsAtPath(assetPath);
            if (all != null)
            {
                for (int i = 0; i < all.Length; i++)
                    if (all[i] is Sprite s && !map.ContainsKey(s.name))
                        map[s.name] = s;
            }
            return map;
        }

        private static void EnsureFolderPath(string assetFolderPath)
        {
            string[] parts = assetFolderPath.Split('/');
            string cur = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = $"{cur}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(cur, parts[i]);
                cur = next;
            }
        }
    }
}
