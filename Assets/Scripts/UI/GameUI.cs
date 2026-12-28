using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ApexFormula
{
    /// <summary>
    /// Complete glassmorphic F1 Broadcast HUD, interactive 3D Showroom Garage,
    /// ergonomic touch controls, Pause/Settings modal, Photo/Replay overlays,
    /// and Podium Results classification screen — 100% procedural uGUI with zero broken asset links.
    /// </summary>
    public class GameUI : MonoBehaviour
    {
        private static readonly Color BgGlass = new Color(0.05f, 0.07f, 0.11f, 0.84f);
        private static readonly Color BgGlassLight = new Color(0.10f, 0.13f, 0.20f, 0.88f);
        private static readonly Color BorderSubtle = new Color(1f, 1f, 1f, 0.14f);
        private static readonly Color NeonLime = new Color(0.62f, 0.94f, 0.08f);
        private static readonly Color RaceRed = new Color(0.94f, 0.14f, 0.18f);
        private static readonly Color ErsCyan = new Color(0.12f, 0.86f, 1.0f);
        private static readonly Color GoldCol = new Color(1.0f, 0.80f, 0.18f);
        private static readonly Color TextMuted = new Color(0.66f, 0.74f, 0.86f);

        private RaceGame game;
        private Font uiFont;
        private Sprite roundedSprite;
        private Sprite circleSprite;

        private RectTransform safeRoot;
        private Rect lastSafeArea;
        private Vector2Int lastScreenSize;
        private Texture2D minimapTexture;
        private bool steerLeftHeld, steerRightHeld;
        private bool photoCapturePending;
        private float photoMessageUntil;
        private Text photoHintText;
        private Text replaySlowText;
        private Image replayProgressFill;
        private Button replayButton;
        private Text reducedMotionText;
        private Text garageMotionText;
        private Text menuNoticeText;
        private float menuNoticeUntil;
        private Image hudPopupAccent;
        private readonly List<RacerState> timingRows = new();
        private float towerRefreshAt;

        // Major screen roots
        private GameObject menuPanel;
        private GameObject hudPanel;
        private GameObject pausePanel;
        private GameObject resultsPanel;
        private GameObject photoPanel;
        private GameObject replayPanel;

        // Menu widgets
        private Text coinsText;
        private Text levelText;
        private Image xpFill;
        private Text dailyChipText;
        private Text modeTitleText;
        private Text modeDescText;
        private Text trackTitleText;
        private Text trackMetaText;
        private Text diffBtnText;
        private Text weatherBtnText;
        private Text tyreBtnText;
        private Text liveryTitleText;
        private Text liveryMetaText;
        private Image liverySwatchPrimary;
        private Image liverySwatchAccent;
        private Text buyBtnText;
        private Image buyBtnImg;
        private Text missionsText;
        private Text statsText;
        private Text soundTopText;
        private Text qualityTopText;

        // Menu selections
        private int selMode = (int)RaceMode.GrandPrix;
        private int selTrack = 0;
        private int selDiff = (int)DifficultyLevel.Pro;
        private bool selRain = false;
        private int selTyre = (int)TyreCompound.Soft;
        private int browseLivery = 0;
        private int regularTrack, regularDifficulty = (int)DifficultyLevel.Pro, regularTyre;
        private bool regularRain;
        private Button trackPrevButton, trackNextButton, difficultyButton, weatherButton, tyreButton;
        private Text raceNowText;

        // HUD widgets
        private Text hudPosText;
        private Text hudLapText;
        private Text hudTimeText;
        private Text hudDeltaText;
        private Text hudTowerText;
        private Text hudSpeedText;
        private Text hudGearText;
        private Text hudDrsText;
        private Image hudDrsBg;
        private Image hudErsFill;
        private Text hudErsText;
        private Image hudTyreFill;
        private Text hudTyreText;
        private Text hudDamageText;
        private Text hudPopupText;
        private GameObject hudPopupObj;
        private Text hudBrakeCue;
        private Text hudComboText;
        private GameObject pitBtnObj;
        private GameObject countdownBarObj;
        private Image[] countdownLights;
        private Image[] rpmLeds;
        private Text camBtnText;
        private GameObject steerButtonsObj;
        private Text tiltHintText;

        // Minimap
        private RawImage minimapImg;
        private RectTransform minimapPlayerDot;
        private RectTransform[] minimapRivalDots;
        private float mapMinX, mapMaxX, mapMinZ, mapMaxZ;
        private int lastMinimapCircuit = -1;

        // Pause widgets
        private Text pauseCtrlText;
        private Text pauseAutoText;
        private Text pauseSoundText;
        private Text pauseHapticText;
        private Text pauseQualText;

        // Results widgets
        private Text resHeadlineText;
        private Text resDetailText;
        private Text resStandingsText;
        private Text resUnlocksText;
        private Text resShareBtnText;

        private RacePhase prevPhase = (RacePhase)(-1);

        private static readonly string[] ModeNames = { "APEX SPRINT", "GRAND PRIX", "SURVIVAL", "TIME TRIAL", "DAILY SPRINT" };
        private static readonly string[] ModeDescs =
        {
            "60 seconds. Start P12 — carve through the grid to P1.",
            "3 laps, 12 cars, tyre strategy, pit stops & championship points.",
            "Knockout elimination every 11s — survive to the finish!",
            "Hotlap against your saved ghost car. Chase the circuit record.",
            "Seeded daily circuit & weather challenge + streak rewards."
        };
        private static readonly string[] DiffNames = { "ROOKIE", "PRO", "ACE", "LEGEND" };

        private void Start()
        {
            game = RaceGame.Instance;
            uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf")
                     ?? Resources.GetBuiltinResource<Font>("Arial.ttf")
                     ?? Font.CreateDynamicFontFromOSFont("Arial", 24);
            roundedSprite = MakeRoundedSprite(64, 14);
            circleSprite = MakeCircleSprite(64);

            browseLivery = SaveData.SelectedLivery;
            selTyre = (int)SaveData.SelectedCompound;

            EnsureEventSystem();
            BuildCanvas();
            BuildMenuScreen();
            BuildHudScreen();
            BuildPauseOverlay();
            BuildPhotoOverlay();
            BuildReplayOverlay();
            BuildResultsScreen();
            menuPanel.AddComponent<PremiumPanelTransition>();
            pausePanel.AddComponent<PremiumPanelTransition>();
            resultsPanel.AddComponent<PremiumPanelTransition>();
            replayPanel.AddComponent<PremiumPanelTransition>();

            int bonus = SaveData.ClaimDailyLoginBonus();
            if (bonus > 0) ShowMenuNotice($"DAILY LOGIN BONUS  +{bonus} CR", true);

            RefreshMenu();
            SyncPanels();
        }

        private void EnsureEventSystem()
        {
            if (FindObjectOfType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<StandaloneInputModule>();
            }
        }

        private void BuildCanvas()
        {
            var canvasGo = new GameObject("ApexCanvas");
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<GraphicRaycaster>();

            var sr = new GameObject("SafeRoot").AddComponent<RectTransform>();
            sr.SetParent(canvasGo.transform, false);
            sr.anchorMin = Vector2.zero;
            sr.anchorMax = Vector2.one;
            sr.offsetMin = Vector2.zero;
            sr.offsetMax = Vector2.zero;
            safeRoot = sr;
            ApplySafeArea();
        }

        private void ApplySafeArea()
        {
            Rect sa = Screen.safeArea;
            var screenSize = new Vector2Int(Screen.width, Screen.height);
            if (Screen.width <= 0 || Screen.height <= 0 || (sa == lastSafeArea && screenSize == lastScreenSize)) return;
            lastSafeArea = sa;
            lastScreenSize = screenSize;
            safeRoot.anchorMin = new Vector2(sa.x / Screen.width, sa.y / Screen.height);
            safeRoot.anchorMax = new Vector2((sa.x + sa.width) / Screen.width, (sa.y + sa.height) / Screen.height);
            safeRoot.offsetMin = safeRoot.offsetMax = Vector2.zero;
        }

        private void BuildMenuScreen()
        {
            menuPanel = CreatePanel(safeRoot, "MenuPanel", Vector2.zero, Vector2.one, Color.clear);

            // Top broadcast header bar
            var topBar = CreateGlassCard(menuPanel.transform, "TopBar", new Vector2(0.02f, 0.88f), new Vector2(0.98f, 0.98f), BgGlass);
            MakeText(topBar.transform, "Logo", "APEX FORMULA", 38, FontStyle.BoldAndItalic, Color.white,
                new Vector2(0.02f, 0.1f), new Vector2(0.23f, 0.9f), TextAnchor.MiddleLeft);
            MakeText(topBar.transform, "Ver", "v2.0 AAA", 18, FontStyle.Bold, NeonLime,
                new Vector2(0.24f, 0.25f), new Vector2(0.32f, 0.75f), TextAnchor.MiddleLeft);

            // Level + XP progress bar
            levelText = MakeText(topBar.transform, "Level", "LVL 1", 22, FontStyle.Bold, NeonLime,
                new Vector2(0.33f, 0.45f), new Vector2(0.45f, 0.9f), TextAnchor.MiddleLeft);
            var xpBg = CreatePanel(topBar.transform, "XpBg", new Vector2(0.33f, 0.20f), new Vector2(0.47f, 0.36f), new Color(1, 1, 1, 0.12f));
            xpFill = CreateFillBar(xpBg.transform, NeonLime);

            // Daily streak badge
            dailyChipText = MakeText(topBar.transform, "DailyChip", "DAILY READY • STREAK 0", 20, FontStyle.Bold, GoldCol,
                new Vector2(0.49f, 0.15f), new Vector2(0.69f, 0.85f), TextAnchor.MiddleCenter);

            // Coins readout
            coinsText = MakeText(topBar.transform, "Coins", "350 CR", 26, FontStyle.Bold, GoldCol,
                new Vector2(0.70f, 0.15f), new Vector2(0.81f, 0.85f), TextAnchor.MiddleRight);

            // Sound & Quality pills
            MakeButton(topBar.transform, "SoundBtn", "SFX ON", new Vector2(0.82f, 0.18f), new Vector2(0.90f, 0.82f), BgGlassLight, Color.white, 19, () =>
            {
                SaveData.SoundOn = !SaveData.SoundOn;
                game.Audio.ApplySoundEnabled(SaveData.SoundOn);
                game.Audio.PlayClick();
                RefreshMenu();
            }, out soundTopText);

            MakeButton(topBar.transform, "QualBtn", "GFX AUTO", new Vector2(0.91f, 0.18f), new Vector2(0.99f, 0.82f), BgGlassLight, ErsCyan, 18, () =>
            {
                SaveData.Quality = (QualityTier)(((int)SaveData.Quality + 1) % 5);
                ApexGraphics.ApplyQualityTier(SaveData.Quality);
                game.Audio.PlayClick();
                RefreshMenu();
            }, out qualityTopText);

            // Showroom footer: status is visible in the garage, not the hidden race HUD.
            var garageStatus = CreateGlassCard(menuPanel.transform, "GarageStatus", new Vector2(0.35f, 0.045f), new Vector2(0.65f, 0.23f), BgGlass);
            menuNoticeText = MakeText(garageStatus.transform, "Notice", "RACE CONTROL • READY", 22, FontStyle.BoldAndItalic, ErsCyan,
                new Vector2(0.04f, 0.52f), new Vector2(0.96f, 0.94f), TextAnchor.MiddleCenter);
            MakeButton(garageStatus.transform, "MotionBtn", "MOTION: FULL", new Vector2(0.05f, 0.08f), new Vector2(0.95f, 0.46f),
                BgGlassLight, Color.white, 18, () => { ToggleMotion(); RefreshMenu(); }, out garageMotionText);

            // LEFT CARD: Race Weekend Setup (Mode, Circuit, Weather, Difficulty, Tyres)
            var leftCard = CreateGlassCard(menuPanel.transform, "LeftCard", new Vector2(0.02f, 0.06f), new Vector2(0.33f, 0.85f), BgGlass);

            MakeText(leftCard.transform, "SecMode", "RACE MODE", 17, FontStyle.Bold, TextMuted,
                new Vector2(0.05f, 0.90f), new Vector2(0.95f, 0.96f), TextAnchor.MiddleLeft);
            MakeButton(leftCard.transform, "ModePrev", "◀", new Vector2(0.05f, 0.80f), new Vector2(0.18f, 0.89f), BgGlassLight, Color.white, 24, () =>
            {
                ChangeMode(-1);
            }, out _);
            modeTitleText = MakeText(leftCard.transform, "ModeTitle", "GRAND PRIX", 25, FontStyle.Bold, Color.white,
                new Vector2(0.19f, 0.80f), new Vector2(0.81f, 0.89f), TextAnchor.MiddleCenter);
            MakeButton(leftCard.transform, "ModeNext", "▶", new Vector2(0.82f, 0.80f), new Vector2(0.95f, 0.89f), BgGlassLight, Color.white, 24, () =>
            {
                ChangeMode(1);
            }, out _);
            modeDescText = MakeText(leftCard.transform, "ModeDesc", "", 18, FontStyle.Normal, TextMuted,
                new Vector2(0.05f, 0.70f), new Vector2(0.95f, 0.79f), TextAnchor.UpperLeft);

            // Circuit Selector (6 circuits)
            MakeText(leftCard.transform, "SecTrack", "CIRCUIT (6 GRAND PRIX)", 17, FontStyle.Bold, TextMuted,
                new Vector2(0.05f, 0.62f), new Vector2(0.95f, 0.68f), TextAnchor.MiddleLeft);
            trackPrevButton = MakeButton(leftCard.transform, "TrackPrev", "◀", new Vector2(0.05f, 0.52f), new Vector2(0.18f, 0.61f), BgGlassLight, Color.white, 24, () =>
            {
                selTrack = (selTrack + CircuitDef.All.Length - 1) % CircuitDef.All.Length;
                game.SetPreviewSettings(selTrack, selRain, browseLivery);
                game.Audio.PlayClick();
                RefreshMenu();
            }, out _).GetComponent<Button>();
            trackTitleText = MakeText(leftCard.transform, "TrackTitle", "HARBOUR GP", 24, FontStyle.Bold, NeonLime,
                new Vector2(0.19f, 0.52f), new Vector2(0.81f, 0.61f), TextAnchor.MiddleCenter);
            trackNextButton = MakeButton(leftCard.transform, "TrackNext", "▶", new Vector2(0.82f, 0.52f), new Vector2(0.95f, 0.61f), BgGlassLight, Color.white, 24, () =>
            {
                selTrack = (selTrack + 1) % CircuitDef.All.Length;
                game.SetPreviewSettings(selTrack, selRain, browseLivery);
                game.Audio.PlayClick();
                RefreshMenu();
            }, out _).GetComponent<Button>();
            trackMetaText = MakeText(leftCard.transform, "TrackMeta", "", 17, FontStyle.Normal, TextMuted,
                new Vector2(0.05f, 0.40f), new Vector2(0.95f, 0.51f), TextAnchor.UpperLeft);

            // Conditions & Strategy toggles (Difficulty, Weather, Tyre Compound)
            difficultyButton = MakeButton(leftCard.transform, "DiffBtn", "AI: PRO", new Vector2(0.05f, 0.27f), new Vector2(0.48f, 0.37f), BgGlassLight, Color.white, 20, () =>
            {
                selDiff = (selDiff + 1) % DiffNames.Length;
                game.Audio.PlayClick();
                RefreshMenu();
            }, out diffBtnText).GetComponent<Button>();

            weatherButton = MakeButton(leftCard.transform, "WeatherBtn", "DRY", new Vector2(0.52f, 0.27f), new Vector2(0.95f, 0.37f), BgGlassLight, ErsCyan, 20, () =>
            {
                selRain = !selRain;
                if (selRain) selTyre = (int)TyreCompound.Wet;
                else if (selTyre == (int)TyreCompound.Wet) selTyre = (int)TyreCompound.Soft;
                SaveData.SelectedCompound = (TyreCompound)selTyre;
                game.SetPreviewSettings(selTrack, selRain, browseLivery);
                game.Audio.PlayClick();
                RefreshMenu();
            }, out weatherBtnText).GetComponent<Button>();

            tyreButton = MakeButton(leftCard.transform, "TyreBtn", "TYRE: SOFT", new Vector2(0.05f, 0.14f), new Vector2(0.95f, 0.24f), BgGlassLight, Color.white, 20, () =>
            {
                selTyre = (selTyre + 1) % 4;
                SaveData.SelectedCompound = (TyreCompound)selTyre;
                game.BuildShowroomPreview();
                game.Audio.PlayClick();
                RefreshMenu();
            }, out tyreBtnText).GetComponent<Button>();

            statsText = MakeText(leftCard.transform, "Stats", "", 17, FontStyle.Normal, TextMuted,
                new Vector2(0.05f, 0.03f), new Vector2(0.95f, 0.12f), TextAnchor.MiddleCenter);

            // RIGHT CARD: 3D Showroom Garage + Daily Missions + RACE NOW CTA
            var rightCard = CreateGlassCard(menuPanel.transform, "RightCard", new Vector2(0.67f, 0.06f), new Vector2(0.98f, 0.85f), BgGlass);

            MakeText(rightCard.transform, "SecLiv", "TEAM GARAGE (10 LIVERIES)", 17, FontStyle.Bold, TextMuted,
                new Vector2(0.05f, 0.90f), new Vector2(0.95f, 0.96f), TextAnchor.MiddleLeft);
            MakeButton(rightCard.transform, "LivPrev", "◀", new Vector2(0.05f, 0.79f), new Vector2(0.18f, 0.89f), BgGlassLight, Color.white, 24, () =>
            {
                browseLivery = (browseLivery + CarFactory.Liveries.Length - 1) % CarFactory.Liveries.Length;
                game.SetPreviewSettings(selTrack, selRain, browseLivery);
                game.Audio.PlayClick();
                RefreshMenu();
            }, out _);
            liveryTitleText = MakeText(rightCard.transform, "LivTitle", "CRIMSON APEX", 23, FontStyle.Bold, Color.white,
                new Vector2(0.19f, 0.79f), new Vector2(0.81f, 0.89f), TextAnchor.MiddleCenter);
            MakeButton(rightCard.transform, "LivNext", "▶", new Vector2(0.82f, 0.79f), new Vector2(0.95f, 0.89f), BgGlassLight, Color.white, 24, () =>
            {
                browseLivery = (browseLivery + 1) % CarFactory.Liveries.Length;
                game.SetPreviewSettings(selTrack, selRain, browseLivery);
                game.Audio.PlayClick();
                RefreshMenu();
            }, out _);

            // Color swatches
            var swP = CreatePanel(rightCard.transform, "SwP", new Vector2(0.05f, 0.72f), new Vector2(0.28f, 0.76f), RaceRed);
            liverySwatchPrimary = swP.GetComponent<Image>();
            var swA = CreatePanel(rightCard.transform, "SwA", new Vector2(0.30f, 0.72f), new Vector2(0.45f, 0.76f), GoldCol);
            liverySwatchAccent = swA.GetComponent<Image>();

            liveryMetaText = MakeText(rightCard.transform, "LivMeta", "", 17, FontStyle.Normal, TextMuted,
                new Vector2(0.05f, 0.61f), new Vector2(0.95f, 0.71f), TextAnchor.MiddleLeft);

            var buyBtn = MakeButton(rightCard.transform, "BuyBtn", "SELECTED", new Vector2(0.05f, 0.50f), new Vector2(0.95f, 0.60f), BgGlassLight, Color.white, 21, () =>
            {
                if (SaveData.IsLiveryUnlocked(browseLivery))
                {
                    SaveData.SelectedLivery = browseLivery;
                    game.Audio.PlayClick();
                    ShowMenuNotice("LIVERY EQUIPPED", true);
                }
                else if (SaveData.TryBuyLivery(browseLivery))
                {
                    game.Audio.PlayCheer();
                    ShowMenuNotice($"UNLOCKED {CarFactory.Liveries[browseLivery].Name.ToUpper()}!", true);
                }
                else
                {
                    ShowMenuNotice("NOT ENOUGH CR • COMPLETE MISSIONS", false);
                }
                RefreshMenu();
            }, out buyBtnText);
            buyBtnImg = buyBtn.GetComponent<Image>();

            // Daily Missions card
            var missBg = CreatePanel(rightCard.transform, "MissBg", new Vector2(0.05f, 0.23f), new Vector2(0.95f, 0.47f), new Color(0.04f, 0.06f, 0.10f, 0.72f));
            missionsText = MakeText(missBg.transform, "Missions", "", 17, FontStyle.Normal, Color.white,
                new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.95f), TextAnchor.UpperLeft);

            // Big glowing RACE NOW CTA
            MakeButton(rightCard.transform, "RaceNowBtn", "RACE NOW  ▶", new Vector2(0.05f, 0.04f), new Vector2(0.95f, 0.19f),
                NeonLime, new Color(0.04f, 0.06f, 0.08f), 32, () =>
                {
                    game.Audio.PlayClick();
                    game.StartRace((RaceMode)selMode, selTrack, (DifficultyLevel)selDiff, selRain, (TyreCompound)selTyre);
                }, out raceNowText);
        }

        private void BuildHudScreen()
        {
            hudPanel = CreatePanel(safeRoot, "HudPanel", Vector2.zero, Vector2.one, Color.clear);

            // TOP-LEFT: F1 TV Broadcast Timing Tower
            var towerCard = CreateGlassCard(hudPanel.transform, "TimingTower", new Vector2(0.015f, 0.66f), new Vector2(0.22f, 0.97f), BgGlass);
            hudPosText = MakeText(towerCard.transform, "Pos", "P12", 44, FontStyle.BoldAndItalic, NeonLime,
                new Vector2(0.06f, 0.72f), new Vector2(0.42f, 0.98f), TextAnchor.MiddleLeft);
            hudLapText = MakeText(towerCard.transform, "Lap", "LAP 1/3", 22, FontStyle.Bold, Color.white,
                new Vector2(0.42f, 0.80f), new Vector2(0.95f, 0.97f), TextAnchor.MiddleRight);
            hudTimeText = MakeText(towerCard.transform, "Time", "0:00.000", 20, FontStyle.Bold, TextMuted,
                new Vector2(0.42f, 0.66f), new Vector2(0.95f, 0.81f), TextAnchor.MiddleRight);
            hudDeltaText = MakeText(towerCard.transform, "Delta", "", 19, FontStyle.Bold, NeonLime,
                new Vector2(0.06f, 0.56f), new Vector2(0.94f, 0.68f), TextAnchor.MiddleLeft);
            hudTowerText = MakeText(towerCard.transform, "TowerRows", "", 18, FontStyle.Bold, Color.white,
                new Vector2(0.06f, 0.04f), new Vector2(0.94f, 0.56f), TextAnchor.UpperLeft);

            // TOP-CENTER: FIA Start Lights Overlay + Popup Banner + Corner Brake Cue
            countdownBarObj = CreateGlassCard(hudPanel.transform, "CountdownGantry", new Vector2(0.35f, 0.78f), new Vector2(0.65f, 0.94f), BgGlass);
            countdownLights = new Image[5];
            for (int i = 0; i < 5; i++)
            {
                float x0 = 0.08f + i * 0.18f;
                var disc = CreatePanel(countdownBarObj.transform, $"Light_{i}", new Vector2(x0, 0.20f), new Vector2(x0 + 0.12f, 0.80f), new Color(0.16f, 0.16f, 0.20f));
                var img = disc.GetComponent<Image>();
                img.sprite = circleSprite;
                countdownLights[i] = img;
            }

            hudPopupObj = CreateGlassCard(hudPanel.transform, "PopupBanner", new Vector2(0.29f, 0.84f), new Vector2(0.71f, 0.95f), BgGlassLight);
            hudPopupText = MakeText(hudPopupObj.transform, "PopupTxt", "", 28, FontStyle.BoldAndItalic, NeonLime,
                new Vector2(0.025f, 0f), Vector2.one, TextAnchor.MiddleCenter);
            hudPopupAccent = CreatePanel(hudPopupObj.transform, "PopupAccent", new Vector2(0f, 0.08f), new Vector2(0.017f, 0.92f), NeonLime).GetComponent<Image>();
            hudPopupAccent.raycastTarget = false;
            hudPopupObj.AddComponent<PremiumPanelTransition>();

            hudComboText = MakeText(hudPanel.transform, "ComboTxt", "", 24, FontStyle.BoldAndItalic, GoldCol,
                new Vector2(0.32f, 0.75f), new Vector2(0.68f, 0.83f), TextAnchor.MiddleCenter);

            hudBrakeCue = MakeText(hudPanel.transform, "BrakeCue", "▼   BRAKE   ▼", 34, FontStyle.BoldAndItalic, RaceRed,
                new Vector2(0.35f, 0.64f), new Vector2(0.65f, 0.73f), TextAnchor.MiddleCenter);

            // TOP-RIGHT: Minimap + Quick Action Pills (CAM, PHOTO, PAUSE)
            var topRight = CreatePanel(hudPanel.transform, "TopRight", new Vector2(0.74f, 0.89f), new Vector2(0.985f, 0.975f), Color.clear);
            MakeButton(topRight.transform, "CamBtn", "T-CAM", new Vector2(0.00f, 0f), new Vector2(0.34f, 1f), BgGlass, Color.white, 19, () =>
            {
                game.CycleCamera();
                camBtnText.text = game.CameraMode.ToString().ToUpper();
            }, out camBtnText);
            MakeButton(topRight.transform, "PhotoBtn", "PHOTO", new Vector2(0.37f, 0f), new Vector2(0.68f, 1f), BgGlass, ErsCyan, 19, () =>
            {
                game.TogglePhotoMode();
            }, out _);
            MakeButton(topRight.transform, "PauseBtn", "❚❚", new Vector2(0.71f, 0f), new Vector2(1.00f, 1f), BgGlass, Color.white, 24, () =>
            {
                game.SetPaused(true);
            }, out _);

            var mapCard = CreateGlassCard(hudPanel.transform, "MinimapCard", new Vector2(0.84f, 0.61f), new Vector2(0.985f, 0.87f), BgGlass);
            var mapRawGo = new GameObject("MinimapRaw");
            mapRawGo.transform.SetParent(mapCard.transform, false);
            var mapRt = mapRawGo.AddComponent<RectTransform>();
            mapRt.anchorMin = new Vector2(0.06f, 0.06f);
            mapRt.anchorMax = new Vector2(0.94f, 0.94f);
            mapRt.offsetMin = Vector2.zero;
            mapRt.offsetMax = Vector2.zero;
            minimapImg = mapRawGo.AddComponent<RawImage>();

            minimapRivalDots = new RectTransform[12];
            for (int i = 0; i < 12; i++)
            {
                var dot = new GameObject($"RivalDot_{i}").AddComponent<RectTransform>();
                dot.SetParent(mapRt, false);
                dot.sizeDelta = new Vector2(9f, 9f);
                var img = dot.gameObject.AddComponent<Image>();
                img.sprite = circleSprite;
                img.color = Color.white;
                minimapRivalDots[i] = dot;
            }
            var pDot = new GameObject("PlayerDot").AddComponent<RectTransform>();
            pDot.SetParent(mapRt, false);
            pDot.sizeDelta = new Vector2(15f, 15f);
            var pImg = pDot.gameObject.AddComponent<Image>();
            pImg.sprite = circleSprite;
            pImg.color = NeonLime;
            minimapPlayerDot = pDot;

            // BOTTOM-CENTER: F1 Halo Telemetry Pod (15 RPM LEDs, Speed, Gear, DRS, ERS, Tyre, Damage)
            var telePod = CreateGlassCard(hudPanel.transform, "TelemetryPod", new Vector2(0.32f, 0.02f), new Vector2(0.68f, 0.25f), BgGlass);

            // 15-LED Shift Light Bar across top of telemetry pod
            rpmLeds = new Image[15];
            for (int i = 0; i < 15; i++)
            {
                float x0 = 0.06f + i * 0.059f;
                var led = CreatePanel(telePod.transform, $"Led_{i}", new Vector2(x0, 0.84f), new Vector2(x0 + 0.048f, 0.93f), new Color(0.18f, 0.20f, 0.24f));
                rpmLeds[i] = led.GetComponent<Image>();
            }

            hudSpeedText = MakeText(telePod.transform, "Speed", "0", 62, FontStyle.BoldAndItalic, Color.white,
                new Vector2(0.28f, 0.30f), new Vector2(0.64f, 0.82f), TextAnchor.MiddleCenter);
            MakeText(telePod.transform, "KmhLbl", "KM/H", 16, FontStyle.Bold, TextMuted,
                new Vector2(0.28f, 0.16f), new Vector2(0.64f, 0.32f), TextAnchor.MiddleCenter);

            // Gear box on left of speed
            var gearBg = CreatePanel(telePod.transform, "GearBg", new Vector2(0.05f, 0.22f), new Vector2(0.24f, 0.78f), new Color(1, 1, 1, 0.08f));
            MakeText(gearBg.transform, "GearLbl", "GEAR", 14, FontStyle.Bold, TextMuted, new Vector2(0, 0.68f), new Vector2(1, 0.96f), TextAnchor.MiddleCenter);
            hudGearText = MakeText(gearBg.transform, "GearVal", "1", 48, FontStyle.Bold, NeonLime, new Vector2(0, 0.05f), new Vector2(1, 0.74f), TextAnchor.MiddleCenter);

            // DRS pill on right of speed
            var drsGo = CreatePanel(telePod.transform, "DrsPill", new Vector2(0.67f, 0.48f), new Vector2(0.95f, 0.78f), new Color(0.15f, 0.18f, 0.22f));
            hudDrsBg = drsGo.GetComponent<Image>();
            hudDrsText = MakeText(drsGo.transform, "DrsTxt", "DRS —", 20, FontStyle.Bold, Color.white, Vector2.zero, Vector2.one, TextAnchor.MiddleCenter);

            hudDamageText = MakeText(telePod.transform, "DmgTxt", "AERO 100%", 16, FontStyle.Bold, TextMuted,
                new Vector2(0.67f, 0.22f), new Vector2(0.95f, 0.45f), TextAnchor.MiddleCenter);

            // Bottom ERS & Tyre Health bars
            var ersBg = CreatePanel(telePod.transform, "ErsBarBg", new Vector2(0.05f, 0.05f), new Vector2(0.48f, 0.15f), new Color(1, 1, 1, 0.10f));
            hudErsFill = CreateFillBar(ersBg.transform, ErsCyan);
            hudErsText = MakeText(ersBg.transform, "ErsLbl", "ERS 100%", 14, FontStyle.Bold, Color.white, Vector2.zero, Vector2.one, TextAnchor.MiddleCenter);

            var tyreBg = CreatePanel(telePod.transform, "TyreBarBg", new Vector2(0.52f, 0.05f), new Vector2(0.95f, 0.15f), new Color(1, 1, 1, 0.10f));
            hudTyreFill = CreateFillBar(tyreBg.transform, NeonLime);
            hudTyreText = MakeText(tyreBg.transform, "TyreLbl", "SOFT 100%", 14, FontStyle.Bold, Color.white, Vector2.zero, Vector2.one, TextAnchor.MiddleCenter);

            // Contextual PIT STOP button
            pitBtnObj = MakeButton(hudPanel.transform, "PitBtn", "BOX NOW • PIT STOP", new Vector2(0.39f, 0.27f), new Vector2(0.61f, 0.35f),
                GoldCol, Color.black, 22, () => { game.RequestPitToggle = true; }, out _);
            pitBtnObj.SetActive(false);

            // BOTTOM-LEFT: Tactile Steering Pads (or Tilt hint)
            steerButtonsObj = CreatePanel(hudPanel.transform, "SteerPads", new Vector2(0.015f, 0.03f), new Vector2(0.30f, 0.30f), Color.clear);
            MakeHoldButton(steerButtonsObj.transform, "SteerLeft", "◀", new Vector2(0.00f, 0f), new Vector2(0.47f, 1f), BgGlassLight, Color.white, 48,
                held => { steerLeftHeld = held; UpdateTouchSteer(); });
            MakeHoldButton(steerButtonsObj.transform, "SteerRight", "▶", new Vector2(0.53f, 0f), new Vector2(1.00f, 1f), BgGlassLight, Color.white, 48,
                held => { steerRightHeld = held; UpdateTouchSteer(); });

            tiltHintText = MakeText(hudPanel.transform, "TiltHint", "TILT STEERING ACTIVE", 18, FontStyle.Bold, ErsCyan,
                new Vector2(0.02f, 0.05f), new Vector2(0.28f, 0.12f), TextAnchor.MiddleLeft);

            // BOTTOM-RIGHT: Ergonomic Pedals (BRAKE, GAS, ERS BOOST)
            var pedals = CreatePanel(hudPanel.transform, "PedalPads", new Vector2(0.70f, 0.03f), new Vector2(0.985f, 0.44f), Color.clear);
            MakeHoldButton(pedals.transform, "ErsBtn", "ERS BOOST", new Vector2(0.38f, 0.66f), new Vector2(1.00f, 1.00f),
                new Color(0.08f, 0.42f, 0.62f, 0.88f), ErsCyan, 24, held => game.TouchErs = held);
            MakeHoldButton(pedals.transform, "BrakeBtn", "BRAKE", new Vector2(0.00f, 0.00f), new Vector2(0.46f, 0.58f),
                new Color(0.55f, 0.10f, 0.14f, 0.88f), Color.white, 26, held => game.TouchBrake = held);
            MakeHoldButton(pedals.transform, "GasBtn", "GAS", new Vector2(0.52f, 0.00f), new Vector2(1.00f, 0.60f),
                new Color(0.20f, 0.54f, 0.10f, 0.90f), Color.white, 30, held => game.TouchGas = held);
        }

        private void BuildPauseOverlay()
        {
            pausePanel = CreatePanel(safeRoot, "PausePanel", Vector2.zero, Vector2.one, new Color(0.02f, 0.03f, 0.06f, 0.78f));
            var card = CreateGlassCard(pausePanel.transform, "PauseCard", new Vector2(0.25f, 0.07f), new Vector2(0.75f, 0.93f), BgGlass);

            MakeText(card.transform, "Title", "RACE PAUSED", 38, FontStyle.BoldAndItalic, Color.white,
                new Vector2(0.08f, 0.86f), new Vector2(0.92f, 0.96f), TextAnchor.MiddleCenter);

            MakeButton(card.transform, "CtrlBtn", "CONTROLS: BUTTONS", new Vector2(0.08f, 0.72f), new Vector2(0.92f, 0.83f), BgGlassLight, ErsCyan, 22, () =>
            {
                SaveData.Controls = SaveData.Controls == ControlScheme.Buttons && SystemInfo.supportsAccelerometer ? ControlScheme.Tilt : ControlScheme.Buttons;
                RefreshPause();
            }, out pauseCtrlText);

            MakeButton(card.transform, "AutoBtn", "AUTO-ACCEL: OFF", new Vector2(0.08f, 0.58f), new Vector2(0.48f, 0.69f), BgGlassLight, Color.white, 19, () =>
            {
                SaveData.AutoAccel = !SaveData.AutoAccel;
                RefreshPause();
            }, out pauseAutoText);

            MakeButton(card.transform, "SfxBtn", "SOUND: ON", new Vector2(0.52f, 0.58f), new Vector2(0.92f, 0.69f), BgGlassLight, Color.white, 19, () =>
            {
                SaveData.SoundOn = !SaveData.SoundOn;
                game.Audio.ApplySoundEnabled(SaveData.SoundOn);
                RefreshPause();
            }, out pauseSoundText);

            MakeButton(card.transform, "HapBtn", "HAPTICS: ON", new Vector2(0.08f, 0.44f), new Vector2(0.48f, 0.55f), BgGlassLight, Color.white, 19, () =>
            {
                SaveData.HapticsOn = !SaveData.HapticsOn;
                RefreshPause();
            }, out pauseHapticText);

            MakeButton(card.transform, "QualBtn", "GFX: AUTO", new Vector2(0.52f, 0.44f), new Vector2(0.92f, 0.55f), BgGlassLight, Color.white, 19, () =>
            {
                SaveData.Quality = (QualityTier)(((int)SaveData.Quality + 1) % 5);
                ApexGraphics.ApplyQualityTier(SaveData.Quality);
                RefreshPause();
            }, out pauseQualText);

            MakeButton(card.transform, "ReducedMotionBtn", "MOTION: FULL", new Vector2(0.08f, 0.31f), new Vector2(0.92f, 0.41f), BgGlassLight, ErsCyan, 20, () =>
            {
                ToggleMotion();
                RefreshPause();
            }, out reducedMotionText);

            MakeButton(card.transform, "ResumeBtn", "RESUME RACE", new Vector2(0.08f, 0.18f), new Vector2(0.92f, 0.28f), NeonLime, Color.black, 28, () =>
            {
                game.SetPaused(false);
            }, out _);

            MakeButton(card.transform, "RestartBtn", "RESTART", new Vector2(0.08f, 0.04f), new Vector2(0.48f, 0.15f), BgGlassLight, Color.white, 22, () =>
            {
                game.StartRace(game.Mode, game.CircuitIndex, game.Difficulty, game.Rain, SaveData.SelectedCompound);
            }, out _);

            MakeButton(card.transform, "ExitBtn", "EXIT TO GARAGE", new Vector2(0.52f, 0.04f), new Vector2(0.92f, 0.15f), RaceRed, Color.white, 22, () =>
            {
                game.BackToMenu();
            }, out _);
        }

        private void BuildPhotoOverlay()
        {
            photoPanel = CreatePanel(safeRoot, "PhotoPanel", Vector2.zero, Vector2.one, Color.clear);
            var bar = CreateGlassCard(photoPanel.transform, "PhotoBar", new Vector2(0.28f, 0.04f), new Vector2(0.72f, 0.14f), BgGlass);
            photoHintText = MakeText(bar.transform, "Hint", "DRAG / A-D TO ORBIT", 19, FontStyle.Bold, TextMuted,
                new Vector2(0.04f, 0f), new Vector2(0.45f, 1f), TextAnchor.MiddleLeft);
            MakeButton(bar.transform, "SnapBtn", "SNAP PHOTO", new Vector2(0.46f, 0.14f), new Vector2(0.75f, 0.86f), NeonLime, Color.black, 20, () =>
            {
                if (photoCapturePending || game.PhotoCaptureInProgress) return;
                photoCapturePending = true;
                photoPanel.SetActive(false);
                game.CapturePhotoScreenshot(path =>
                {
                    photoCapturePending = false;
                    photoHintText.text = string.IsNullOrEmpty(path) ? "SAVE FAILED • TRY AGAIN" : "PHOTO SAVED TO APP FILES";
                    photoHintText.color = string.IsNullOrEmpty(path) ? RaceRed : NeonLime;
                    photoMessageUntil = Time.unscaledTime + 3f;
                    photoPanel.SetActive(game.PhotoMode && !game.Paused);
                });
            }, out _);
            MakeButton(bar.transform, "CloseBtn", "EXIT", new Vector2(0.78f, 0.14f), new Vector2(0.96f, 0.86f), RaceRed, Color.white, 20, () =>
            {
                game.TogglePhotoMode();
            }, out _);
        }

        private void BuildReplayOverlay()
        {
            replayPanel = CreatePanel(safeRoot, "ReplayPanel", Vector2.zero, Vector2.one, Color.clear);
            var top = CreateGlassCard(replayPanel.transform, "RepTop", new Vector2(0.25f, 0.88f), new Vector2(0.75f, 0.96f), BgGlass);
            MakeText(top.transform, "RepLbl", "HIGHLIGHT REPLAY  •  APEX TV", 24, FontStyle.BoldAndItalic, GoldCol, Vector2.zero, Vector2.one, TextAnchor.MiddleCenter);

            var bot = CreateGlassCard(replayPanel.transform, "RepBot", new Vector2(0.32f, 0.04f), new Vector2(0.68f, 0.14f), BgGlass);
            MakeButton(bot.transform, "SlowBtn", "SPEED 1×", new Vector2(0.05f, 0.14f), new Vector2(0.48f, 0.86f), BgGlassLight, ErsCyan, 21, () =>
            {
                game.ToggleReplaySlowMo();
                replaySlowText.text = game.ReplaySlowMo ? "SPEED 0.35×" : "SPEED 1×";
            }, out replaySlowText);
            var replayTrack = CreatePanel(replayPanel.transform, "ReplayProgress", new Vector2(0.32f, 0.15f), new Vector2(0.68f, 0.16f), BgGlass);
            replayTrack.GetComponent<Image>().raycastTarget = false;
            replayProgressFill = CreateFillBar(replayTrack.transform, GoldCol);
            MakeButton(bot.transform, "BackBtn", "RESULTS", new Vector2(0.52f, 0.14f), new Vector2(0.95f, 0.86f), NeonLime, Color.black, 21, () =>
            {
                game.EndHighlightReplay();
            }, out _);
        }

        private void BuildResultsScreen()
        {
            resultsPanel = CreatePanel(safeRoot, "ResultsPanel", Vector2.zero, Vector2.one, new Color(0.02f, 0.03f, 0.07f, 0.80f));
            var card = CreateGlassCard(resultsPanel.transform, "ResCard", new Vector2(0.10f, 0.07f), new Vector2(0.90f, 0.93f), BgGlass);

            resHeadlineText = MakeText(card.transform, "Headline", "VICTORY! P1", 46, FontStyle.BoldAndItalic, NeonLime,
                new Vector2(0.04f, 0.82f), new Vector2(0.96f, 0.95f), TextAnchor.MiddleCenter);
            resDetailText = MakeText(card.transform, "Detail", "", 22, FontStyle.Bold, Color.white,
                new Vector2(0.04f, 0.74f), new Vector2(0.96f, 0.82f), TextAnchor.MiddleCenter);

            var leftBox = CreatePanel(card.transform, "StandingsBg", new Vector2(0.04f, 0.22f), new Vector2(0.56f, 0.71f), new Color(0.03f, 0.05f, 0.09f, 0.82f));
            resStandingsText = MakeText(leftBox.transform, "Standings", "", 19, FontStyle.Bold, Color.white,
                new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.96f), TextAnchor.UpperLeft);

            var rightBox = CreatePanel(card.transform, "UnlocksBg", new Vector2(0.59f, 0.22f), new Vector2(0.96f, 0.71f), new Color(0.03f, 0.05f, 0.09f, 0.82f));
            resUnlocksText = MakeText(rightBox.transform, "Unlocks", "", 19, FontStyle.Normal, GoldCol,
                new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.95f), TextAnchor.UpperLeft);

            MakeButton(card.transform, "AgainBtn", "RACE AGAIN", new Vector2(0.04f, 0.05f), new Vector2(0.30f, 0.17f), NeonLime, Color.black, 25, () =>
            {
                game.StartRace(game.Mode, game.CircuitIndex, game.Difficulty, game.Rain, SaveData.SelectedCompound);
            }, out _);

            replayButton = MakeButton(card.transform, "ReplayBtn", "HIGHLIGHT REPLAY", new Vector2(0.32f, 0.05f), new Vector2(0.56f, 0.17f), BgGlassLight, ErsCyan, 21, () =>
            {
                game.StartHighlightReplay();
            }, out _).GetComponent<Button>();

            MakeButton(card.transform, "ShareBtn", "SHARE", new Vector2(0.58f, 0.05f), new Vector2(0.76f, 0.17f), BgGlassLight, GoldCol, 22, () =>
            {
                string txt = SaveData.BuildShareText(game.StartPosition, game.Player.Position, game.Circuit.Name, game.Rain, game.BestLapThisRace);
                SaveData.ShareTextNative(txt);
                resShareBtnText.text = "COPIED!";
            }, out resShareBtnText);

            MakeButton(card.transform, "GarageBtn", "GARAGE", new Vector2(0.78f, 0.05f), new Vector2(0.96f, 0.17f), RaceRed, Color.white, 22, () =>
            {
                game.BackToMenu();
            }, out _);
        }

        private void Update()
        {
            ApplySafeArea();
            if (game == null) return;

            if (game.Phase != prevPhase)
            {
                prevPhase = game.Phase;
                towerRefreshAt = 0f;
                SyncPanels();
                if (game.Phase == RacePhase.Menu)
                {
                    if (selMode == (int)RaceMode.Daily)
                    {
                        RaceGame.GetDailySettings(out selTrack, out selRain, out TyreCompound compound);
                        selTyre = (int)compound;
                        SaveData.SelectedCompound = compound;
                        game.SetPreviewSettings(selTrack, selRain, browseLivery);
                    }
                    RefreshMenu();
                }
                else if (game.Phase == RacePhase.Finished) RefreshResults();
            }

            pausePanel.SetActive(game.Paused && !game.PhotoMode);
            photoPanel.SetActive(game.PhotoMode && !photoCapturePending && !game.PhotoCaptureInProgress);
            if (game.Paused) RefreshPause();
            if (game.PhotoMode && photoMessageUntil > 0f && Time.unscaledTime >= photoMessageUntil)
            {
                photoMessageUntil = 0f;
                photoHintText.text = "DRAG / A-D TO ORBIT";
                photoHintText.color = TextMuted;
            }
            if (game.Phase == RacePhase.Replay)
            {
                replayProgressFill.fillAmount = game.ReplayProgress;
                replaySlowText.text = game.ReplaySlowMo ? "SPEED 0.35×" : "SPEED 1×";
            }
            if (game.Phase == RacePhase.Menu && menuNoticeUntil > 0f && Time.unscaledTime >= menuNoticeUntil)
            {
                menuNoticeUntil = 0f;
                menuNoticeText.text = "RACE CONTROL • READY";
                menuNoticeText.color = ErsCyan;
            }

            if (game.Phase == RacePhase.Countdown || game.Phase == RacePhase.Racing || game.Phase == RacePhase.PitStop)
            {
                hudPanel.SetActive(!game.PhotoMode && !game.Paused);
                if (hudPanel.activeSelf) UpdateHud();
            }
        }

        private void SyncPanels()
        {
            menuPanel.SetActive(game.Phase == RacePhase.Menu);
            hudPanel.SetActive(!game.PhotoMode && !game.Paused && (game.Phase == RacePhase.Countdown || game.Phase == RacePhase.Racing || game.Phase == RacePhase.PitStop));
            resultsPanel.SetActive(game.Phase == RacePhase.Finished);
            replayPanel.SetActive(game.Phase == RacePhase.Replay);
            pausePanel.SetActive(game.Paused && !game.PhotoMode);
            photoPanel.SetActive(game.PhotoMode && !photoCapturePending && !game.PhotoCaptureInProgress);
        }

        private void RefreshMenu()
        {
            coinsText.text = $"{SaveData.Coins:N0} CR";
            garageMotionText.text = SaveData.ReducedMotion ? "MOTION: REDUCED" : "MOTION: FULL";
            levelText.text = $"LEVEL {SaveData.Level}";
            xpFill.fillAmount = SaveData.LevelProgress01;
            soundTopText.text = SaveData.SoundOn ? "SFX ON" : "SFX OFF";
            qualityTopText.text = $"GFX {SaveData.Quality.ToString().ToUpper()}";

            var missions = SaveData.GetDailyMissions();
            int done = 0;
            string mStr = $"<color=#9EEB05>LEVEL {SaveData.Level}</color>  •  DAILY MISSIONS\n";
            for (int i = 0; i < missions.Length; i++)
            {
                if (missions[i].Complete) done++;
                string mark = missions[i].Complete ? "✔" : "•";
                mStr += $"\n{mark} {missions[i].Title}  ({missions[i].Progress}/{missions[i].Target})  +{missions[i].Reward}";
            }
            missionsText.text = mStr;
            dailyChipText.text = SaveData.DailyDoneToday
                ? $"DAILY DONE • STREAK {SaveData.DailyStreak} • {done}/3 MISSIONS"
                : $"DAILY READY • STREAK {SaveData.DailyStreak} • {done}/3 MISSIONS";

            bool daily = selMode == (int)RaceMode.Daily;
            modeTitleText.text = ModeNames[selMode];
            modeDescText.text = daily ? "TODAY'S GRID • 60 seconds. Fixed track, AI, weather and tyre. Beat the field!" : ModeDescs[selMode];
            trackPrevButton.interactable = trackNextButton.interactable = difficultyButton.interactable = weatherButton.interactable = tyreButton.interactable = !daily;
            raceNowText.text = daily ? "START DAILY  ▶" : "RACE NOW  ▶";

            var def = CircuitDef.All[selTrack];
            trackTitleText.text = def.Name.ToUpper();
            float best = selMode == (int)RaceMode.TimeTrial ? SaveData.GetTimeTrialBestLap(selTrack) : SaveData.GetBestLap(selTrack);
            string bestStr = best > 0f ? $"Best Lap: {SaveData.FormatTime(best)}" : "No Best Lap Yet";
            trackMetaText.text = $"{def.Location}  •  {def.DrsZones.Length} DRS Zones\n{def.Tagline}\n{bestStr}";

            diffBtnText.text = $"AI: {DiffNames[selDiff]}";
            weatherBtnText.text = selRain ? "WET RAIN" : "DRY CLEAR";
            TyreCompound tc = (TyreCompound)selTyre;
            tyreBtnText.text = $"TYRE COMPOUND: {TyreSpecs.GetName(tc)}";
            tyreBtnText.color = TyreSpecs.GetColor(tc);

            statsText.text = $"Wins {SaveData.Wins}  •  Podiums {SaveData.Podiums}  •  Champ {SaveData.ChampionshipPoints} pts";

            LiveryDef liv = CarFactory.Liveries[browseLivery];
            liveryTitleText.text = $"#{liv.Number}  {liv.Name.ToUpper()}";
            liverySwatchPrimary.color = liv.Primary;
            liverySwatchAccent.color = liv.Accent;
            bool unlocked = SaveData.IsLiveryUnlocked(browseLivery);
            bool selected = SaveData.SelectedLivery == browseLivery;
            liveryMetaText.text = $"Team {liv.TeamCode}  •  Sponsor: {liv.Sponsor}\n{(unlocked ? "Owned in Garage" : liv.UnlockHint)}";

            buyBtnText.color = unlocked || SaveData.Coins < liv.Cost ? Color.white : Color.black;
            if (selected)
            {
                buyBtnText.text = "EQUIPPED  ✔";
                buyBtnImg.color = new Color(0.16f, 0.34f, 0.14f, 0.92f);
            }
            else if (unlocked)
            {
                buyBtnText.text = "EQUIP LIVERY";
                buyBtnImg.color = BgGlassLight;
            }
            else
            {
                buyBtnText.text = $"BUY  {liv.Cost:N0} CR";
                buyBtnImg.color = SaveData.Coins >= liv.Cost ? GoldCol : new Color(0.28f, 0.20f, 0.20f, 0.9f);
            }
        }

        private void ChangeMode(int direction)
        {
            bool wasDaily = selMode == (int)RaceMode.Daily;
            int next = (selMode + direction + ModeNames.Length) % ModeNames.Length;
            bool daily = next == (int)RaceMode.Daily;
            if (daily && !wasDaily)
            {
                regularTrack = selTrack;
                regularDifficulty = selDiff;
                regularRain = selRain;
                regularTyre = selTyre;
                RaceGame.GetDailySettings(out selTrack, out selRain, out TyreCompound compound);
                selTyre = (int)compound;
                selDiff = (int)DifficultyLevel.Pro;
            }
            else if (wasDaily && !daily)
            {
                selTrack = regularTrack;
                selDiff = regularDifficulty;
                selRain = regularRain;
                selTyre = regularTyre;
            }
            selMode = next;
            if (daily != wasDaily)
            {
                SaveData.SelectedCompound = (TyreCompound)selTyre;
                game.SetPreviewSettings(selTrack, selRain, browseLivery);
            }
            game.Audio.PlayClick();
            RefreshMenu();
        }

        private void RefreshPause()
        {
            pauseCtrlText.text = SystemInfo.supportsAccelerometer ? $"CONTROLS: {SaveData.Controls.ToString().ToUpper()}" : "CONTROLS: BUTTONS (NO TILT SENSOR)";
            reducedMotionText.text = SaveData.ReducedMotion ? "MOTION: REDUCED" : "MOTION: FULL";
            pauseAutoText.text = SaveData.AutoAccel ? "AUTO-GAS: ON" : "AUTO-GAS: OFF";
            pauseSoundText.text = SaveData.SoundOn ? "SOUND: ON" : "SOUND: OFF";
            pauseHapticText.text = SaveData.HapticsOn ? "HAPTICS: ON" : "HAPTICS: OFF";
            pauseQualText.text = $"GFX: {SaveData.Quality.ToString().ToUpper()}";
        }

        private void RefreshResults()
        {
            resHeadlineText.text = game.ResultHeadline;
            resDetailText.text = game.ResultDetail;
            resShareBtnText.text = "SHARE";
            replayButton.interactable = game.HasReplay;

            var sorted = new List<RacerState>(game.Racers);
            sorted.Sort((a, b) => a.Position.CompareTo(b.Position));
            string tbl = "CLASSIFICATION\n";
            for (int i = 0; i < Mathf.Min(12, sorted.Count); i++)
            {
                var r = sorted[i];
                string me = r.IsPlayer ? "  ◀ YOU" : "";
                string elim = r.Eliminated ? " [OUT]" : "";
                tbl += $"\nP{r.Position:00}   {r.Code}   {r.Name,-10}{me}{elim}";
            }
            resStandingsText.text = tbl;

            string unl = $"REWARDS & PROGRESSION\n\nCoins Earned: +{game.CoinsEarned} CR\nXP Gained: +{game.XpEarned} XP";
            if (game.LeveledUp) unl += $"\n★ LEVEL UP! NOW LEVEL {SaveData.Level}!";
            if (game.UnlockFeed.Count > 0)
            {
                unl += "\n\nMILESTONES CLAIMED:";
                for (int i = 0; i < game.UnlockFeed.Count; i++) unl += $"\n★ {game.UnlockFeed[i]}";
            }
            else
            {
                unl += $"\n\nCareer Wins: {SaveData.Wins}\nChampionship Points: {SaveData.ChampionshipPoints}";
            }
            resUnlocksText.text = unl;
        }

        private void UpdateHud()
        {
            var p = game.Player;
            if (p == null) return;

            hudPosText.text = $"P{p.Position}";
            hudLapText.text = game.Mode == RaceMode.Sprint || game.Mode == RaceMode.Daily
                ? $"TIME {Mathf.Max(0f, 60f - game.RaceTime):00.0}s"
                : (game.Mode == RaceMode.Survival ? $"OUT IN {game.SurvivalClock:00.0}s" : $"LAP {Mathf.Min(p.Lap, game.TotalLaps)}/{game.TotalLaps}");

            hudTimeText.text = SaveData.FormatTime(game.CurrentLapTime);

            if (game.Mode == RaceMode.TimeTrial && Mathf.Abs(game.GhostDeltaSeconds) > 0.001f)
            {
                bool ahead = game.GhostDeltaSeconds < 0f;
                hudDeltaText.color = ahead ? NeonLime : RaceRed;
                hudDeltaText.text = $"GHOST {(ahead ? "" : "+")}{game.GhostDeltaSeconds:F2}s";
            }
            else if (p.Position > 1)
            {
                hudDeltaText.color = ErsCyan;
                hudDeltaText.text = $"GAP AHEAD +{game.PlayerGapAhead:F2}s";
            }
            else
            {
                hudDeltaText.color = GoldCol;
                hudDeltaText.text = "RACE LEADER";
            }

            // Broadcast timing need not allocate and rebuild a string at the display frame rate.
            if (Time.unscaledTime >= towerRefreshAt)
            {
                towerRefreshAt = Time.unscaledTime + 0.1f;
                timingRows.Clear();
                timingRows.AddRange(game.Racers);
                timingRows.Sort((a, b) => a.Position.CompareTo(b.Position));
                string tower = "";
                int showCount = Mathf.Min(5, timingRows.Count);
                for (int i = 0; i < showCount; i++)
                {
                    var r = timingRows[i];
                    string hl = r.IsPlayer ? "<color=#9EEB05>" : "";
                    string end = r.IsPlayer ? "</color>" : "";
                    tower += $"{hl}P{r.Position:00}  {r.Code}  {(r.IsPlayer ? "YOU" : r.Name)}{end}\n";
                }
                if (p.Position > 5) tower += $"<color=#9EEB05>P{p.Position:00}  {p.Code}  YOU</color>";
                hudTowerText.text = tower;
            }

            // Speed, Gear, RPM LEDs
            hudSpeedText.text = Mathf.RoundToInt(game.SpeedKmh).ToString();
            hudGearText.text = game.Gear.ToString();
            float rpm = game.Rpm01;
            for (int i = 0; i < rpmLeds.Length; i++)
            {
                float thr = 0.25f + (i / (float)rpmLeds.Length) * 0.72f;
                bool lit = rpm >= thr;
                if (!lit) rpmLeds[i].color = new Color(0.16f, 0.18f, 0.22f);
                else if (i < 5) rpmLeds[i].color = NeonLime;
                else if (i < 10) rpmLeds[i].color = RaceRed;
                else rpmLeds[i].color = new Color(0.75f, 0.22f, 1.0f);
            }

            // DRS, ERS, Tyre, Wing Damage
            if (p.DrsOpen)
            {
                hudDrsText.text = "DRS OPEN";
                hudDrsBg.color = new Color(0.16f, 0.72f, 0.22f);
            }
            else if (game.InDrsZone)
            {
                hudDrsText.text = "DRS ZONE";
                hudDrsBg.color = new Color(0.62f, 0.48f, 0.08f);
            }
            else
            {
                hudDrsText.text = "DRS —";
                hudDrsBg.color = new Color(0.15f, 0.18f, 0.22f);
            }

            hudErsFill.fillAmount = p.Ers;
            hudErsText.text = $"ERS {Mathf.RoundToInt(p.Ers * 100f)}%";

            hudTyreFill.fillAmount = p.TyreHealth;
            hudTyreFill.color = p.TyreHealth > 0.45f ? TyreSpecs.GetColor(p.Compound) : RaceRed;
            hudTyreText.text = $"{TyreSpecs.GetShortCode(p.Compound)}  {Mathf.RoundToInt(p.TyreHealth * 100f)}%";

            int aeroPct = Mathf.RoundToInt((1f - p.Damage) * 100f);
            hudDamageText.text = $"AERO {aeroPct}%";
            hudDamageText.color = aeroPct > 70 ? TextMuted : (aeroPct > 40 ? GoldCol : RaceRed);

            pitBtnObj.SetActive(game.CanPitNow);

            // Countdown 5-light overlay
            bool showLights = game.Phase == RacePhase.Countdown;
            countdownBarObj.SetActive(showLights);
            if (showLights)
            {
                for (int i = 0; i < 5; i++)
                    countdownLights[i].color = (i < game.LightsOn) ? RaceRed : new Color(0.15f, 0.16f, 0.20f);
            }

            // Event popup, Combo, Brake cue
            bool showPop = game.Phase != RacePhase.Countdown && game.PopupT > 0f && !string.IsNullOrEmpty(game.PopupText);
            hudPopupObj.SetActive(showPop);
            if (showPop)
            {
                hudPopupText.text = game.PopupText;
                bool caution = game.PopupText.Contains("DAMAGE") || game.PopupText.Contains("JUMP START");
                hudPopupAccent.color = caution ? RaceRed : NeonLime;
                hudPopupText.color = caution ? GoldCol : NeonLime;
            }

            hudComboText.text = game.Drafting
                ? "SLIPSTREAM TOW!"
                : (game.Combo > 0 ? $"COMBO x{game.Combo}  •  SCORE {game.Score}" : "");

            hudBrakeCue.gameObject.SetActive(game.CornerBrakeHint && game.Phase == RacePhase.Racing);

            // Control scheme visibility
            bool isTilt = SaveData.Controls == ControlScheme.Tilt && SystemInfo.supportsAccelerometer;
            steerButtonsObj.SetActive(!isTilt);
            tiltHintText.gameObject.SetActive(isTilt);

            UpdateMinimap();
        }

        private void UpdateMinimap()
        {
            if (game.Spline == null) return;
            if (lastMinimapCircuit != game.CircuitIndex)
            {
                lastMinimapCircuit = game.CircuitIndex;
                if (minimapTexture != null) Destroy(minimapTexture);
                minimapTexture = BuildMinimapTexture(game.Spline);
                minimapImg.texture = minimapTexture;
            }

            RectTransform mapRt = minimapImg.rectTransform;
            Vector2 size = mapRt.rect.size;
            if (size.x <= 1f || size.y <= 1f) return;

            int rDot = 0;
            for (int i = 0; i < game.Racers.Count; i++)
            {
                var r = game.Racers[i];
                if (r.Eliminated || r.Go == null) continue;
                Vector2 uv = WorldToMapUV(r.Go.transform.position);
                Vector2 anchored = new Vector2((uv.x - 0.5f) * size.x, (uv.y - 0.5f) * size.y);
                if (r.IsPlayer)
                {
                    minimapPlayerDot.anchoredPosition = anchored;
                }
                else if (rDot < minimapRivalDots.Length)
                {
                    minimapRivalDots[rDot].gameObject.SetActive(true);
                    minimapRivalDots[rDot].anchoredPosition = anchored;
                    rDot++;
                }
            }
            for (int i = rDot; i < minimapRivalDots.Length; i++)
                minimapRivalDots[i].gameObject.SetActive(false);
        }

        private Texture2D BuildMinimapTexture(TrackSpline spline)
        {
            const int S = 192;
            mapMinX = float.MaxValue; mapMaxX = float.MinValue;
            mapMinZ = float.MaxValue; mapMaxZ = float.MinValue;
            for (int i = 0; i < spline.SampleCount; i++)
            {
                Vector3 pt = spline.GetSamplePoint(i);
                if (pt.x < mapMinX) mapMinX = pt.x;
                if (pt.x > mapMaxX) mapMaxX = pt.x;
                if (pt.z < mapMinZ) mapMinZ = pt.z;
                if (pt.z > mapMaxZ) mapMaxZ = pt.z;
            }
            float pad = 26f;
            mapMinX -= pad; mapMaxX += pad; mapMinZ -= pad; mapMaxZ += pad;

            var cols = new Color32[S * S];
            for (int i = 0; i < spline.SampleCount; i++)
            {
                Vector2 uv = WorldToMapUV(spline.GetSamplePoint(i));
                int cx = Mathf.RoundToInt(uv.x * (S - 1));
                int cy = Mathf.RoundToInt(uv.y * (S - 1));
                for (int dy = -2; dy <= 2; dy++)
                {
                    for (int dx = -2; dx <= 2; dx++)
                    {
                        int px = cx + dx, py = cy + dy;
                        if (px >= 0 && px < S && py >= 0 && py < S)
                            cols[py * S + px] = new Color(0.84f, 0.88f, 0.94f, 0.92f);
                    }
                }
            }

            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
            tex.SetPixels32(cols);
            tex.Apply();
            return tex;
        }

        private Vector2 WorldToMapUV(Vector3 pos)
        {
            float span = Mathf.Max(1f, Mathf.Max(mapMaxX - mapMinX, mapMaxZ - mapMinZ));
            float offX = (span - (mapMaxX - mapMinX)) * 0.5f;
            float offZ = (span - (mapMaxZ - mapMinZ)) * 0.5f;
            return new Vector2(
                Mathf.Clamp01((pos.x - mapMinX + offX) / span),
                Mathf.Clamp01((pos.z - mapMinZ + offZ) / span));
        }

        // --- UI Factory Helpers ---
        private GameObject CreatePanel(Transform parent, string name, Vector2 min, Vector2 max, Color col)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            if (col.a > 0f)
            {
                var img = go.AddComponent<Image>();
                img.sprite = roundedSprite;
                img.type = Image.Type.Sliced;
                img.color = col;
            }
            return go;
        }

        private GameObject CreateGlassCard(Transform parent, string name, Vector2 min, Vector2 max, Color col)
        {
            var go = CreatePanel(parent, name, min, max, col);
            var outline = go.AddComponent<Outline>();
            outline.effectColor = BorderSubtle;
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            // Thin highlight rail reads as a machined broadcast panel rather than a flat rectangle.
            var accent = CreatePanel(go.transform, "CardRail", new Vector2(0.025f, 0.982f), new Vector2(0.28f, 0.995f), new Color(0.44f, 0.75f, 0.85f, 0.68f));
            accent.GetComponent<Image>().raycastTarget = false;
            return go;
        }

        private Image CreateFillBar(Transform parent, Color col)
        {
            var go = new GameObject("Fill");
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var img = go.AddComponent<Image>();
            img.sprite = roundedSprite;
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.color = col;
            img.raycastTarget = false;
            return img;
        }

        private Text MakeText(Transform parent, string name, string content, int size, FontStyle style, Color col,
            Vector2 min, Vector2 max, TextAnchor align)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var txt = go.AddComponent<Text>();
            txt.font = uiFont;
            txt.text = content;
            txt.fontSize = size;
            txt.fontStyle = style;
            txt.color = col;
            txt.alignment = align;
            txt.supportRichText = true;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.raycastTarget = false;
            return txt;
        }

        private GameObject MakeButton(Transform parent, string name, string label, Vector2 min, Vector2 max,
            Color bg, Color fg, int fontSize, UnityEngine.Events.UnityAction onClick, out Text labelText)
        {
            var go = CreatePanel(parent, name, min, max, bg);
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = go.GetComponent<Image>();
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.86f, 0.95f, 1f);
            colors.pressedColor = new Color(0.68f, 0.78f, 0.88f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(0.48f, 0.52f, 0.56f, 0.55f);
            colors.fadeDuration = 0.12f;
            btn.colors = colors;
            go.AddComponent<PremiumButtonFeedback>();
            btn.onClick.AddListener(onClick);
            var outline = go.AddComponent<Outline>();
            outline.effectColor = BorderSubtle;
            outline.effectDistance = new Vector2(1f, -1f);
            labelText = MakeText(go.transform, "Lbl", label, fontSize, FontStyle.Bold, fg, new Vector2(0.035f, 0.035f), new Vector2(0.965f, 0.965f), TextAnchor.MiddleCenter);
            labelText.resizeTextForBestFit = true;
            labelText.resizeTextMinSize = Mathf.Max(12, Mathf.FloorToInt(fontSize * 0.65f));
            labelText.resizeTextMaxSize = fontSize;
            labelText.verticalOverflow = VerticalWrapMode.Truncate;
            return go;
        }

        private void MakeHoldButton(Transform parent, string name, string label, Vector2 min, Vector2 max,
            Color bg, Color fg, int fontSize, System.Action<bool> onHold)
        {
            var go = CreatePanel(parent, name, min, max, bg);
            var img = go.GetComponent<Image>();
            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(1f, 1f, 1f, 0.25f);
            outline.effectDistance = new Vector2(2f, -2f);
            MakeText(go.transform, "Lbl", label, fontSize, FontStyle.Bold, fg, Vector2.zero, Vector2.one, TextAnchor.MiddleCenter);

            var hold = go.AddComponent<HoldInput>();
            hold.Initialize(img, bg, onHold);
        }

        private void UpdateTouchSteer() => game.TouchSteer = (steerRightHeld ? 1f : 0f) - (steerLeftHeld ? 1f : 0f);

        private void ToggleMotion()
        {
            SaveData.ReducedMotion = !SaveData.ReducedMotion;
            ApexGraphics.SetSpeedPostFX(0f, false, false);
            SaveData.FlushNow();
        }

        private void ShowMenuNotice(string message, bool positive)
        {
            menuNoticeText.text = message;
            menuNoticeText.color = positive ? NeonLime : GoldCol;
            menuNoticeUntil = Time.unscaledTime + 3.5f;
        }

        private void OnDestroy()
        {
            if (minimapTexture != null) Destroy(minimapTexture);
            if (roundedSprite != null) { Destroy(roundedSprite.texture); Destroy(roundedSprite); }
            if (circleSprite != null) { Destroy(circleSprite.texture); Destroy(circleSprite); }
        }

        private static Sprite MakeRoundedSprite(int size, int radius)
        {
            var cols = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int dx = Mathf.Max(0, radius - x, x - (size - 1 - radius));
                    int dy = Mathf.Max(0, radius - y, y - (size - 1 - radius));
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(radius - dist + 0.5f);
                    cols[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.SetPixels32(cols);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
        }

        private static Sprite MakeCircleSprite(int size)
        {
            var cols = new Color32[size * size];
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(half, half));
                    float a = Mathf.Clamp01(half - d + 0.5f);
                    cols[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.SetPixels32(cols);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }
    }
}
