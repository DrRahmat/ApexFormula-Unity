# Apex Formula — premium race experience review

This review branch builds on the existing Unity 2022.3.62f1 / URP 14 project and preserves all five modes, six circuits, ten liveries, existing economy, package IDs, Android settings, and CI configuration. No third-party assets, services, paid dependencies, or release changes are introduced.

## Player-facing upgrade

- Broadcast-inspired panel rails, improved header separation, high-contrast purchase feedback, responsive button-label fitting, animated press feedback and brief unscaled panel transitions.
- Race Control garage status shows login bonuses, livery equip/purchase confirmations, and a clear insufficient-credit message rather than hiding these in the race HUD.
- Today’s Daily Sprint previews its actual seeded circuit and weather, fixed PRO difficulty and appropriate tyres. Daily controls are locked; the regular race setup is restored when switching back.
- Persistent **Motion: Reduced** setting is available from the garage and pause screen. It disables panel fades, press scaling, automatic garage and victory camera orbit, incidental camera shake and speed-driven FOV/chromatic aberration. The game still has moving cars and the normal racing camera.
- Highlight replay has a progress indicator and real playback speed readout; Results returns to the actual results screen. Its button is disabled if insufficient replay footage was recorded.
- Photo Mode hides its own controls until the PNG is captured and written to the app’s files. Shows a success or retry message; no misleading claim that the file is in Android Gallery.

## Defects addressed

- Touch controls now track the owning pointer, cancel on pointer exit/disable/app focus/pause, maintain independent left/right states, and clear race input on pause, restart or return to garage. Tilt mode falls back to buttons where a device lacks an accelerometer.
- App focus loss/backgrounding pauses an active race, silences driving loops (photo shutter and UI sound remain available), and flushes pending progression.
- Race restart clears residual physics accumulator, transient camera/input flags, replay/ghost sampling timers, and maximum-combo state. A lap finish sorts current standings before rewards; the substep loop stops at finish. Missions use the highest combo earned during the race rather than only the still-active combo.
- Time trial starts its first lap timer at the timing line, not at the starting grid. It records a separate personal best for ghost saving, serializes ghost floats in invariant culture, and clamps playback sample indexing. Legacy overall circuit records are retained.
- Safe-area anchors recalculate on screen dimension changes. Minimap textures are disposed on circuit change. Live timing tower sorts at 10Hz, and the 120Hz race standings sort reuses its list to reduce temporary allocations.

## Verification performed in this workspace

- All 17 C# files parsed using pinned `tree-sitter==0.25.2` and `tree-sitter-c-sharp==0.23.1` with zero syntax errors.
- Static branch wiring and workflow-trigger regression checks pass using `qa/verify_source.py`.
- `git diff --check` passes. The project still targets Unity 2022.3.62f1, URP 14, Android ARM64, and the original bootstrap entry point.
- **Not verified:** this environment does not contain a Unity Editor binary or a licensed Unity/Android build environment. Syntax and source-path checks are **not** Unity compilation, rendering, device testing, benchmark measurements, or evidence that the final APK installs. No paid CI build was triggered. Do not merge before the following runtime smoke checks.

## Required Unity / Android smoke checklist

1. Open project root in Unity **2022.3.62f1** with Android Build Support. Let URP dependencies resolve; open the Main scene created by `Apex Formula > 1. Setup URP & Main Scene`. Press Play. Confirm no Console exceptions and physical UI fits 16:9, 20:9 and a cutout-safe landscape device.
2. In garage, buy/equip an affordable livery and attempt an unaffordable purchase. Confirm visible notification and correct balance. Switch to Daily Sprint; compare briefing to start grid conditions, then back to Grand Prix and confirm previous settings restore. Restart a daily race; check same circuit, weather, tyre and PRO difficulty.
3. Begin race. Press left/right simultaneously and alternate release order; hold gas and steer with separate fingers. Release outside each pad, open Pause while a touch is held, and background/resume Android. Confirm no stuck gas/boost/steering and deliberate resume. With no accelerometer, steering buttons remain available. Confirm engine/wind audio pauses and resumes.
4. Enable reduced motion from garage and pause; compare button/overlay animation, idle showroom camera, countdown sway, high-speed camera and impact effects. Restart app and verify setting persists. Check gameplay remains responsive.
5. Finish Sprint, Grand Prix, Survival and Time Trial. Confirm standings and rewards are stable; if near-miss combo reached 3 earlier, mission reward still triggers after combo expires. Open replay, verify progress loops and speed changes, then tap Results and confirm rewards/standings haven't changed. Return to garage and restart a different circuit.
6. In a live race, enter Photo Mode, take two photos, and verify PNGs exist in `Application.persistentDataPath` with valid dimensions and no UI overlay. Confirm no duplicate shutter while save pending, success/failure status, and safe exit. Confirm screenshot save does not claim Gallery publishing. Background during capture and resume safely.
7. Complete a Time Trial lap in one locale, switch locale to one using comma decimal separators, then replay on same circuit. Confirm an independent ghost best is recorded, ghost appears only after crossing the timing line, and playback stays bounded after beating a previous ghost. Verify legacy career record remains.
8. Profile repeated circuit changes, menu/race transitions and 120Hz simulation on a real Android device. Check memory/GC and frame pacing, no increase in stale texture count. Confirm all shaders and camera modes remain correct.
9. Only after Editor Play passes, run `Apex Formula > 2. Build Android APK (ARM64 IL2CPP)` in the licensed editor. Install APK on test device and repeat the above. Use existing CI only after separate authorization and license configuration; don't publish a release solely from source checks.
