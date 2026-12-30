# ECHO change log — production pass

All paths are relative to the Unity project root (`ECHO/`). Changes keep the existing runtime architecture: scenes still only host `EchoBootstrap` / `EchoGame`; procedural world, materials, UI and audio remain runtime-owned; contract rules (sockets, colliders, stable IDs, save validity, muted completion) are unchanged and covered by the existing suites.

## FPS cap slider and settings

- **`Assets/Echo/Scripts/Save/SaveStore.cs`**
  - Added `EchoSettings.MinFpsCap = 30`, `EchoSettings.MaxFpsCap = 240` and persisted `fpsCap` (default `60`).
  - `LoadSettings` clamps `fpsCap` into the valid range, so corrupted/legacy settings files recover safely.
  - Rationale: decouple frame rate from quality; give the slider a defined valid range.
- **`Assets/Echo/Scripts/Core/EchoGame.cs`**
  - `ApplySettings` now clamps `fpsCap`, sets `QualitySettings.vSyncCount = 0`, sets `Application.targetFrameRate = Settings.fpsCap`, drives `Player.SetPostProcessing(!lowQuality)` and the `_EchoReduced` shader global. Removed the hard-coded startup `targetFrameRate = 60`.
  - `Update` passes receiver ownership and flashlight state to the HUD.
  - Rationale: single settings-application path; visual quality options now have visible effects.
- **`Assets/Echo/Scripts/Integration/EchoInterface.cs`**
  - Added `FpsSlider(EchoSettings)`: drag-only `Slider` (30–240, `showInputField = false`, `name = "fps-cap-slider"`, class `echo-fps-slider`) with integer rounding, live `N FPS` readout and immediate `ApplySettings`.
  - Split the old “Low quality / 30 FPS cap” toggle into “Low quality (no post effects or MSAA)”.
  - `Frame` hides horizontal scrolling, shows vertical scrolling only when needed.
  - Added HUD status label (`RECEIVER READY/ARMED/NOT FOUND` + `LIGHT ON/OFF`, reflecting current rebinds).
  - Added control hints to the title screen.
  - Added `GeometryChangedEvent` adaptation: `echo-compact` for short/ultrawide panels, `echo-portrait` for narrow panels.
  - Rationale: requirement 8 (draggable FPS slider), HUD responsiveness, UI anchoring across aspect ratios.
- **`Assets/Echo/Resources/EchoUI.uss`**
  - Reworked type system (see below), themed sliders, numeric fields, toggles, scrollbars and thumb/dragger borders, added FPS slider row styles, HUD status chip, controls hint, compact and portrait layout rules, corrected toast/caption/focus widths.
  - Rationale: eliminate unreadable default-theme controls and clipping/overflow on 21:9 and mobile aspect ratios.

## Typography

- **Added `Assets/Echo/Resources/IMFellEnglish.ttf`, `IMFellEnglishSC.ttf`, `AlegreyaSans-Regular.ttf`, `AlegreyaSans-Medium.ttf`** (with Unity `.meta` files) and **`Docs/IMFellEnglish-OFL.txt`, `Docs/AlegreyaSans-OFL.txt`**.
- **Removed** `BarlowCondensed.ttf`, `SpecialElite.ttf` (and `.meta`), `Docs/BarlowCondensed-OFL.txt`, `Docs/SpecialElite-LICENSE.txt`.
  - Rationale: requirement 9 — replace generic typewriter/condensed defaults with an original horror-appropriate pairing: weathered 17th-century letterpress small caps (IM Fell English SC) for archival display and signage, and calligraphic humanist sans (Alegreya Sans) for legible interface copy. Both are SIL OFL and redistributable.
- **`EchoUI.uss`**: explicit `-unity-font-definition` cascade for all UI Toolkit text (labels, buttons, fields, toggles, inputs, inner text elements), display classes, and medium-weight interactive classes.
- **`Assets/Echo/Scripts/World/AnnexArchitecture.cs`**: `Resources.Load<Font>("IMFellEnglish")` for in-world TextMesh.
- **`Assets/Echo/Scripts/World/EchoWorld.cs`**: TextMesh `characterSize` divisor tuned `6.3 → 5.85` so the new metrics match previous sign footprint.

## Rendering and lighting

- **`Assets/Echo/Resources/Annex.shader`**
  - Fixed fixture falloff: nearest of four fixtures `abs(cell - 4) - 2` (was single corner `cell - 2`), making office light pools symmetric.
  - Added `hash21` / `flicker` for subtle per-room fluorescent shimmer with occasional dip; `_EchoReduced` disables it.
  - Reworked `kind 4` emissive tubes/phosphor (higher emissive, haze-aware), `kind 1` carpet stains/wear, `kind 2` wall streaking/scuffs/paint patches, `kind 3` ceiling tile variation/stains.
  - Pool branch: stronger warm sun shafts, cool/warm balance, HDR grimy windows with pane-border dirt and streaks, warmer haze toward window wall, higher pool haze density, waterline algae, peeling plaster/rust, reduced ripple (`0.018 → 0.006`) and corrected mirrored-eye reflection (fixes puddle reflection artifact).
  - Rationale: reference fidelity, lighting consistency, bloom response, artifact removal.
- **Added `Assets/Echo/Scripts/Player/EchoPostFx.cs`**
  - Runtime `Volume` + generated `VolumeProfile`: Neutral tonemapping, Bloom (threshold .74, intensity 1.08, scatter .65), ColorAdjustments (exposure .13, contrast 15, filter, saturation −3), WhiteBalance, Vignette .34, FilmGrain Thin1.
  - `SetEnabled` disables the volume and camera post-processing for Low quality; profile destroyed on teardown.
  - Rationale: missing post-processing pipeline; bloom for tubes/windows, cinematic grade and texture matching references.
- **`Assets/Echo/Scripts/Player/EchoPlayer.cs`**
  - Adds `EchoPostFx` to the camera, exposes `SetPostProcessing(bool)` and `FlashlightOn`.
  - Removed the non-functional URP spot `Light`; torch is driven solely by `_EchoTorch`, reset on disable.
  - Rationale: eliminate duplicate/contradictory lighting path.
- **`Assets/Echo/Scripts/World/AnnexArchitecture.cs`**
  - Pool decay props (all collider-free, off walk paths): fallen ceiling tiles, driftwood, broken slat, rusted/overturned pails (`Cylinder`), locker carcass/door, loose tiles, hanging cables, pool ladders, deck puddles. Added `Cylinder` helper in `EchoWorld.cs`.
  - Rationale: match the derelict pool reference without touching colliders or puzzle panels.
- **`Assets/Echo/Scripts/Echo.Runtime.asmdef`** / **`Assets/Echo/Tests/PlayMode/Echo.PlayModeTests.asmdef`**
  - Added URP/Core runtime assembly references for `Volume` / `UniversalAdditionalCameraData` in runtime and tests.

## Performance

- **`Assets/Echo/Scripts/World/EchoWorld.cs`**
  - `Build` now calls `BatchImmutable` per room after connections are built. Immutable opaque `Echo/Annex` surfaces are reparented (world-position preserved) into a per-room `Static geometry` child and merged via `StaticBatchingUtility.Combine`.
  - Exclusions: gate objects, exhibit walls (swappable), receiver pickup subtree, any `Interactable` object, `TextMesh`, transparent/contact materials — so toggles, swaps, focus raycasts and lettering remain live.
  - Exposes `internal int BatchedRenderers` for verification.
  - Rationale: reduce draw calls (seed 25: 945 of 1148 renderers batched; pool 421 primitives → one combined mesh) while preserving gameplay state changes.

## Functional / UX fixes

- **`Assets/Echo/Scripts/Audio/EchoAudio.cs`** — `Pattern` waits the full `delay` after the three-tone phrase, making the Spillway 900 ms vs 300 ms cue accurate.
- **`ProjectSettings/ProjectSettings.asset`** — `fullscreenMode: 1` (FullScreenWindow) and `resizableWindow: 1` so the player supports native ultrawide/portrait and user resizing.
- **`Assets/Echo/Editor/Engineering/EchoProject.cs`** — shared guarded `Build(target, path)`; added `BuildWindows` and `BuildLinux` menu entries alongside `BuildMac` (clear error when the target module is not installed).

## Tests added

- **`Assets/Echo/Tests/EditMode/SettingsTests.cs`** — defaults, persistence and clamping of `fpsCap` (9999 → 240, −10 → 30).
- **`Assets/Echo/Tests/PlayMode/PresentationTests.cs`**
  - `FrameRateCapSliderIsDraggableAndAppliesPersistedCap` — slider range, drag-only mode, dragger presence, value → `fpsCap`/`targetFrameRate`/readout, clamping, persistence through Done.
  - `StaticBatchingKeepsImmutableShellsWhileGameplayObjectsStayLive` — combined mesh presence, static batch counts, gate exclusion, receiver pickup still raycasts and works.
  - `QualityAndReducedIntensityTogglePresentationFeatures` — post-processing volume/camera toggle and `_EchoReduced`.
  - `CrossAspectUiLayoutStaysInsideViewport` — 16:9, 16:10, 21:9, 9:16 portrait and 19.5:9 mobile landscape: title buttons, controls hint, settings Done button, FPS slider/readout, HUD labels inside viewport; no horizontal settings overflow.
  - `CameraRenderingIsStableAcrossAspectRatios` — renders the pool at five aspect ratios and asserts aspect, luminance range, variance and lit-pixel detail (ignored when no graphics device is present).

## Watermark / branding audit

- **`ProjectSettings/ProjectSettings.asset`** — set `m_ShowUnitySplashScreen: 0` and `m_ShowUnitySplashLogo: 0`; no splash logos are configured. Rationale: the startup Unity splash logo was the only residual branding element in the built player (2.7 MB `Splash Screen Unity Logo` texture in the build report).
- **Added `Assets/Echo/Tests/EditMode/ProjectBrandingTests.cs`** — asserts splash screen, Unity logo and splash logo list stay disabled.
- **`Assets/Echo/Tests/PlayMode/PresentationTests.cs`** — added `AllScreensExposeNoWatermarkOrForeignBrandingElements`, which walks Main, Pause, Settings, Rebind, Note, Evidence (reference/live), Journal, Reports, Classify, Alignment, Complete and gameplay HUD, scanning all UI text, element names, USS classes and scene Transform names for watermark/branding tokens.
- Verification evidence (no code changes required for watermarks): case-insensitive scan of assets and binaries, full text/identifier scan, and review of 19 screen captures found no watermark components, overlays or traces.

## Build and preview artifacts

- `Builds/macOS/ECHO.app` rebuilt after splash removal (StrictMode, 81 MB; build report contains zero `Splash Screen` entries).
- `Builds/Previews/title.png`, `office.png`, `pool.png`, `text.png` refreshed; `settings.png` added showing the FPS slider and rethemed controls.
