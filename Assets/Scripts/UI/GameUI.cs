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

            int bonus = SaveData.ClaimDailyLoginBonus();
            if (bonus > 0) game.ShowPopup($"DAILY LOGIN BONUS +{bonus} COINS!", 2.5f);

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
            if (sa == lastSafeArea || Screen.width <= 0 || Screen.height <= 0) return;
            lastSafeArea = sa;
            safeRoot.anchorMin = new Vector2(sa.x / Screen.width, sa.y / Screen.height);
            safeRoot.anchorMax = new Vector2((sa.x + sa.width) / Screen.width, (sa.y + sa.height) / Screen.height);
        }

        private void BuildMenuScreen()
        {
            menuPanel = CreatePanel(safeRoot, "MenuPanel", Vector2.zero, Vector2.one, Color.clear);

            // Top broadcast header bar
            var topBar = CreateGlassCard(menuPanel.transform, "TopBar", new Vector2(0.02f, 0.88f), new Vector2(0.98f, 0.98f), BgGlass);
            MakeText(topBar.transform, "Logo", "APEX FORMULA", 38, FontStyle.BoldAndItalic, Color.white,
                new Vector2(0.02f, 0.1f), new Vector2(0.28f, 0.9f), TextAnchor.MiddleLeft);
            MakeText(topBar.transform, "Ver", "v2.0 AAA", 18, FontStyle.Bold, NeonLime,
                new Vector2(0.23f, 0.25f), new Vector2(0.32f, 0.75f), TextAnchor.MiddleLeft);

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

            // LEFT CARD: Race Weekend Setup (Mode, Circuit, Weather, Difficulty, Tyres)
            var leftCard = CreateGlassCard(menuPanel.transform, "LeftCard", new Vector2(0.02f, 0.06f), new Vector2(0.33f, 0.85f), BgGlass);

            MakeText(leftCard.transform, "SecMode", "RACE MODE", 17, FontStyle.Bold, TextMuted,
                new Vector2(0.05f, 0.90f), new Vector2(0.95f, 0.96f), TextAnchor.MiddleLeft);
            MakeButton(leftCard.transform, "ModePrev", "◀", new Vector2(0.05f, 0.80f), new Vector2(0.18f, 0.89f), BgGlassLight, Color.white, 24, () =>
            {
                selMode = (selMode + ModeNames.Length - 1) % ModeNames.Length;
                game.Audio.PlayClick();
                RefreshMenu();
            }, out _);
            modeTitleText = MakeText(leftCard.transform, "ModeTitle", "GRAND PRIX", 25, FontStyle.Bold, Color.white,
                new Vector2(0.19f, 0.80f), new Vector2(0.81f, 0.89f), TextAnchor.MiddleCenter);
            MakeButton(leftCard.transform, "ModeNext", "▶", new Vector2(0.82f, 0.80f), new Vector2(0.95f, 0.89f), BgGlassLight, Color.white, 24, () =>
            {
                selMode = (selMode + 1) % ModeNames.Length;
                game.Audio.PlayClick();
                RefreshMenu();
            }, out _);
            modeDescText = MakeText(leftCard.transform, "ModeDesc", "", 18, FontStyle.Normal, TextMuted,
                new Vector2(0.05f, 0.70f), new Vector2(0.95f, 0.79f), TextAnchor.UpperLeft);

            // Circuit Selector (6 circuits)
            MakeText(leftCard.transform, "SecTrack", "CIRCUIT (6 GRAND PRIX)", 17, FontStyle.Bold, TextMuted,
                new Vector2(0.05f, 0.62f), new Vector2(0.95f, 0.68f), TextAnchor.MiddleLeft);
            MakeButton(leftCard.transform, "TrackPrev", "◀", new Vector2(0.05f, 0.52f), new Vector2(0.18f, 0.61f), BgGlassLight, Color.white, 24, () =>
            {
                selTrack = (selTrack + CircuitDef.All.Length - 1) % CircuitDef.All.Length;
                game.SetPreviewSettings(selTrack, selRain, browseLivery);
                game.Audio.PlayClick();
                RefreshMenu();
            }, out _);
            trackTitleText = MakeText(leftCard.transform, "TrackTitle", "HARBOUR GP", 24, FontStyle.Bold, NeonLime,
                new Vector2(0.19f, 0.52f), new Vector2(0.81f, 0.61f), TextAnchor.MiddleCenter);
            MakeButton(leftCard.transform, "TrackNext", "▶", new Vector2(0.82f, 0.52f), new Vector2(0.95f, 0.61f), BgGlassLight, Color.white, 24, () =>
            {
                selTrack = (selTrack + 1) % CircuitDef.All.Length;
                game.SetPreviewSettings(selTrack, selRain, browseLivery);
                game.Audio.PlayClick();
                RefreshMenu();
            }, out _);
            trackMetaText = MakeText(leftCard.transform, "TrackMeta", "", 17, FontStyle.Normal, TextMuted,
                new Vector2(0.05f, 0.40f), new Vector2(0.95f, 0.51f), TextAnchor.UpperLeft);

            // Conditions & Strategy toggles (Difficulty, Weather, Tyre Compound)
            MakeButton(leftCard.transform, "DiffBtn", "AI: PRO", new Vector2(0.05f, 0.27f), new Vector2(0.48f, 0.37f), BgGlassLight, Color.white, 20, () =>
            {
                selDiff = (selDiff + 1) % DiffNames.Length;
                game.Audio.PlayClick();
                RefreshMenu();
            }, out diffBtnText);

            MakeButton(leftCard.transform, "WeatherBtn", "DRY", new Vector2(0.52f, 0.27f), new Vector2(0.95f, 0.37f), BgGlassLight, ErsCyan, 20, () =>
            {
                selRain = !selRain;
                if (selRain) selTyre = (int)TyreCompound.Wet;
                else if (selTyre == (int)TyreCompound.Wet) selTyre = (int)TyreCompound.Soft;
                game.SetPreviewSettings(selTrack, selRain, browseLivery);
                game.Audio.PlayClick();
                RefreshMenu();
            }, out weatherBtnText);

            MakeButton(leftCard.transform, "TyreBtn", "TYRE: SOFT", new Vector2(0.05f, 0.14f), new Vector2(0.95f, 0.24f), BgGlassLight, Color.white, 20, () =>
            {
                selTyre = (selTyre + 1) % 4;
                SaveData.SelectedCompound = (TyreCompound)selTyre;
                game.BuildShowroomPreview();
                game.Audio.PlayClick();
                RefreshMenu();
            }, out tyreBtnText);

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
                }
                else if (SaveData.TryBuyLivery(browseLivery))
                {
                    game.Audio.PlayCheer();
                    game.ShowPopup($"UNLOCKED {CarFactory.Liveries[browseLivery].Name.ToUpper()}!", 1.8f);
                }
                else
                {
                    game.ShowPopup("NOT ENOUGH COINS — WIN RACES OR MISSIONS!", 1.5f);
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
                }, out _);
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
                Vector2.zero, Vector2.one, TextAnchor.MiddleCenter);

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
                held => game.TouchSteer = held ? -1f : (game.TouchSteer < 0f ? 0f : game.TouchSteer));
            MakeHoldButton(steerButtonsObj.transform, "SteerRight", "▶", new Vector2(0.53f, 0f), new Vector2(1.00f, 1f), BgGlassLight, Color.white, 48,
                held => game.TouchSteer = held ? 1f : (game.TouchSteer > 0f ? 0f : game.TouchSteer));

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
            var card = CreateGlassCard(pausePanel.transform, "PauseCard", new Vector2(0.28f, 0.12f), new Vector2(0.72f, 0.88f), BgGlass);

            MakeText(card.transform, "Title", "RACE PAUSED", 38, FontStyle.BoldAndItalic, Color.white,
                new Vector2(0.08f, 0.84f), new Vector2(0.92f, 0.96f), TextAnchor.MiddleCenter);

            MakeButton(card.transform, "CtrlBtn", "CONTROLS: BUTTONS", new Vector2(0.08f, 0.68f), new Vector2(0.92f, 0.79f), BgGlassLight, ErsCyan, 22, () =>
            {
                SaveData.Controls = (ControlScheme)(((int)SaveData.Controls + 1) % 2);
                RefreshPause();
            }, out pauseCtrlText);

            MakeButton(card.transform, "AutoBtn", "AUTO-ACCEL: OFF", new Vector2(0.08f, 0.55f), new Vector2(0.48f, 0.65f), BgGlassLight, Color.white, 19, () =>
            {
                SaveData.AutoAccel = !SaveData.AutoAccel;
                RefreshPause();
            }, out pauseAutoText);

            MakeButton(card.transform, "SfxBtn", "SOUND: ON", new Vector2(0.52f, 0.55f), new Vector2(0.92f, 0.65f), BgGlassLight, Color.white, 19, () =>
            {
                SaveData.SoundOn = !SaveData.SoundOn;
                game.Audio.ApplySoundEnabled(SaveData.SoundOn);
                RefreshPause();
            }, out pauseSoundText);

            MakeButton(card.transform, "HapBtn", "HAPTICS: ON", new Vector2(0.08f, 0.42f), new Vector2(0.48f, 0.52f), BgGlassLight, Color.white, 19, () =>
            {
                SaveData.HapticsOn = !SaveData.HapticsOn;
                RefreshPause();
            }, out pauseHapticText);

            MakeButton(card.transform, "QualBtn", "GFX: AUTO", new Vector2(0.52f, 0.42f), new Vector2(0.92f, 0.52f), BgGlassLight, Color.white, 19, () =>
            {
                SaveData.Quality = (QualityTier)(((int)SaveData.Quality + 1) % 5);
                ApexGraphics.ApplyQualityTier(SaveData.Quality);
                RefreshPause();
            }, out pauseQualText);

            MakeButton(card.transform, "ResumeBtn", "RESUME RACE", new Vector2(0.08f, 0.24f), new Vector2(0.92f, 0.37f), NeonLime, Color.black, 28, () =>
            {
                game.SetPaused(false);
            }, out _);

            MakeButton(card.transform, "RestartBtn", "RESTART", new Vector2(0.08f, 0.08f), new Vector2(0.48f, 0.20f), BgGlassLight, Color.white, 22, () =>
            {
                game.StartRace(game.Mode, game.CircuitIndex, game.Difficulty, game.Rain, (TyreCompound)selTyre);
            }, out _);

            MakeButton(card.transform, "ExitBtn", "EXIT TO GARAGE", new Vector2(0.52f, 0.08f), new Vector2(0.92f, 0.20f), RaceRed, Color.white, 22, () =>
            {
                game.BackToMenu();
            }, out _);
        }

        private void BuildPhotoOverlay()
        {
            photoPanel = CreatePanel(safeRoot, "PhotoPanel", Vector2.zero, Vector2.one, Color.clear);
            var bar = CreateGlassCard(photoPanel.transform, "PhotoBar", new Vector2(0.28f, 0.04f), new Vector2(0.72f, 0.14f), BgGlass);
            MakeText(bar.transform, "Hint", "DRAG / A-D TO ORBIT", 19, FontStyle.Bold, TextMuted,
                new Vector2(0.04f, 0f), new Vector2(0.45f, 1f), TextAnchor.MiddleLeft);
            MakeButton(bar.transform, "SnapBtn", "SNAP PHOTO", new Vector2(0.46f, 0.14f), new Vector2(0.75f, 0.86f), NeonLime, Color.black, 20, () =>
            {
                photoPanel.SetActive(false);
                game.CapturePhotoScreenshot(_ => photoPanel.SetActive(true));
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
            MakeButton(bot.transform, "SlowBtn", "SLOW-MO", new Vector2(0.05f, 0.14f), new Vector2(0.48f, 0.86f), BgGlassLight, ErsCyan, 21, () =>
            {
                game.ToggleReplaySlowMo();
            }, out _);
            MakeButton(bot.transform, "BackBtn", "RESULTS", new Vector2(0.52f, 0.14f), new Vector2(0.95f, 0.86f), NeonLime, Color.black, 21, () =>
            {
                game.BackToMenu();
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
                game.StartRace(game.Mode, game.CircuitIndex, game.Difficulty, game.Rain, (TyreCompound)selTyre);
            }, out _);

            MakeButton(card.transform, "ReplayBtn", "HIGHLIGHT REPLAY", new Vector2(0.32f, 0.05f), new Vector2(0.56f, 0.17f), BgGlassLight, ErsCyan, 21, () =>
            {
                game.StartHighlightReplay();
            }, out _);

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
                SyncPanels();
                if (game.Phase == RacePhase.Menu) RefreshMenu();
                else if (game.Phase == RacePhase.Finished) RefreshResults();
            }

            pausePanel.SetActive(game.Paused);
            photoPanel.SetActive(game.PhotoMode);
            if (game.Paused) RefreshPause();

            if (game.Phase == RacePhase.Countdown || game.Phase == RacePhase.Racing || game.Phase == RacePhase.PitStop)
            {
                hudPanel.SetActive(!game.PhotoMode);
                UpdateHud();
            }
        }

        private void SyncPanels()
        {
            menuPanel.SetActive(game.Phase == RacePhase.Menu);
            hudPanel.SetActive(game.Phase == RacePhase.Countdown || game.Phase == RacePhase.Racing || game.Phase == RacePhase.PitStop);
            resultsPanel.SetActive(game.Phase == RacePhase.Finished);
            replayPanel.SetActive(game.Phase == RacePhase.Replay);
            pausePanel.SetActive(game.Paused);
            photoPanel.SetActive(game.PhotoMode);
        }

        private void RefreshMenu()
        {
            coinsText.text = $"{SaveData.Coins:N0} CR";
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

            modeTitleText.text = ModeNames[selMode];
            modeDescText.text = ModeDescs[selMode];

            var def = CircuitDef.All[selTrack];
            trackTitleText.text = def.Name.ToUpper();
            float best = SaveData.GetBestLap(selTrack);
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

        private void RefreshPause()
        {
            pauseCtrlText.text = $"CONTROLS: {SaveData.Controls.ToString().ToUpper()}";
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

            // Live Top-5 Timing Tower
            var sorted = new List<RacerState>(game.Racers);
            sorted.Sort((a, b) => a.Position.CompareTo(b.Position));
            string tower = "";
            int showCount = Mathf.Min(5, sorted.Count);
            for (int i = 0; i < showCount; i++)
            {
                var r = sorted[i];
                string hl = r.IsPlayer ? "<color=#9EEB05>" : "";
                string end = r.IsPlayer ? "</color>" : "";
                tower += $"{hl}P{r.Position:00}  {r.Code}  {(r.IsPlayer ? "YOU" : r.Name)}{end}\n";
            }
            if (p.Position > 5) tower += $"<color=#9EEB05>P{p.Position:00}  {p.Code}  YOU</color>";
            hudTowerText.text = tower;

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
            bool showPop = game.PopupT > 0f && !string.IsNullOrEmpty(game.PopupText);
            hudPopupObj.SetActive(showPop);
            if (showPop) hudPopupText.text = game.PopupText;

            hudComboText.text = game.Drafting
                ? "SLIPSTREAM TOW!"
                : (game.Combo > 0 ? $"COMBO x{game.Combo}  •  SCORE {game.Score}" : "");

            hudBrakeCue.gameObject.SetActive(game.CornerBrakeHint && game.Phase == RacePhase.Racing);

            // Control scheme visibility
            bool isTilt = SaveData.Controls == ControlScheme.Tilt;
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
                minimapImg.texture = BuildMinimapTexture(game.Spline);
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
            btn.onClick.AddListener(onClick);
            var outline = go.AddComponent<Outline>();
            outline.effectColor = BorderSubtle;
            outline.effectDistance = new Vector2(1f, -1f);
            labelText = MakeText(go.transform, "Lbl", label, fontSize, FontStyle.Bold, fg, Vector2.zero, Vector2.one, TextAnchor.MiddleCenter);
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

            var trigger = go.AddComponent<EventTrigger>();
            AddTrigger(trigger, EventTriggerType.PointerDown, _ =>
            {
                img.color = Color.Lerp(bg, Color.white, 0.28f);
                go.transform.localScale = Vector3.one * 0.95f;
                onHold(true);
            });
            AddTrigger(trigger, EventTriggerType.PointerUp, _ =>
            {
                img.color = bg;
                go.transform.localScale = Vector3.one;
                onHold(false);
            });
            AddTrigger(trigger, EventTriggerType.PointerExit, _ =>
            {
                img.color = bg;
                go.transform.localScale = Vector3.one;
                onHold(false);
            });
        }

        private static void AddTrigger(EventTrigger et, EventTriggerType type, UnityEngine.Events.UnityAction<BaseEventData> cb)
        {
            var entry = new EventTrigger.Entry { eventID = type };
            entry.callback.AddListener(cb);
            et.triggers.Add(entry);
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
