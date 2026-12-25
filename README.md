# Apex Formula v2.0.0 — AAA Unity 2022.3 LTS URP Overhaul

Complete source-code reconstruction and AAA overhaul of `APK_3.apk` (`com.docguru.apexformula` v1.0.4, Unity 2022.3.62f1 URP IL2CPP).

## What Was Upgraded (v1.0.4 → v2.0.0 AAA)

### 1. AAA Graphics, Custom URP Shaders & Lighting
- **4 Custom URP 14 HLSL Shaders** (`Assets/Resources/Shaders/`, auto-added to `AlwaysIncludedShaders` so IL2CPP Android builds never strip them):
  - `ApexCarPaintURP.shader` — Dual-layer metallic flake clearcoat automotive shader with Fresnel rim, cubemap reflections, wetness gloss, and progressive damage scuffing.
  - `ApexWetAsphaltURP.shader` — World-space rubbered racing groove, procedural puddles, animated concentric raindrop ripples (`_RainAmount`), crisp edge lines, and mirror sky reflections.
  - `ApexSkyDomeURP.shader` — Rayleigh/Mie atmospheric gradient, solar disc + halo, animated procedural clouds, and night starfield.
  - `ApexSpeedVFXURP.shader` — Additive HDR aero/ERS speed ribbon shader.
- **2026-Spec Lofted F1 Car (`CarFactory.cs` & `CarVisual.cs`)**:
  - Superellipse lofted monocoque & undercut sidepods, Venturi floor & diffuser, shark-fin engine cover, halo safety hoop, metallic-visor helmet, live animated steering wheel with 5 RPM shift LEDs, hydraulic animated DRS flap, glowing carbon-ceramic brake discs that heat orange-red under braking, FIA rear rain/ERS strobe light, ERS exhaust plasma glow, and Pirelli-style compound-colored tyre sidewall rings.
  - **10 Unlockable Team Liveries** (Crimson Apex, Silver Arrow, Papaya Rush, Cobalt Bull, Emerald British, Sakura Works, Carbon Ghost, Solaris Hyper, Neon Night, Champion Gold).
- **6 Elevated 3D Circuits (`CircuitDef.cs`, `TrackSpline.cs`, `TrackBuilder.cs`)**:
  - Upgraded **Harbour GP**, **Desert GP**, **Sunset GP**, **Night GP**, plus 2 new circuits: **Alpine Ridge GP** (dramatic elevation & banked crests) and **Sakura GP** (rhythmic esses & cherry blossom groves).
  - Full 3D elevation + corner banking, illuminated 5-light FIA start gantry, DRS arches, brake marker boards, pit lane garages + pit entry chevrons, grandstands, and floodlights.
- **URP Post-Processing & Adaptive Quality**:
  - ACES Filmic Tonemapping, selective HDR Bloom, speed-reactive Vignette & Chromatic Aberration, and hysteresis-guarded Auto Quality (30/60/90 FPS).

### 2. Physics, Gameplay, AI & Audio Overhaul
- **120Hz Fixed-Timestep Sub-Stepping (`RaceGame.cs`)**: Eliminates frame-rate jitter and barrier clipping across 30/60/90/120Hz displays.
- **True Motorsport Systems**: Aero downforce, slipstream tow (`SLIPSTREAM!`), DRS (+26 km/h in DRS zones), ERS deploy & MGU-K brake regeneration, 4 Tyre Compounds (`Soft`, `Medium`, `Hard`, `Wet`) with wear & temperature, wing damage, and **2.2s Pit Stops** in Grand Prix mode.
- **FIA 5-Light Start Mini-Game**: Reaction time in ms (`PERFECT LAUNCH`, `GREAT`, or `JUMP START! WHEELSPIN!`).
- **All 5 Modes**: `Grand Prix`, `Apex Sprint`, `Survival`, `Time Trial` (with saved Ghost Car & live +/- delta), and `Daily Sprint` (seeded daily track + streak + 3 daily missions + 8 achievements).
- **4 Damped Cameras**: `T-CAM`, `Chase`, `Cockpit`, `Heli TV`, plus **Highlight Replay** (with Slow-Mo) and **Photo Mode** (free orbit + PNG capture).
- **Multi-Layer Audio & Android Haptics (`AudioSynth.cs`, `Haptics.cs`)**: Seamless integer-cycle V6-hybrid + V10 upper harmonic engine synth, upshift pop, downshift overrun crackle, ERS whine, wind/tyre/rain layers, and Android Vibrator haptic pulses.

### 3. Broadcast F1 UI/UX (`GameUI.cs`)
- **Safe-Area Aware Glassmorphic UI** (`1920x1080` adaptive scaler) with zero notch/cutout clipping.
- **Interactive 3D Showroom Menu** with rotating carbon turntable and live car/circuit/weather preview.
- **F1 Broadcast HUD**: Live Top-5 timing tower, 15-LED RPM shift bar, big tabular speed & gear pod, DRS/ERS/Tyre/Aero telemetry, live circuit minimap, contextual `BOX NOW` pit prompt, and Button / Tilt steering + Auto-Gas accessibility toggle.

## How to Build the Android APK

### Option A — Unity Editor (PC / Mac)
1. Open `ApexFormulaUnity/` in **Unity 2022.3.62f1 LTS** (with Android Build Support + IL2CPP + OpenJDK/SDK/NDK installed).
2. `ApexProjectSetup.cs` automatically creates the URP 14 pipeline asset, Main scene, and Android IL2CPP settings on load.
3. Click **`Apex Formula → 2. Build Android APK (ARM64 IL2CPP)`** in the Unity top menu bar.

### Option B — Automated Cloud Build via GitHub Actions (GameCI)
1. Push this project to a GitHub repository.
2. Add your Unity license secret (`UNITY_LICENSE`, or `UNITY_EMAIL` + `UNITY_PASSWORD`) in **Settings → Secrets and variables → Actions**.
3. Run the **Build Apex Formula Android APK (Unity 2022.3 URP)** workflow and download `ApexFormula-v2.0.0-Android` artifact.
