using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Globalization;
using UnityEngine;

namespace ApexFormula
{
    public class RacerState
    {
        public string Name;
        public string Code;
        public int LiveryIndex;
        public GameObject Go;
        public CarVisual Vis;
        public bool IsPlayer;
        public float S;            // distance along spline (can exceed TotalLength across laps)
        public float Lat;          // lateral offset from centerline (m)
        public float LatVel;
        public float Speed;        // m/s
        public int Lap;
        public int Position;
        public float Skill;
        public float Aggression;
        public float TargetLane;
        public TyreCompound Compound;
        public float TyreHealth = 1f;   // 1..0
        public float TyreTemp = 0.55f;  // 0..1 (optimal 0.55..0.82)
        public float Damage = 0f;       // 0..1
        public float Ers = 1f;          // 0..1
        public bool DrsOpen;
        public bool Eliminated;
        public bool Finished;
        public float FinishTime;
        public float SteerVis;
        public bool Braking;
        public float Slip01;
        public bool OnKerb;
        public float ContactCd;
        public float NearMissCd;
        public float VisRoll;
        public float VisPitch;
        public float VisYaw;
        public Vector3 SmoothPos;
        public Quaternion SmoothRot;
        public bool VisInit;
    }

    public struct ReplaySample
    {
        public float Time;
        public float PlayerS;
        public float PlayerLat;
        public float PlayerSpeed;
        public float PlayerSteer;
        public bool PlayerDrs;
    }

    /// <summary>
    /// Core AAA Grand Prix racing simulation with 120Hz fixed-timestep sub-stepping,
    /// aerodynamic downforce & slipstream physics, DRS/ERS/Pit-Stop strategy,
    /// 12-car tactical AI, 5 game modes, Ghost Time Trial, Highlight Replay,
    /// 4 damped cameras, and Photo Mode.
    /// </summary>
    public class RaceGame : MonoBehaviour
    {
        public static RaceGame Instance { get; private set; }

        public RacePhase Phase { get; private set; } = RacePhase.Menu;
        public RaceMode Mode { get; private set; } = RaceMode.GrandPrix;
        public int CircuitIndex { get; private set; }
        public DifficultyLevel Difficulty { get; private set; } = DifficultyLevel.Pro;
        public bool Rain { get; private set; }
        public CameraViewMode CameraMode { get; private set; } = CameraViewMode.TCam;

        public CircuitDef Circuit { get; private set; }
        public TrackSpline Spline { get; private set; }
        public List<RacerState> Racers { get; } = new();
        public RacerState Player { get; private set; }
        public AudioSynth Audio { get; private set; }

        // Live telemetry & HUD state
        public float RaceTime { get; private set; }
        public float CountdownT { get; private set; }
        public int LightsOn { get; private set; }
        public int TotalLaps { get; private set; } = 3;
        public int StartPosition { get; private set; } = 12;
        public float BestLapThisRace { get; private set; }
        public float LastLapTime { get; private set; }
        public float CurrentLapTime => Mode == RaceMode.TimeTrial && !timeTrialLapStarted ? 0f : Mathf.Max(0f, RaceTime - lapStartTime);
        public float GhostDeltaSeconds { get; private set; }
        public float SurvivalClock { get; private set; }
        public float PitTimer { get; private set; }
        public bool CanPitNow { get; private set; }
        public bool InDrsZone { get; private set; }
        public bool Drafting { get; private set; }
        public float DraftStrength { get; private set; }
        public bool ErsActive { get; private set; }
        public bool CornerBrakeHint { get; private set; }
        public float PlayerGapAhead { get; private set; }
        public int Combo { get; private set; }
        public float ComboT { get; private set; }
        public int Score { get; private set; }
        public string PopupText { get; private set; } = "";
        public float PopupT { get; private set; }
        public string LaunchGrade { get; private set; } = "";
        public float ReactionMs { get; private set; }
        public bool PhotoMode { get; private set; }
        public bool ReplaySlowMo { get; private set; }
        public bool Paused { get; private set; }

        // Results payload
        public string ResultHeadline { get; private set; } = "";
        public string ResultDetail { get; private set; } = "";
        public int CoinsEarned { get; private set; }
        public int XpEarned { get; private set; }
        public bool LeveledUp { get; private set; }
        public float PhotoFinishMargin { get; private set; }
        public List<string> UnlockFeed { get; } = new();

        public float SpeedKmh => Player != null ? Player.Speed * 3.6f : 0f;
        public int Gear => ComputeGear(SpeedKmh);
        public float Rpm01 => ComputeRpm01(SpeedKmh, Gear);

        // Touch / UI inputs
        public float TouchSteer;
        public bool TouchGas;
        public bool TouchBrake;
        public bool TouchErs;
        public bool RequestPitToggle;
        public int PreviewLivery;

        // Showroom orbit
        public float MenuOrbitYaw { get; set; } = 28f;
        public float MenuOrbitPitch { get; set; } = 14f;
        public float MenuOrbitDist { get; set; } = 6.2f;

        private GameObject trackRoot;
        private GameObject carsRoot;
        private GameObject showroomStage;
        private GantryLights gantryLights;
        private ParticleSystem sparkFx;
        private ParticleSystem sprayFx;
        private ParticleSystem rainFx;
        private Camera mainCam;

        private float lapStartTime;
        private float physicsAccum;
        private float sprintLimit = 60f;
        private int lastGear = 1;
        private int lastLights = 0;
        private float launchBonusT;
        private float launchBogT;
        private bool gasHeldPreStart;
        private bool reactionRecorded;
        private float shakeAmt;
        private float fovCurrent = 62f;
        private Vector3 camPosSmooth;
        private Vector3 camPosVel;
        private Vector3 camLookSmooth;
        private Vector3 camLookVel;
        private bool camInit;

        // Ghost & Replay buffers
        private readonly List<Vector2> ghostRecord = new();
        private readonly List<Vector2> ghostPlay = new();
        private GameObject ghostGo;
        private CarVisual ghostVis;
        private float ghostSampleT;

        private readonly List<ReplaySample> replayBuf = new();
        private readonly List<RacerState> positionScratch = new();
        private bool timeTrialLapStarted;
        private float replaySampleT;
        private float replayPlayT;
        private ReplaySample beforeReplay;
        private int maxRaceCombo;
        private bool lapFinishPending;
        private bool photoCaptureInProgress;
        public bool PhotoCaptureInProgress => photoCaptureInProgress;
        public bool HasReplay => replayBuf.Count >= 15;
        public float ReplayProgress => replayBuf.Count < 2 ? 0f : Mathf.InverseLerp(replayBuf[0].Time, replayBuf[replayBuf.Count - 1].Time, replayPlayT);

        // Auto-quality FPS sampler
        private float fpsTimer;
        private int fpsFrames;
        private int lowFpsStreak;
        private QualityTier runtimeTier = QualityTier.High;

        private static readonly (string name, string code)[] RivalDrivers =
        {
            ("DUARTE", "DUA"), ("HALE", "HAL"), ("HEJSA", "HEJ"), ("SATO", "SAT"),
            ("VANCE", "VAN"), ("MORETTI", "MOR"), ("KOWALSKI", "KOW"), ("SILVA", "SIL"),
            ("LINDQVIST", "LIN"), ("ROSSI", "ROS"), ("CHEN", "CHE")
        };

        private static readonly int[] ChampPoints = { 25, 18, 15, 12, 10, 8, 6, 4, 2, 1, 0, 0 };

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;

            Audio = gameObject.AddComponent<AudioSynth>();
            PreviewLivery = SaveData.SelectedLivery;
            runtimeTier = SaveData.Quality == QualityTier.Auto ? ApexGraphics.RecommendedInitialTier() : SaveData.Quality;
            ApexGraphics.ApplyQualityTier(SaveData.Quality);

            SetupCamera();
            SetupParticles();
            LoadCircuit(0, false);
            BuildShowroomPreview();
        }

        private void SetupCamera()
        {
            mainCam = Camera.main;
            if (mainCam == null)
            {
                var cgo = new GameObject("Main Camera");
                cgo.tag = "MainCamera";
                mainCam = cgo.AddComponent<Camera>();
                cgo.AddComponent<AudioListener>();
            }
            mainCam.clearFlags = CameraClearFlags.Skybox;
            mainCam.nearClipPlane = 0.15f;
            mainCam.farClipPlane = 900f;
            mainCam.fieldOfView = 62f;

            // Enable URP Post-Processing on the camera
            var camData = mainCam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>()
                          ?? mainCam.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camData.antialiasing = UnityEngine.Rendering.Universal.AntialiasingMode.FastApproximateAntialiasing;
        }

        private void SetupParticles()
        {
            sparkFx = MakeParticleSystem("FloorSparks", new Color(1.0f, 0.72f, 0.22f), 0.14f, 0.35f, 16f, true);
            sprayFx = MakeParticleSystem("WetSpray", new Color(0.75f, 0.84f, 0.92f, 0.45f), 0.65f, 0.55f, 7f, false);
            rainFx = MakeRainSystem();
        }

        public void LoadCircuit(int index, bool rain)
        {
            CircuitIndex = Mathf.Clamp(index, 0, CircuitDef.All.Length - 1);
            Rain = rain;
            Circuit = CircuitDef.All[CircuitIndex];
            Spline = new TrackSpline(Circuit, 28);

            if (trackRoot != null) Destroy(trackRoot);
            trackRoot = TrackBuilder.BuildCircuit(Circuit, Spline, rain, out gantryLights);
            ApexGraphics.ApplyEnvironment(Circuit, rain);
            ApplyRainFX(rain);
        }

        public void SetPreviewSettings(int circuitIdx, bool rain, int liveryIdx)
        {
            bool rebuildTrack = (circuitIdx != CircuitIndex) || (rain != Rain);
            PreviewLivery = Mathf.Clamp(liveryIdx, 0, CarFactory.Liveries.Length - 1);
            if (rebuildTrack) LoadCircuit(circuitIdx, rain);
            if (Phase == RacePhase.Menu) BuildShowroomPreview();
        }

        private void ApplyRainFX(bool rain)
        {
            TrackBuilder.SetRainVisuals(rain);
            if (rainFx != null)
            {
                var em = rainFx.emission;
                em.enabled = rain;
            }
        }

        private void ClearCars()
        {
            if (carsRoot != null) Destroy(carsRoot);
            carsRoot = new GameObject("CarsRoot");
            Racers.Clear();
            Player = null;
            if (ghostGo != null) { Destroy(ghostGo); ghostGo = null; ghostVis = null; }
        }

        public void BuildShowroomPreview()
        {
            ClearCars();
            if (showroomStage == null)
            {
                showroomStage = new GameObject("ShowroomTurntable");
                var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                disc.transform.SetParent(showroomStage.transform, false);
                disc.transform.localScale = new Vector3(7.2f, 0.08f, 7.2f);
                Destroy(disc.GetComponent<Collider>());
                var mat = new Material(ApexGraphics.FindSafeShader("Universal Render Pipeline/Lit"));
                mat.mainTexture = ApexGraphics.Carbon;
                mat.mainTextureScale = new Vector2(8f, 8f);
                mat.color = new Color(0.18f, 0.20f, 0.24f);
                mat.SetFloat("_Metallic", 0.65f);
                mat.SetFloat("_Smoothness", 0.90f);
                disc.GetComponent<Renderer>().sharedMaterial = mat;
            }

            Vector3 stagePos = Spline.PosAt(6f, 0f, 0.04f);
            showroomStage.SetActive(true);
            showroomStage.transform.position = stagePos;
            showroomStage.transform.rotation = Quaternion.LookRotation(Spline.ForwardAt(6f), Spline.UpAt(6f));

            var hero = CarFactory.CreateCar(PreviewLivery, SaveData.SelectedCompound, false, out var vis);
            hero.transform.SetParent(carsRoot.transform, false);
            hero.transform.position = stagePos + Vector3.up * 0.06f;
            hero.transform.rotation = showroomStage.transform.rotation;

            Player = new RacerState
            {
                Name = "YOU",
                Code = CarFactory.Liveries[PreviewLivery].TeamCode,
                LiveryIndex = PreviewLivery,
                Go = hero,
                Vis = vis,
                IsPlayer = true,
                Compound = SaveData.SelectedCompound
            };
            Racers.Add(Player);
            camInit = false;
        }

        public static void GetDailySettings(out int circuitIdx, out bool rain, out TyreCompound compound)
        {
            var rng = new System.Random(SaveData.DailySeed);
            circuitIdx = rng.Next(0, CircuitDef.All.Length);
            rain = rng.NextDouble() < 0.35;
            compound = rain ? TyreCompound.Wet : TyreCompound.Soft;
        }

        public void StartRace(RaceMode mode, int circuitIdx, DifficultyLevel diff, bool rain, TyreCompound compound)
        {
            ResetTouchInputs();
            Paused = false;
            Time.timeScale = 1f;
            PhotoMode = false;
            ReplaySlowMo = false;
            Mode = mode;
            Difficulty = diff;

            if (mode == RaceMode.Daily)
            {
                GetDailySettings(out circuitIdx, out rain, out compound);
                diff = DifficultyLevel.Pro;
                Difficulty = diff;
            }

            if (circuitIdx != CircuitIndex || rain != Rain) LoadCircuit(circuitIdx, rain);
            if (showroomStage != null) showroomStage.SetActive(false);

            ClearCars();
            SaveData.SelectedCompound = compound;
            if (SaveData.IsLiveryUnlocked(PreviewLivery)) SaveData.SelectedLivery = PreviewLivery;

            TotalLaps = mode switch
            {
                RaceMode.GrandPrix => 3,
                RaceMode.Survival => 5,
                RaceMode.TimeTrial => 3,
                _ => 2
            };

            int gridCount = mode == RaceMode.TimeTrial ? 1 : 12;
            StartPosition = gridCount;

            float baseDiff = diff switch
            {
                DifficultyLevel.Rookie => 0.85f,
                DifficultyLevel.Pro => 0.94f,
                DifficultyLevel.Ace => 1.01f,
                _ => 1.08f
            };

            for (int i = 0; i < gridCount; i++)
            {
                bool isPlayer = (i == gridCount - 1);
                int livIdx = isPlayer ? SaveData.SelectedLivery : (i % CarFactory.Liveries.Length);
                if (!isPlayer && livIdx == SaveData.SelectedLivery) livIdx = (livIdx + 1) % CarFactory.Liveries.Length;

                TyreCompound comp = isPlayer ? compound : (rain ? TyreCompound.Wet : (TyreCompound)(i % 3));
                var go = CarFactory.CreateCar(livIdx, comp, false, out var vis);
                go.transform.SetParent(carsRoot.transform, false);

                float gridS = -8f - i * 6.8f;
                float gridLat = (i % 2 == 0) ? -2.8f : 2.8f;

                var r = new RacerState
                {
                    Name = isPlayer ? "YOU" : RivalDrivers[i % RivalDrivers.Length].name,
                    Code = isPlayer ? CarFactory.Liveries[livIdx].TeamCode : RivalDrivers[i % RivalDrivers.Length].code,
                    LiveryIndex = livIdx,
                    Go = go,
                    Vis = vis,
                    IsPlayer = isPlayer,
                    S = gridS,
                    Lat = gridLat,
                    TargetLane = gridLat,
                    Lap = 1,
                    Position = i + 1,
                    Compound = comp,
                    Skill = baseDiff + ((gridCount - 1 - i) / (float)Mathf.Max(1, gridCount)) * 0.08f + UnityEngine.Random.Range(-0.02f, 0.02f),
                    Aggression = UnityEngine.Random.Range(0.35f, 0.92f)
                };
                PlaceRacerImmediate(r);
                Racers.Add(r);
                if (isPlayer) Player = r;
            }

            // Load Time Trial Ghost
            ghostRecord.Clear();
            ghostPlay.Clear();
            if (mode == RaceMode.TimeTrial) LoadGhost();

            // Reset race state
            Audio?.SetDrivingAudioPaused(false);
            RaceTime = 0f;
            timeTrialLapStarted = false;
            physicsAccum = 0f;
            replaySampleT = ghostSampleT = 0f;
            lapFinishPending = false;
            maxRaceCombo = 0;
            shakeAmt = 0f;
            CanPitNow = InDrsZone = Drafting = ErsActive = CornerBrakeHint = false;
            DraftStrength = PlayerGapAhead = 0f;
            lapStartTime = 0f;
            BestLapThisRace = 0f;
            LastLapTime = 0f;
            GhostDeltaSeconds = 0f;
            SurvivalClock = 14f;
            PitTimer = 0f;
            Combo = 0;
            ComboT = 0f;
            Score = 0;
            LaunchGrade = "";
            ReactionMs = 0f;
            launchBonusT = 0f;
            launchBogT = 0f;
            gasHeldPreStart = false;
            reactionRecorded = false;
            CountdownT = 4.6f;
            lastLights = 0;
            LightsOn = 0;
            lastGear = 1;
            replayBuf.Clear();
            UnlockFeed.Clear();
            Phase = RacePhase.Countdown;
            camInit = false;
            ShowPopup($"{Circuit.Name.ToUpper()}  •  LIGHTS READY", 1.8f);
        }

        public void BackToMenu()
        {
            ResetTouchInputs();
            Paused = false;
            Time.timeScale = 1f;
            PhotoMode = false;
            ReplaySlowMo = false;
            Phase = RacePhase.Menu;
            Audio?.SetDrivingAudioPaused(false);
            if (gantryLights != null) gantryLights.SetLights(0);
            BuildShowroomPreview();
            SaveData.FlushNow();
        }

        public void SetPaused(bool p)
        {
            if (Phase != RacePhase.Racing && Phase != RacePhase.Countdown && Phase != RacePhase.PitStop) return;
            if (p) ResetTouchInputs();
            Paused = p;
            Time.timeScale = p || PhotoMode ? 0f : 1f;
            Audio?.SetDrivingAudioPaused(p || PhotoMode);
        }

        public void CycleCamera()
        {
            CameraMode = (CameraViewMode)(((int)CameraMode + 1) % 4);
            camInit = false;
            ShowPopup($"CAM: {CameraMode.ToString().ToUpper()}", 1.1f);
            Audio?.PlayClick();
        }

        public void TogglePhotoMode()
        {
            if (photoCaptureInProgress || Paused || (Phase != RacePhase.Racing && Phase != RacePhase.Countdown)) return;
            ResetTouchInputs();
            PhotoMode = !PhotoMode;
            Time.timeScale = PhotoMode ? 0f : (Paused ? 0f : 1f);
            Audio?.SetDrivingAudioPaused(PhotoMode || Paused);
            Audio?.PlayClick();
        }

        public void ToggleReplaySlowMo()
        {
            ReplaySlowMo = !ReplaySlowMo;
            Audio?.PlayClick();
        }

        public void StartHighlightReplay()
        {
            if (Phase != RacePhase.Finished) return;
            if (!HasReplay)
            {
                ShowPopup("REPLAY NOT READY YET", 1.2f);
                return;
            }
            beforeReplay = new ReplaySample { PlayerS = Player.S, PlayerLat = Player.Lat, PlayerSpeed = Player.Speed, PlayerSteer = Player.SteerVis, PlayerDrs = Player.DrsOpen };
            Phase = RacePhase.Replay;
            replayPlayT = replayBuf[0].Time;
            ReplaySlowMo = false;
            camInit = false;
        }

        public void EndHighlightReplay()
        {
            if (Phase != RacePhase.Replay) return;
            Player.S = beforeReplay.PlayerS;
            Player.Lat = beforeReplay.PlayerLat;
            Player.Speed = beforeReplay.PlayerSpeed;
            Player.SteerVis = beforeReplay.PlayerSteer;
            Player.DrsOpen = beforeReplay.PlayerDrs;
            PlaceRacerImmediate(Player);
            ReplaySlowMo = false;
            Phase = RacePhase.Finished;
            camInit = false;
        }

        public void CapturePhotoScreenshot(Action<string> onSaved)
        {
            if (!PhotoMode || photoCaptureInProgress) return;
            photoCaptureInProgress = true;
            StartCoroutine(CapturePhotoRoutine(onSaved));
        }

        private IEnumerator CapturePhotoRoutine(Action<string> onSaved)
        {
            Audio?.PlayShutter();
            yield return new WaitForEndOfFrame();
            if (!PhotoMode)
            {
                photoCaptureInProgress = false;
                onSaved?.Invoke(null);
                yield break;
            }
            Texture2D texture = null;
            string savedPath = null;
            try
            {
                texture = ScreenCapture.CaptureScreenshotAsTexture();
                string fileName = $"apex_photo_{DateTime.Now:yyyyMMdd_HHmmss_fff}.png";
                string fullPath = Path.Combine(Application.persistentDataPath, fileName);
                File.WriteAllBytes(fullPath, texture.EncodeToPNG());
                if (new FileInfo(fullPath).Length <= 0) throw new IOException("Empty photo output.");
                SaveData.PhotosTaken++;
                SaveData.FlushNow();
                savedPath = fullPath;
            }
            catch (Exception e) { Debug.LogWarning($"[ApexFormula] Photo save failed: {e.Message}"); }
            finally { if (texture != null) Destroy(texture); photoCaptureInProgress = false; }
            onSaved?.Invoke(savedPath);
        }

        public void ResetTouchInputs()
        {
            TouchSteer = 0f;
            TouchGas = TouchBrake = TouchErs = RequestPitToggle = false;
        }

        private void OnApplicationPause(bool paused)
        {
            if (!paused) return;
            ResetTouchInputs();
            if (PhotoMode) PhotoMode = false;
            SetPaused(true);
            SaveData.FlushNow();
        }

        private void OnApplicationFocus(bool focused)
        {
            if (focused) return;
            ResetTouchInputs();
            if (PhotoMode) PhotoMode = false;
            SetPaused(true);
            SaveData.FlushNow();
        }

        private void OnApplicationQuit() => SaveData.FlushNow();

        public void ShowPopup(string msg, float dur = 1.6f)
        {
            PopupText = msg;
            PopupT = dur;
        }

        private void Update()
        {
            SaveData.FlushIfDue(4f);
            MonitorAutoQuality();

            // Keyboard shortcuts for desktop testing & hardware controllers
            if (Input.GetKeyDown(KeyCode.C)) CycleCamera();
            if (Input.GetKeyDown(KeyCode.P) && (Phase == RacePhase.Racing || Phase == RacePhase.Countdown)) TogglePhotoMode();
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (PhotoMode) TogglePhotoMode();
                else if (Phase == RacePhase.Replay) EndHighlightReplay();
                else SetPaused(!Paused);
            }

            if (Paused || PhotoMode)
            {
                if (PhotoMode) UpdatePhotoOrbitCamera(Time.unscaledDeltaTime);
                return;
            }

            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (PopupT > 0f) PopupT = Mathf.Max(0f, PopupT - dt);
            if (ComboT > 0f)
            {
                ComboT -= dt;
                if (ComboT <= 0f) Combo = 0;
            }

            switch (Phase)
            {
                case RacePhase.Menu:
                    UpdateShowroom(dt);
                    break;
                case RacePhase.Countdown:
                    UpdateCountdown(dt);
                    break;
                case RacePhase.Racing:
                case RacePhase.PitStop:
                    UpdateRacing(dt);
                    break;
                case RacePhase.Finished:
                    UpdateFinished(dt);
                    break;
                case RacePhase.Replay:
                    UpdateReplay(dt);
                    break;
            }

            if (rainFx != null && mainCam != null && Rain)
            {
                rainFx.transform.position = mainCam.transform.position + mainCam.transform.forward * 14f + Vector3.up * 10f;
            }
        }

        private void UpdateShowroom(float dt)
        {
            if (!SaveData.ReducedMotion) MenuOrbitYaw += dt * 14f;
            if (Player != null && Player.Go != null)
            {
                Player.Vis?.UpdateVisuals(4f, Mathf.Sin(Time.time * 0.6f) * 0.25f, false, Mathf.Sin(Time.time * 0.9f) > 0.35f, false, Rain, 0.2f, 0f, dt);
                Vector3 center = Player.Go.transform.position + Vector3.up * 0.58f;
                Quaternion orbit = Quaternion.Euler(MenuOrbitPitch, MenuOrbitYaw, 0f);
                Vector3 pos = center - (orbit * Vector3.forward) * MenuOrbitDist;
                mainCam.transform.position = pos;
                mainCam.transform.LookAt(center + Vector3.up * 0.05f);
                mainCam.fieldOfView = 46f;
            }
            Audio?.UpdateTelemetry(0.12f, 0f, 0f, false, false, Rain, false, dt);
            ApexGraphics.SetSpeedPostFX(0f, false, false);
        }

        private void UpdateCountdown(float dt)
        {
            CountdownT -= dt;
            bool gas = ReadGasInput();

            // 5 FIA Red Lights illuminate sequentially over 4.0s, then random short hold before lights out!
            int lit = CountdownT > 0.55f
                ? Mathf.Clamp(Mathf.FloorToInt((4.6f - CountdownT) / 0.78f), 0, 5)
                : 5;

            if (lit > lastLights)
            {
                lastLights = lit;
                LightsOn = lit;
                gantryLights?.SetLights(lit);
                Audio?.PlayBeep(false);
                Haptics.Pulse(22, 90);
            }

            if (gas && CountdownT > 0.22f && lit >= 4)
            {
                gasHeldPreStart = true;
            }

            // Rev the engine during start lights
            float idleRpm = gas ? Mathf.Lerp(0.62f, 0.92f, Mathf.PingPong(Time.time * 2.2f, 1f)) : 0.22f;
            Audio?.UpdateTelemetry(idleRpm, 0f, 0f, false, false, Rain, false, dt);
            UpdateRaceCamera(dt, true);

            if (CountdownT <= 0f)
            {
                LightsOn = -1;
                gantryLights?.SetLights(-1);
                Audio?.PlayBeep(true);
                Haptics.Pulse(55, 220);

                if (gasHeldPreStart && !SaveData.AutoAccel)
                {
                    LaunchGrade = "JUMP START! WHEELSPIN!";
                    launchBogT = 0.85f;
                    ShowPopup("JUMP START! WHEELSPIN!", 1.5f);
                }
                else
                {
                    ShowPopup("GO! GO! GO!", 1.0f);
                }

                Phase = RacePhase.Racing;
                lapStartTime = 0f;
            }
        }

        private void UpdateRacing(float dt)
        {
            RaceTime += dt;

            // Evaluate launch reaction time in first 0.8s
            if (!reactionRecorded && RaceTime < 0.85f && launchBogT <= 0f)
            {
                if (ReadGasInput())
                {
                    reactionRecorded = true;
                    ReactionMs = RaceTime * 1000f;
                    if (ReactionMs <= 210f)
                    {
                        LaunchGrade = $"PERFECT LAUNCH ({ReactionMs:F0}ms)";
                        launchBonusT = 1.6f;
                        Score += 250;
                        ShowPopup(LaunchGrade, 1.4f);
                    }
                    else if (ReactionMs <= 380f)
                    {
                        LaunchGrade = $"GREAT LAUNCH ({ReactionMs:F0}ms)";
                        launchBonusT = 0.9f;
                        Score += 120;
                        ShowPopup(LaunchGrade, 1.2f);
                    }
                }
            }

            // Fixed-timestep 120Hz physics sub-stepping eliminates frame-rate dependence & jitter!
            const float FixedDt = 1f / 120f;
            physicsAccum += dt;
            int maxSteps = 8;
            while (physicsAccum >= FixedDt && maxSteps-- > 0)
            {
                StepSimulation(FixedDt);
                physicsAccum -= FixedDt;
                if (Phase == RacePhase.Finished) break;
            }

            if (Phase == RacePhase.Finished) return;

            // Update 3D transforms & car animations smoothly
            for (int i = 0; i < Racers.Count; i++)
            {
                var r = Racers[i];
                if (r.Eliminated && !r.IsPlayer) continue;
                PlaceRacerSmooth(r, dt);
                float rSpeed01 = Mathf.Clamp01(r.Speed / 96f);
                r.Vis?.UpdateVisuals(r.Speed, r.SteerVis, r.Braking, r.DrsOpen,
                    r.IsPlayer && ErsActive, Rain, r.IsPlayer ? Rpm01 : rSpeed01, r.Damage, dt);
            }

            // Update Ghost car in Time Trial
            UpdateGhost(dt);

            // Record highlight replay buffer (last 12 seconds at 20Hz)
            replaySampleT += dt;
            if (replaySampleT >= 0.05f && Player != null)
            {
                replaySampleT = 0f;
                replayBuf.Add(new ReplaySample
                {
                    Time = RaceTime,
                    PlayerS = Player.S,
                    PlayerLat = Player.Lat,
                    PlayerSpeed = Player.Speed,
                    PlayerSteer = Player.SteerVis,
                    PlayerDrs = Player.DrsOpen
                });
                if (replayBuf.Count > 240) replayBuf.RemoveAt(0);
            }

            // Check gear shifts for audio & haptic pop
            int g = Gear;
            if (g > lastGear)
            {
                Audio?.OnUpshift();
                Haptics.Pulse(12, 75);
            }
            else if (g < lastGear && Player.Speed > 25f)
            {
                Audio?.OnDownshift();
            }
            lastGear = g;

            // Audio, Particles, PostFX & Camera
            float spd01 = Mathf.Clamp01(Player.Speed / 98f);
            Audio?.UpdateTelemetry(Rpm01, spd01, Player.Slip01, Phase == RacePhase.Racing, ErsActive, Rain, Player.OnKerb, dt);
            ApexGraphics.SetSpeedPostFX(spd01, ErsActive || Player.DrsOpen, Player.Damage > 0.65f);
            EmitCarParticles(dt);
            UpdateRaceCamera(dt, false);

            // Mode-specific rules (Sprint timer, Survival elimination)
            if (Mode == RaceMode.Sprint || Mode == RaceMode.Daily)
            {
                if (RaceTime >= sprintLimit) FinishRace("TIME UP!");
            }
            else if (Mode == RaceMode.Survival)
            {
                SurvivalClock -= dt;
                if (SurvivalClock <= 0f)
                {
                    SurvivalClock = 11f;
                    EliminateLastPlace();
                }
            }
        }

        private void StepSimulation(float dt)
        {
            if (launchBonusT > 0f) launchBonusT -= dt;
            if (launchBogT > 0f) launchBogT -= dt;

            // 1. Step Player (or Pit Stop sequence)
            if (Phase == RacePhase.PitStop)
            {
                PitTimer -= dt;
                Player.Speed = Mathf.MoveTowards(Player.Speed, 0f, 38f * dt);
                if (PitTimer <= 0f)
                {
                    Player.TyreHealth = 1f;
                    Player.TyreTemp = 0.62f;
                    Player.Damage = 0f;
                    Player.Ers = Mathf.Max(Player.Ers, 0.5f);
                    Phase = RacePhase.Racing;
                    ShowPopup("BOX COMPLETE! FRESH TYRES & WING REPAIRED", 1.7f);
                    Audio?.PlayBeep(true);
                    Haptics.Pulse(40, 180);
                }
            }
            else
            {
                StepPlayerPhysics(dt);
            }

            // 2. Step AI field
            for (int i = 0; i < Racers.Count; i++)
            {
                var r = Racers[i];
                if (r.IsPlayer || r.Eliminated) continue;
                StepAIPhysics(r, dt);
            }

            // 3. Resolve car-to-car contacts & near-miss slipstream combos
            ResolveContacts(dt);

            // 4. Sort live standings before calculating finish rewards.
            UpdatePositions();
            if (lapFinishPending)
            {
                lapFinishPending = false;
                FinishRace(null);
            }
        }

        private void StepPlayerPhysics(float dt)
        {
            float steer = ReadSteerInput();
            bool gas = ReadGasInput();
            bool brake = ReadBrakeInput();
            bool ersWant = ReadErsInput();

            Player.SteerVis = Mathf.Lerp(Player.SteerVis, steer, 14f * dt);
            Player.Braking = brake;

            float sWrapped = Spline.WrapDist(Player.S);
            float normS = sWrapped / Spline.TotalLength;
            InDrsZone = CheckInDrsZone(normS);

            // Pit lane entry window near start/finish right shoulder in Grand Prix
            bool inPitApproach = Mode == RaceMode.GrandPrix && Player.Lap < TotalLaps &&
                                 (sWrapped > Spline.TotalLength - 85f) && (Player.TyreHealth < 0.72f || Player.Damage > 0.25f);
            CanPitNow = inPitApproach;
            if (inPitApproach && (RequestPitToggle || Player.Lat > Spline.HalfWidth - 2.4f))
            {
                RequestPitToggle = false;
                Phase = RacePhase.PitStop;
                PitTimer = 2.2f;
                Player.Lat = Spline.HalfWidth - 1.2f;
                ShowPopup("PIT STOP — CHANGING TYRES (2.2s)", 2.2f);
                Audio?.PlayClick();
                return;
            }
            RequestPitToggle = false;

            // Slipstream / Drafting check against cars directly ahead
            Drafting = false;
            DraftStrength = 0f;
            for (int i = 0; i < Racers.Count; i++)
            {
                var other = Racers[i];
                if (other == Player || other.Eliminated) continue;
                float ds = other.S - Player.S;
                if (ds > 4.5f && ds < 34f && Mathf.Abs(other.Lat - Player.Lat) < 2.2f && Player.Speed > 32f)
                {
                    Drafting = true;
                    DraftStrength = Mathf.Max(DraftStrength, 1f - (ds - 4.5f) / 30f);
                }
            }

            // DRS activates inside DRS zones (in Time Trial always available; in races within 1.2s of car ahead or lap 1+)
            Player.DrsOpen = InDrsZone && gas && !brake && Player.Speed > 42f &&
                             (Mode == RaceMode.TimeTrial || PlayerGapAhead < 1.35f || Player.Position > 1);

            // ERS deploy & MGU-K braking harvest
            ErsActive = ersWant && gas && !brake && Player.Ers > 0.04f;
            if (ErsActive)
            {
                Player.Ers = Mathf.Max(0f, Player.Ers - 0.26f * dt);
            }
            else if (brake && Player.Speed > 18f)
            {
                Player.Ers = Mathf.Min(1f, Player.Ers + 0.22f * dt);
            }
            else
            {
                Player.Ers = Mathf.Min(1f, Player.Ers + 0.025f * dt);
            }

            // Effective grip (compound + weather + tyre wear + wing damage + kerb/off-track)
            float compGrip = TyreSpecs.GetGripMultiplier(Player.Compound, Rain);
            float wearFactor = Mathf.Lerp(0.72f, 1.0f, Player.TyreHealth);
            float damageFactor = 1f - Player.Damage * 0.24f;
            float offTrackPenalty = Mathf.Abs(Player.Lat) > Spline.HalfWidth ? 0.74f : 1f;
            float grip = compGrip * wearFactor * damageFactor * offTrackPenalty * (Rain ? 0.88f : 1.0f);

            Player.OnKerb = Mathf.Abs(Player.Lat) > (Spline.HalfWidth - 0.8f) && Mathf.Abs(Player.Lat) < (Spline.HalfWidth + 1.2f);
            if (Player.OnKerb && Player.Speed > 28f) Haptics.Pulse(10, 45);

            // Upcoming heavy corner brake cue
            float limitAhead = Spline.MinSpeedLimitAhead(Player.S, 110f, grip, out float apexDist);
            CornerBrakeHint = (Player.Speed > limitAhead + 10f) && apexDist < 90f;

            // Longitudinal acceleration, aero drag, DRS, ERS, and slipstream
            float maxSpeed = 93.5f * (1f - Player.Damage * 0.10f); // ~336 km/h base
            if (Player.DrsOpen) maxSpeed += 7.2f;                 // +26 km/h DRS
            if (ErsActive) maxSpeed += 6.0f;                      // +21 km/h ERS
            if (Drafting) maxSpeed += DraftStrength * 5.2f;       // +18 km/h tow
            if (Rain) maxSpeed *= 0.94f;
            if (Mathf.Abs(Player.Lat) > Spline.HalfWidth + 0.8f) maxSpeed *= 0.72f;

            float accel = 0f;
            if (gas)
            {
                float speedRatio = Mathf.Clamp01(Player.Speed / maxSpeed);
                float baseThrust = Mathf.Lerp(26.5f, 5.2f, speedRatio);
                if (launchBonusT > 0f) baseThrust *= 1.32f;
                if (launchBogT > 0f) baseThrust *= 0.45f;
                if (ErsActive) baseThrust *= 1.35f;
                if (Player.DrsOpen) baseThrust *= 1.14f;
                accel += baseThrust * Mathf.Clamp(grip, 0.65f, 1.15f);
            }
            else
            {
                // Aero + engine braking coast
                accel -= (4.5f + Player.Speed * 0.085f);
            }

            if (brake)
            {
                // F1 carbon-ceramic brakes pull up to ~5G with aero downforce
                accel -= (36f + Player.Speed * 0.28f) * Mathf.Clamp(grip, 0.6f, 1.15f);
            }

            // Corner scrub drag if entering corner faster than grip ceiling
            float cornerLimit = Spline.SpeedLimitAt(Player.S, grip);
            float overSpeed = Mathf.Max(0f, Player.Speed - cornerLimit);
            Player.Slip01 = Mathf.Clamp01((overSpeed / 22f) + Mathf.Abs(steer) * (Player.Speed / 95f) * 0.35f);
            if (overSpeed > 0f)
            {
                accel -= overSpeed * 0.62f;
            }

            Player.Speed = Mathf.Clamp(Player.Speed + accel * dt, 0f, maxSpeed + 4f);

            // Lateral steering + centrifugal force around corners
            float curv = Spline.SignedCurvatureAt(Player.S);
            float centrifugal = -curv * Player.Speed * Player.Speed * (0.28f / Mathf.Max(0.65f, grip));
            float steerForce = steer * Mathf.Lerp(9.5f, 22.5f, Mathf.Clamp01(Player.Speed / 55f)) * grip;
            float targetLatVel = steerForce + centrifugal;

            Player.LatVel = Mathf.Lerp(Player.LatVel, targetLatVel, 9.5f * dt);
            Player.Lat += Player.LatVel * dt;

            // Safety barrier wall bounce & wing damage
            float wallLim = Spline.HalfWidth + 3.2f;
            if (Mathf.Abs(Player.Lat) > wallLim)
            {
                float impact = Mathf.Abs(Player.LatVel);
                Player.Lat = Mathf.Sign(Player.Lat) * wallLim;
                Player.LatVel *= -0.35f;
                Player.Speed *= 0.84f;
                if (impact > 4.5f && Player.ContactCd <= 0f)
                {
                    Player.ContactCd = 0.7f;
                    Player.Damage = Mathf.Clamp01(Player.Damage + Mathf.Clamp(impact * 0.018f, 0.05f, 0.22f));
                    shakeAmt = Mathf.Max(shakeAmt, 0.65f);
                    Audio?.PlayCrash();
                    Haptics.Pulse(60, 230);
                    ShowPopup("BARRIER IMPACT! WING DAMAGE", 1.3f);
                }
            }

            // Tyre wear & temperature dynamics
            float wearBase = (0.0028f + Player.Slip01 * 0.0085f) * TyreSpecs.GetWearRate(Player.Compound);
            Player.TyreHealth = Mathf.Clamp01(Player.TyreHealth - wearBase * dt);
            float targetTemp = Mathf.Clamp01(0.45f + Player.Slip01 * 0.48f + (Player.Speed / 100f) * 0.12f);
            Player.TyreTemp = Mathf.Lerp(Player.TyreTemp, targetTemp, 0.45f * dt);

            if (Player.ContactCd > 0f) Player.ContactCd -= dt;
            if (Player.NearMissCd > 0f) Player.NearMissCd -= dt;

            // Advance distance along spline & detect lap crossings
            float prevS = Player.S;
            Player.S += Player.Speed * dt;

            int prevLapIdx = Mathf.FloorToInt(prevS / Spline.TotalLength);
            int newLapIdx = Mathf.FloorToInt(Player.S / Spline.TotalLength);
            if (newLapIdx > prevLapIdx)
            {
                if (Mode == RaceMode.TimeTrial && !timeTrialLapStarted && newLapIdx == 0)
                {
                    // Time trial starts at the timing line, not behind the grid. Avoid a
                    // first-lap ghost sample wrapping from the end of the circuit to zero.
                    timeTrialLapStarted = true;
                    lapStartTime = RaceTime;
                    ghostSampleT = 0f;
                    ghostRecord.Clear();
                    ghostRecord.Add(new Vector2(0f, Player.Lat));
                }
                else if (Player.S > 20f) OnPlayerLapCompleted();
            }

            // Record Time Trial ghost samples
            if (Mode == RaceMode.TimeTrial && timeTrialLapStarted && !lapFinishPending)
            {
                ghostSampleT += dt;
                if (ghostSampleT >= 0.1f)
                {
                    ghostSampleT = 0f;
                    ghostRecord.Add(new Vector2(Spline.WrapDist(Player.S), Player.Lat));
                }
            }
        }

        private void StepAIPhysics(RacerState r, float dt)
        {
            if (r.ContactCd > 0f) r.ContactCd -= dt;

            float grip = TyreSpecs.GetGripMultiplier(r.Compound, Rain) * (Rain ? 0.89f : 1.0f);
            float limitAhead = Spline.MinSpeedLimitAhead(r.S, 95f, grip * r.Skill, out _);
            float idealSpeed = Mathf.Min(92f * r.Skill, limitAhead * (0.94f + r.Skill * 0.08f));

            // Gentle competitive rubber-banding so battles stay exciting without feeling fake
            if (Player != null && Mode != RaceMode.TimeTrial)
            {
                float gap = r.S - Player.S;
                if (gap > 95f) idealSpeed *= 0.94f;
                else if (gap < -95f) idealSpeed *= 1.05f;
            }

            // DRS in straight zones
            float normS = Spline.WrapDist(r.S) / Spline.TotalLength;
            r.DrsOpen = CheckInDrsZone(normS) && r.Speed > 52f;
            if (r.DrsOpen) idealSpeed += 5.5f;

            if (r.Speed < idealSpeed)
            {
                r.Speed = Mathf.MoveTowards(r.Speed, idealSpeed, 22f * r.Skill * dt);
                r.Braking = false;
            }
            else
            {
                r.Speed = Mathf.MoveTowards(r.Speed, idealSpeed, 34f * dt);
                r.Braking = (r.Speed - idealSpeed) > 6f;
            }

            // Follow ideal apex-kissing racing line + smart overtake lane shifts
            float idealLat = Spline.IdealLateralAt(r.S);
            float laneBias = Mathf.Sin(r.S * 0.008f + r.LiveryIndex * 1.7f) * 1.4f;
            float desiredLat = Mathf.Clamp(idealLat + laneBias, -(Spline.HalfWidth - 1.5f), Spline.HalfWidth - 1.5f);

            // Avoid slower cars directly ahead
            for (int i = 0; i < Racers.Count; i++)
            {
                var other = Racers[i];
                if (other == r || other.Eliminated) continue;
                float ds = other.S - r.S;
                if (ds > 2f && ds < 22f && Mathf.Abs(other.Lat - r.Lat) < 2.6f)
                {
                    desiredLat = other.Lat > 0f ? other.Lat - 3.6f : other.Lat + 3.6f;
                    desiredLat = Mathf.Clamp(desiredLat, -(Spline.HalfWidth - 1.4f), Spline.HalfWidth - 1.4f);
                    break;
                }
            }

            float latDiff = desiredLat - r.Lat;
            r.LatVel = Mathf.Lerp(r.LatVel, Mathf.Clamp(latDiff * 2.8f, -9f, 9f), 6f * dt);
            r.Lat += r.LatVel * dt;
            r.SteerVis = Mathf.Clamp(r.LatVel / 10f, -1f, 1f);

            float prevS = r.S;
            r.S += r.Speed * dt;
            if (Mathf.FloorToInt(r.S / Spline.TotalLength) > Mathf.FloorToInt(prevS / Spline.TotalLength) && r.S > 20f)
            {
                r.Lap++;
                if (!r.Finished && r.Lap > TotalLaps && Mode == RaceMode.GrandPrix)
                {
                    r.Finished = true;
                    r.FinishTime = RaceTime;
                }
            }
        }

        private void ResolveContacts(float dt)
        {
            for (int i = 0; i < Racers.Count; i++)
            {
                var a = Racers[i];
                if (a.Eliminated) continue;
                for (int j = i + 1; j < Racers.Count; j++)
                {
                    var b = Racers[j];
                    if (b.Eliminated) continue;

                    float ds = b.S - a.S;
                    float dLat = b.Lat - a.Lat;

                    // Near-miss combo detection for player overtakes!
                    if ((a.IsPlayer || b.IsPlayer) && Mathf.Abs(ds) < 6.0f && Mathf.Abs(dLat) >= 2.1f && Mathf.Abs(dLat) < 3.8f)
                    {
                        RacerState p = a.IsPlayer ? a : b;
                        if (p.Speed > 45f && p.NearMissCd <= 0f)
                        {
                            p.NearMissCd = 1.6f;
                            Combo = Mathf.Min(Combo + 1, 20);
                            maxRaceCombo = Mathf.Max(maxRaceCombo, Combo);
                            ComboT = 4.5f;
                            int pts = 150 * Combo;
                            Score += pts;
                            SaveData.BestCombo = Combo;
                            Audio?.PlayWhoosh();
                            ShowPopup($"NEAR MISS x{Combo}! +{pts}", 1.1f);
                        }
                    }

                    // Physical collision box (length 4.8m, width 2.05m)
                    if (Mathf.Abs(ds) < 4.7f && Mathf.Abs(dLat) < 2.05f)
                    {
                        float pushSign = dLat >= 0f ? 1f : -1f;
                        float overlapLat = 2.05f - Mathf.Abs(dLat);
                        a.Lat -= pushSign * overlapLat * 0.52f;
                        b.Lat += pushSign * overlapLat * 0.52f;
                        a.LatVel -= pushSign * 3.5f;
                        b.LatVel += pushSign * 3.5f;

                        if (a.IsPlayer || b.IsPlayer)
                        {
                            RacerState p = a.IsPlayer ? a : b;
                            if (p.ContactCd <= 0f)
                            {
                                p.ContactCd = 0.75f;
                                p.Speed *= 0.90f;
                                p.Damage = Mathf.Clamp01(p.Damage + 0.09f);
                                shakeAmt = Mathf.Max(shakeAmt, 0.55f);
                                Combo = 0;
                                Audio?.PlayCrash();
                                Haptics.Pulse(50, 210);
                                ShowPopup("CONTACT! WING DAMAGE", 1.2f);
                            }
                        }
                    }
                }
            }
        }

        private void UpdatePositions()
        {
            var sorted = positionScratch;
            sorted.Clear();
            sorted.AddRange(Racers);
            sorted.Sort((x, y) =>
            {
                if (x.Eliminated != y.Eliminated) return x.Eliminated ? 1 : -1;
                if (x.Finished && y.Finished) return x.FinishTime.CompareTo(y.FinishTime);
                if (x.Finished != y.Finished) return x.Finished ? -1 : 1;
                return y.S.CompareTo(x.S);
            });

            for (int i = 0; i < sorted.Count; i++)
            {
                sorted[i].Position = i + 1;
            }

            // Compute time gap to car directly ahead of player
            if (Player != null && Player.Position > 1)
            {
                var ahead = sorted[Player.Position - 2];
                float distGap = Mathf.Max(0f, ahead.S - Player.S);
                PlayerGapAhead = distGap / Mathf.Max(20f, Player.Speed);
            }
            else
            {
                PlayerGapAhead = 9.9f;
            }
        }

        private void OnPlayerLapCompleted()
        {
            float lapTime = RaceTime - lapStartTime;
            lapStartTime = RaceTime;
            LastLapTime = lapTime;
            Player.Lap++;

            if (lapTime > 8f)
            {
                bool sessionBest = BestLapThisRace <= 0f || lapTime < BestLapThisRace;
                if (sessionBest) BestLapThisRace = lapTime;

                bool allTimeBest = SaveData.RecordBestLap(CircuitIndex, lapTime);
                bool trialBest = Mode == RaceMode.TimeTrial && SaveData.RecordTimeTrialBestLap(CircuitIndex, lapTime);
                if (trialBest)
                {
                    ghostRecord.Add(new Vector2(Spline.TotalLength, Player.Lat));
                    SaveGhost();
                }
                if (allTimeBest || trialBest)
                {
                    ShowPopup($"{(allTimeBest ? "NEW CIRCUIT RECORD" : "NEW TIME TRIAL GHOST")}! {SaveData.FormatTime(lapTime)}", 2.2f);
                    Audio?.PlayCheer();
                }
                else if (Player.Lap == TotalLaps)
                {
                    ShowPopup("FINAL LAP — PUSH NOW!", 1.8f);
                }
                else
                {
                    ShowPopup($"LAP {Player.Lap - 1}: {SaveData.FormatTime(lapTime)}", 1.6f);
                }
            }

            if (Mode == RaceMode.TimeTrial)
            {
                ghostRecord.Clear();
                ghostRecord.Add(new Vector2(0f, Player.Lat));
                ghostSampleT = 0f;
            }

            if (Player.Lap > TotalLaps)
            {
                Player.Finished = true;
                Player.FinishTime = RaceTime;
                lapFinishPending = true;
            }
        }

        private void EliminateLastPlace()
        {
            RacerState last = null;
            int worstPos = -1;
            for (int i = 0; i < Racers.Count; i++)
            {
                if (!Racers[i].Eliminated && Racers[i].Position > worstPos)
                {
                    worstPos = Racers[i].Position;
                    last = Racers[i];
                }
            }

            if (last == null) return;
            last.Eliminated = true;
            if (last.IsPlayer)
            {
                FinishRace("ELIMINATED!");
                return;
            }

            if (last.Go != null) last.Go.SetActive(false);
            ShowPopup($"{last.Name} ELIMINATED!", 1.5f);

            int alive = 0;
            for (int i = 0; i < Racers.Count; i++) if (!Racers[i].Eliminated) alive++;
            if (alive <= 1) FinishRace("LAST RACER STANDING!");
        }

        private void FinishRace(string forcedHeadline)
        {
            if (Phase == RacePhase.Finished) return;
            Phase = RacePhase.Finished;

            int pos = Player.Position;
            SaveData.Races++;
            if (pos == 1) SaveData.Wins++;
            if (pos <= 3) SaveData.Podiums++;
            if (Mode == RaceMode.GrandPrix) SaveData.ChampionshipPoints += ChampPoints[Mathf.Clamp(pos - 1, 0, ChampPoints.Length - 1)];
            if (Mode == RaceMode.Daily) SaveData.MarkDailyDone();

            // Check Photo Finish margin (< 0.35s to closest rival)
            PhotoFinishMargin = 99f;
            for (int i = 0; i < Racers.Count; i++)
            {
                if (Racers[i] == Player || Racers[i].Eliminated) continue;
                float margin = Mathf.Abs(Racers[i].S - Player.S) / Mathf.Max(30f, Player.Speed);
                if (margin < PhotoFinishMargin) PhotoFinishMargin = margin;
            }
            bool photoFinishWin = (pos == 1 && PhotoFinishMargin < 0.35f);
            if (photoFinishWin) SaveData.PhotoFinishes++;

            // Rewards & XP
            int posReward = pos == 1 ? 300 : (pos == 2 ? 200 : (pos == 3 ? 140 : Mathf.Max(40, 120 - pos * 8)));
            int overtakeBonus = Mathf.Max(0, StartPosition - pos) * 18;
            CoinsEarned = posReward + overtakeBonus + (Rain ? 50 : 0);
            SaveData.Coins += CoinsEarned;

            XpEarned = 110 + (13 - pos) * 22 + (pos == 1 ? 80 : 0);
            LeveledUp = SaveData.AddXp(XpEarned);
            SaveData.TotalScore += Score;

            // Missions & Achievements
            UnlockFeed.Clear();
            UnlockFeed.AddRange(SaveData.ReportMissionProgress(pos, maxRaceCombo, Mode));
            UnlockFeed.AddRange(SaveData.EvaluateAchievements(StartPosition, pos, maxRaceCombo, photoFinishWin));
            SaveData.FlushNow();

            if (!string.IsNullOrEmpty(forcedHeadline))
                ResultHeadline = forcedHeadline;
            else if (photoFinishWin)
                ResultHeadline = $"PHOTO FINISH! WIN BY {PhotoFinishMargin:F3}s";
            else if (pos == 1)
                ResultHeadline = "VICTORY! P1 CHAMPION";
            else if (pos <= 3)
                ResultHeadline = $"PODIUM FINISH! P{pos}";
            else
                ResultHeadline = $"FINISHED P{pos}";

            ResultDetail = $"{Circuit.Name}  •  Best Lap {SaveData.FormatTime(BestLapThisRace)}  •  +{CoinsEarned} COINS  •  +{XpEarned} XP";
            if (pos <= 3) Audio?.PlayCheer();
        }

        private void UpdateFinished(float dt)
        {
            // Victory cooldown orbit around player car
            if (Player != null && Player.Go != null)
            {
                Player.Speed = Mathf.MoveTowards(Player.Speed, 18f, 18f * dt);
                Player.S += Player.Speed * dt;
                PlaceRacerSmooth(Player, dt);
                Player.Vis?.UpdateVisuals(Player.Speed, 0f, false, false, false, Rain, 0.25f, Player.Damage, dt);

                Vector3 center = Player.Go.transform.position + Vector3.up * 0.8f;
                float ang = SaveData.ReducedMotion ? 0.65f : Time.time * 0.55f;
                Vector3 camPos = center + new Vector3(Mathf.Cos(ang) * 7.2f, 2.4f, Mathf.Sin(ang) * 7.2f);
                mainCam.transform.position = Vector3.Lerp(mainCam.transform.position, camPos, 4f * dt);
                mainCam.transform.LookAt(center);
            }
            Audio?.UpdateTelemetry(0.18f, 0.1f, 0f, false, false, Rain, false, dt);
        }

        private void UpdateReplay(float dt)
        {
            if (replayBuf.Count < 2) { Phase = RacePhase.Finished; return; }
            replayPlayT += dt * (ReplaySlowMo ? 0.35f : 1.0f);
            float endT = replayBuf[replayBuf.Count - 1].Time;
            if (replayPlayT >= endT) replayPlayT = replayBuf[0].Time;

            // Interpolate replay sample
            int idx = 0;
            for (int i = 0; i < replayBuf.Count - 1; i++)
            {
                if (replayBuf[i + 1].Time >= replayPlayT) { idx = i; break; }
            }
            var a = replayBuf[idx];
            var b = replayBuf[Mathf.Min(idx + 1, replayBuf.Count - 1)];
            float f = Mathf.InverseLerp(a.Time, b.Time, replayPlayT);

            Player.S = Mathf.Lerp(a.PlayerS, b.PlayerS, f);
            Player.Lat = Mathf.Lerp(a.PlayerLat, b.PlayerLat, f);
            Player.Speed = Mathf.Lerp(a.PlayerSpeed, b.PlayerSpeed, f);
            PlaceRacerSmooth(Player, dt);
            Player.Vis?.UpdateVisuals(Player.Speed, Mathf.Lerp(a.PlayerSteer, b.PlayerSteer, f), false, a.PlayerDrs, false, Rain, 0.78f, Player.Damage, dt);

            // Dramatic low-angle TV broadcast tracking camera
            Vector3 carPos = Player.Go.transform.position;
            Vector3 fwd = Spline.ForwardAt(Player.S);
            Vector3 side = Spline.RightAt(Player.S);
            Vector3 camTarget = carPos + fwd * 8.5f + side * 4.2f + Vector3.up * 2.2f;
            mainCam.transform.position = Vector3.Lerp(mainCam.transform.position, camTarget, 6f * dt);
            mainCam.transform.LookAt(carPos + Vector3.up * 0.65f);
            mainCam.fieldOfView = 48f;
        }

        private void UpdatePhotoOrbitCamera(float dt)
        {
            if (Player == null || Player.Go == null) return;
            float dx = Input.GetAxis("Horizontal");
            if (Input.touchCount == 1 && Input.GetTouch(0).phase == TouchPhase.Moved)
                dx = Input.GetTouch(0).deltaPosition.x * 0.04f;
            MenuOrbitYaw += dx * 65f * dt;

            Vector3 center = Player.Go.transform.position + Vector3.up * 0.6f;
            Quaternion q = Quaternion.Euler(14f, MenuOrbitYaw, 0f);
            mainCam.transform.position = center - (q * Vector3.forward) * 6.5f;
            mainCam.transform.LookAt(center);
        }

        private void UpdateRaceCamera(float dt, bool countdown)
        {
            if (Player == null || Player.Go == null) return;
            Vector3 carPos = Player.Go.transform.position;
            Vector3 fwd = Player.Go.transform.forward;
            Vector3 up = Player.Go.transform.up;
            Vector3 right = Player.Go.transform.right;

            float spd01 = Mathf.Clamp01(Player.Speed / 98f);
            Vector3 desiredPos;
            Vector3 desiredLook;
            float targetFov;

            if (countdown)
            {
                desiredPos = carPos - fwd * 5.8f + up * 2.15f + right * (SaveData.ReducedMotion ? 0f : Mathf.Sin(CountdownT * 0.9f) * 0.65f);
                desiredLook = carPos + fwd * 14f + up * 1.1f;
                targetFov = 58f;
            }
            else
            {
                switch (CameraMode)
                {
                    case CameraViewMode.TCam:
                        desiredPos = carPos - fwd * 0.35f + up * 1.48f;
                        desiredLook = carPos + fwd * 28f + right * (Player.SteerVis * 2.2f) + up * 0.85f;
                        targetFov = 68f + spd01 * 12f + (ErsActive ? 5f : 0f);
                        break;
                    case CameraViewMode.Cockpit:
                        desiredPos = carPos + fwd * 0.08f + up * 0.92f;
                        desiredLook = carPos + fwd * 30f + right * (Player.SteerVis * 2.0f) + up * 0.72f;
                        targetFov = 70f + spd01 * 10f;
                        break;
                    case CameraViewMode.HeliTV:
                        desiredPos = carPos - fwd * 13.5f + up * 9.5f + right * 4.0f;
                        desiredLook = carPos + fwd * 10f;
                        targetFov = 54f;
                        break;
                    default: // Chase
                        desiredPos = carPos - fwd * (5.6f + spd01 * 1.1f) + up * (2.05f + spd01 * 0.15f) - right * (Player.SteerVis * 0.55f);
                        desiredLook = carPos + fwd * 16f + up * 0.95f + right * (Player.SteerVis * 1.8f);
                        targetFov = 62f + spd01 * 14f + (ErsActive ? 6f : 0f);
                        break;
                }
            }

            if (!camInit || CameraMode == CameraViewMode.TCam || CameraMode == CameraViewMode.Cockpit)
            {
                camPosSmooth = desiredPos;
                camLookSmooth = desiredLook;
                camPosVel = Vector3.zero;
                camLookVel = Vector3.zero;
                camInit = true;
            }
            else
            {
                camPosSmooth = Vector3.SmoothDamp(camPosSmooth, desiredPos, ref camPosVel, 0.08f, 200f, dt);
                camLookSmooth = Vector3.SmoothDamp(camLookSmooth, desiredLook, ref camLookVel, 0.06f, 250f, dt);
            }

            // Impact & high-speed vibration shake
            shakeAmt = Mathf.MoveTowards(shakeAmt, 0f, dt * 2.4f);
            float vib = (Player.OnKerb ? 0.045f : 0f) + spd01 * 0.012f + shakeAmt * 0.25f;
            if (SaveData.ReducedMotion)
            {
                vib = 0f;
                targetFov = countdown ? 58f : (CameraMode == CameraViewMode.HeliTV ? 54f : CameraMode == CameraViewMode.Chase ? 62f : 68f);
            }
            Vector3 jitter = vib > 0.001f ? UnityEngine.Random.insideUnitSphere * vib : Vector3.zero;

            mainCam.transform.position = camPosSmooth + jitter;
            mainCam.transform.LookAt(camLookSmooth, Vector3.Lerp(Vector3.up, up, 0.45f));
            fovCurrent = Mathf.Lerp(fovCurrent, targetFov, 7f * dt);
            mainCam.fieldOfView = fovCurrent;
        }

        private void PlaceRacerImmediate(RacerState r)
        {
            Vector3 pos = Spline.PosAt(r.S, r.Lat, 0.02f);
            Quaternion rot = Quaternion.LookRotation(Spline.ForwardAt(r.S), Spline.UpAt(r.S));
            r.SmoothPos = pos;
            r.SmoothRot = rot;
            r.VisInit = true;
            if (r.Go != null) r.Go.transform.SetPositionAndRotation(pos, rot);
        }

        private void PlaceRacerSmooth(RacerState r, float dt)
        {
            Vector3 targetPos = Spline.PosAt(r.S, r.Lat, 0.02f);
            Vector3 fwd = Spline.ForwardAt(r.S);
            Vector3 up = Spline.UpAt(r.S);

            r.VisYaw = Mathf.Lerp(r.VisYaw, r.SteerVis * 7.5f + Mathf.Clamp(r.LatVel * 0.45f, -6f, 6f), 12f * dt);
            r.VisRoll = Mathf.Lerp(r.VisRoll, -r.SteerVis * 2.4f, 10f * dt);
            r.VisPitch = Mathf.Lerp(r.VisPitch, r.Braking ? 1.6f : (ErsActive && r.IsPlayer ? -1.4f : 0f), 10f * dt);

            Quaternion baseRot = Quaternion.LookRotation(fwd, up);
            Quaternion dynRot = baseRot * Quaternion.Euler(r.VisPitch, r.VisYaw, r.VisRoll);

            if (!r.VisInit)
            {
                r.SmoothPos = targetPos;
                r.SmoothRot = dynRot;
                r.VisInit = true;
            }
            else
            {
                float k = 1f - Mathf.Exp(-34f * dt);
                r.SmoothPos = Vector3.Lerp(r.SmoothPos, targetPos, k);
                r.SmoothRot = Quaternion.Slerp(r.SmoothRot, dynRot, k);
            }

            if (r.Go != null) r.Go.transform.SetPositionAndRotation(r.SmoothPos, r.SmoothRot);
        }

        private void EmitCarParticles(float dt)
        {
            if (Player == null || Player.Go == null) return;
            // Titanium floor sparks at very high speed or over kerbs
            if (sparkFx != null && (Player.Speed > 76f || (Player.OnKerb && Player.Speed > 42f)))
            {
                if (UnityEngine.Random.value < dt * 28f)
                {
                    sparkFx.transform.position = Player.Go.transform.position - Player.Go.transform.forward * 1.6f + Vector3.up * 0.14f;
                    sparkFx.Emit(3);
                }
            }
            // Wet rooster-tail spray behind rear diffuser
            if (sprayFx != null && Rain && Player.Speed > 22f)
            {
                if (UnityEngine.Random.value < dt * 36f)
                {
                    sprayFx.transform.position = Player.Go.transform.position - Player.Go.transform.forward * 2.3f + Vector3.up * 0.35f;
                    sprayFx.Emit(2);
                }
            }
        }

        private bool CheckInDrsZone(float normS)
        {
            if (Circuit?.DrsZones == null) return false;
            for (int i = 0; i < Circuit.DrsZones.Length; i++)
            {
                if (normS >= Circuit.DrsZones[i].x && normS <= Circuit.DrsZones[i].y) return true;
            }
            return false;
        }

        private void LoadGhost()
        {
            string raw = SaveData.LoadGhostData(CircuitIndex);
            if (string.IsNullOrEmpty(raw)) return;
            string[] pairs = raw.Split(';');
            for (int i = 0; i < pairs.Length; i++)
            {
                string[] xy = pairs[i].Split(',');
                if (xy.Length == 2 && float.TryParse(xy[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float s) && float.TryParse(xy[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float lat) && !float.IsNaN(s) && !float.IsInfinity(s) && !float.IsNaN(lat) && !float.IsInfinity(lat))
                    ghostPlay.Add(new Vector2(s, lat));
            }
            if (ghostPlay.Count > 5)
            {
                ghostGo = CarFactory.CreateCar(SaveData.SelectedLivery, TyreCompound.Soft, true, out ghostVis);
                ghostGo.transform.SetParent(carsRoot.transform, false);
                ghostGo.SetActive(false);
            }
        }

        private void SaveGhost()
        {
            if (ghostRecord.Count < 10) return;
            var parts = new string[ghostRecord.Count];
            for (int i = 0; i < ghostRecord.Count; i++)
                parts[i] = string.Format(CultureInfo.InvariantCulture, "{0:F1},{1:F2}", ghostRecord[i].x, ghostRecord[i].y);
            SaveData.SaveGhostData(CircuitIndex, string.Join(";", parts));
        }

        private void UpdateGhost(float dt)
        {
            if (ghostGo == null || ghostPlay.Count < 2) return;
            if (!timeTrialLapStarted) return;
            if (!ghostGo.activeSelf) ghostGo.SetActive(true);
            float idxF = Mathf.Clamp(CurrentLapTime / 0.1f, 0f, ghostPlay.Count - 1);
            int idx = Mathf.Clamp(Mathf.FloorToInt(idxF), 0, ghostPlay.Count - 2);
            float frac = idxF - idx;
            float gs = Mathf.Lerp(ghostPlay[idx].x, ghostPlay[idx + 1].x, frac);
            float glat = Mathf.Lerp(ghostPlay[idx].y, ghostPlay[idx + 1].y, frac);

            Vector3 pos = Spline.PosAt(gs, glat, 0.04f);
            Quaternion rot = Quaternion.LookRotation(Spline.ForwardAt(gs), Spline.UpAt(gs));
            ghostGo.transform.SetPositionAndRotation(pos, rot);
            ghostVis?.UpdateVisuals(70f, 0f, false, false, false, false, 0.7f, 0f, dt);

            float pS = Spline.WrapDist(Player.S);
            GhostDeltaSeconds = (gs - pS) / Mathf.Max(30f, Player.Speed);
        }

        private void MonitorAutoQuality()
        {
            if (SaveData.Quality != QualityTier.Auto) return;
            fpsFrames++;
            fpsTimer += Time.unscaledDeltaTime;
            if (fpsTimer < 2.5f) return;

            float fps = fpsFrames / fpsTimer;
            fpsFrames = 0;
            fpsTimer = 0f;

            if (fps < 42f && runtimeTier > QualityTier.Low30)
            {
                lowFpsStreak++;
                if (lowFpsStreak >= 2)
                {
                    runtimeTier--;
                    lowFpsStreak = 0;
                    ApexGraphics.ApplyQualityTier(runtimeTier);
                }
            }
            else
            {
                lowFpsStreak = 0;
            }
        }

        private float ReadSteerInput()
        {
            float s = TouchSteer;
            if (SaveData.Controls == ControlScheme.Tilt && SystemInfo.supportsAccelerometer)
            {
                float tilt = Input.acceleration.x * SaveData.TiltSensitivity * 2.1f;
                if (Mathf.Abs(tilt) > 0.06f) s = Mathf.Clamp(tilt, -1f, 1f);
            }
            float kb = Input.GetAxisRaw("Horizontal");
            if (Mathf.Abs(kb) > 0.05f) s = kb;
            return Mathf.Clamp(s, -1f, 1f);
        }

        private bool ReadGasInput()
        {
            if (SaveData.AutoAccel && !ReadBrakeInput()) return true;
            return TouchGas || Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow);
        }

        private bool ReadBrakeInput() => TouchBrake || Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.Space);
        private bool ReadErsInput() => TouchErs || Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);

        private static int ComputeGear(float kmh)
        {
            if (kmh < 78f) return 1;
            if (kmh < 122f) return 2;
            if (kmh < 164f) return 3;
            if (kmh < 204f) return 4;
            if (kmh < 242f) return 5;
            if (kmh < 278f) return 6;
            if (kmh < 312f) return 7;
            return 8;
        }

        private static float ComputeRpm01(float kmh, int gear)
        {
            float[] mins = { 0, 0, 72, 115, 155, 194, 232, 268, 302 };
            float[] maxs = { 80, 82, 126, 168, 208, 246, 282, 316, 372 };
            return Mathf.Clamp01(Mathf.InverseLerp(mins[gear], maxs[gear], kmh));
        }

        private ParticleSystem MakeParticleSystem(string name, Color col, float size, float life, float speed, bool gravity)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.startLifetime = life;
            main.startSpeed = speed;
            main.startSize = size;
            main.startColor = col;
            main.gravityModifier = gravity ? 1.4f : -0.15f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission;
            em.enabled = false;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 22f;
            shape.radius = 0.25f;

            var rend = go.GetComponent<ParticleSystemRenderer>();
            var mat = new Material(ApexGraphics.FindSafeShader("Universal Render Pipeline/Particles/Unlit", "Universal Render Pipeline/Unlit"));
            mat.mainTexture = ApexGraphics.SoftParticle;
            mat.color = col;
            rend.sharedMaterial = mat;
            return ps;
        }

        private ParticleSystem MakeRainSystem()
        {
            var go = new GameObject("RainWeatherFX");
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = 0.7f;
            main.startSpeed = 32f;
            main.startSize = 0.08f;
            main.startColor = new Color(0.75f, 0.85f, 1.0f, 0.45f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission;
            em.rateOverTime = 240f;
            em.enabled = false;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(28f, 1f, 28f);
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

            var rend = go.GetComponent<ParticleSystemRenderer>();
            rend.renderMode = ParticleSystemRenderMode.Stretch;
            rend.velocityScale = 0.06f;
            var mat = new Material(ApexGraphics.FindSafeShader("Universal Render Pipeline/Particles/Unlit", "Universal Render Pipeline/Unlit"));
            mat.mainTexture = ApexGraphics.SoftParticle;
            mat.color = new Color(0.8f, 0.9f, 1f, 0.5f);
            rend.sharedMaterial = mat;
            return ps;
        }
    }
}
