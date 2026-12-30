# ECHO production audit

Unity `6000.7.1f1` (URP 17.7.0, Input System 6.7.0, UI Toolkit, Test Framework 1.9.0), branch `feature/echo-core`.
This audit covers the Meridian Annex vertical slice at the start of the production pass and the state after it.

## 1. Implementation status map

### Completed and verified

| Area | Feature | Location | Status |
| --- | --- | --- | --- |
| Core loop | Ten-room Annex built from an authored grid graph; four mirrored layouts; seeded anomalies | `Assets/Echo/Scripts/World/RoomGraph.cs`, `EchoWorld.cs` | Complete, tested over 256 seeds |
| Core loop | Boot → dispatch → receiver pickup → archive/live sampling → reports → verdicts → alignment → pool exit → epilogue | `EchoGame.cs`, `Campaign.cs`, `EchoInterface.cs` | Complete, two seed campaigns tested muted |
| Rules | Prerequisite gates, evidence masks, replay protection, corrupt-save recovery, backup rotation | `Campaign.cs`, `SaveStore.cs` | Complete, EditMode covered |
| World state | Off-screen exhibit swap after vacating an unrecorded exhibit room; sockets and collision preserved | `EchoWorld.Stream`, `Campaign.Shift` | Complete, PlayMode covered |
| Movement | CharacterController first-person controller, 2.65 m/s walk, doorway crossing, eye height, optional bob | `EchoPlayer.cs`, `EchoInput.cs` | Complete |
| Persistence | `annex.json` checkpoint + backup, `settings.json`, schema validation | `SaveStore.cs` | Complete; settings now include FPS cap |
| Audio | Runtime-synthesised ambience, contact chime, three-tone receiver phrases, 4-group AudioMixer | `EchoAudio.cs`, `Resources/EchoMix.mixer` | Complete; spillway delay cue corrected |
| UI | Title, pause, settings, field notes, evidence, journal, report, classification, alignment, completion, HUD | `EchoInterface.cs`, `Resources/EchoUI.uss` | Complete; rethemed and responsive |
| In-world text | TextMesh signage rendered with dynamic font atlas + `SignInk` shader | `EchoWorld.Text`, `AnnexArchitecture.cs` | Complete; new typeface applied |
| Rendering | Procedural material shader (8 finishes), contact shadows, pool hall, post-processing volume | `Resources/Annex.shader`, `Contact.shader`, `SignInk.shader`, `EchoPostFx.cs` | Complete for vertical slice |
| Performance | Frustum/distance room streaming, runtime static batching of immutable shells, frame cap, Low quality path | `EchoWorld.cs`, `EchoGame.ApplySettings` | Improved in this pass |
| Tests | 8 EditMode + 9 PlayMode tests | `Assets/Echo/Tests` | Passing (see `VERIFICATION.md`) |
| Build | macOS standalone (StrictMode) | `Assets/Echo/Editor/Engineering/EchoProject.cs` → `Builds/macOS/ECHO.app` | Built and smoke-tested on Apple M5 / Metal |

### In progress / partial

| Area | What exists | Remaining gap |
| --- | --- | --- |
| Visual fidelity | Reference-driven palette, lighting, grade, window bloom, haze, decay props and grime using procedural materials | Photoreal environment meshes, baked textures, foliage/outside silhouettes, skeletal props remain a future art pass (contract assigns `Assets/Echo/Art`, `Textures`, `Prefabs/Environment` to TRAE) |
| Platform coverage | macOS player validated; Windows/Linux build menu entries added and guarded | Only `MacStandaloneSupport` (and `WebGLSupport`) are installed with this editor; Windows/Linux players were not produced or run |
| Performance measurement | Renderer/batch metrics measured; frame cap applied; graphics PlayMode run used for render validation | No hardware frame-time capture on target Windows/Linux machines or mid-tier GPUs |

### Missing / not applicable by design

- **Sprites**: no `SpriteRenderer`, 2D atlas or sprite pipeline exists; the HUD is UI Toolkit and the world is 3D primitives + TextMesh. No sprite pipeline errors to fix.
- **Animator state machines**: no `.controller`, `.overrideController` or `Animator` components exist. Motion is procedural (camera bob, flashlight, gate toggles, exhibit swap, UI transitions, tone sequencer). Audited instead: `Resume()` suppresses one frame of look input, bob is gated by ground/move settings, exhibit swap rebuilds once, tone sequencing is cancelled on screen change.
- **Directional lights / lightmaps**: the Annex shader is intentionally self-lit and unlit; scene `RenderSettings` fog/ambient are not consumed by it. Lighting is driven by shader fixtures, window sun projection, torch global and the grading volume.
- **Timed 15–30 minute campaign duration / full manual route playthrough**: not instrumented; two seeded campaigns complete via PlayMode harness.
- **Optional Flooded Atrium, TRAE prefab integration, photoreal soundscape**: out of scope for this pass.

## 2. Rendering and graphical issue diagnosis

| # | Symptom / risk | Root cause | Resolution | Traceability |
| --- | --- | --- | --- | --- |
| R1 | Office lighting asymmetric: one corner bright, other three fixtures weak or misplaced | `Annex.shader` measured `falloff` from `cell - 2` (a single corner fixture) instead of the nearest of the four fixtures at (±2, ±2) | Compute `fixture = abs(cell - 4) - 2; falloff = dot(fixture, fixture)`; retuned floor/wall/ceiling light curves symmetrically | `Annex.shader` frag, `EchoWorld.CreateMaterials` fixtures |
| R2 | Ceiling tubes read as flat grey panels with no glow | `kind == 4` returned before haze and used a fixed `1.34` multiplier; no post-processing existed | Emissive tubes scaled `1.42 + 0.36 * roomFlicker`, bloom threshold lowered; haze applied to emissives; subtle per-room fluorescent shimmer/dip, disabled by Reduced intensity | `Annex.shader` `kind 4`, `EchoPostFx.cs` |
| R3 | No bloom, tone mapping, vignette or film grain despite URP HDR asset | Camera had no `UniversalAdditionalCameraData.renderPostProcessing`; no `Volume` or profile in scenes | Runtime-owned `EchoPostFx` builds a `VolumeProfile` (Neutral tonemapping, Bloom, ColorAdjustments, WhiteBalance, Vignette, FilmGrain) in `EchoPlayer.Initialize`; disabled with Low quality | `Assets/Echo/Scripts/Player/EchoPostFx.cs`, `EchoPlayer.cs` |
| R4 | Pool windows looked flat and disconnected from the room haze | `kind 6` used a low fixed sky colour and bypassed the warm distance haze; pool haze colour was a single teal constant | HDR warm window sky with pane-border dirt, streaks and vertical gradient; pool haze shifts warm toward the window wall; distance haze density increased in the hall | `Annex.shader` pool branch |
| R5 | Wavy dark “squiggle” artifact in window reflections on deck puddles | Water ripple amplitude (`0.018`) + window-grid reflection at grazing angles on near-camera puddles | Reduced ripple to `0.006`, mirrored camera correctly in pool space, moved near puddle to the right deck | `Annex.shader` `kind 7`, `AnnexArchitecture.Pool` |
| R6 | Dead lighting path: flashlight `Light` component could not affect the custom shader | Dual system: URP forward `Light` was enabled but `Annex` only reads `_EchoTorch`; `EchoPlayer` owned shadowless spot light that did nothing | Removed the unused `Light`; torch state is `EchoPlayer.FlashlightOn` + `_EchoTorch` global, surfaced in HUD chips | `EchoPlayer.cs`, `EchoInterface.UpdateHud` |
| R7 | Material shader compilation / SRP warnings | None logged in baseline test or build; shaders compile clean for Metal. Kept `UnityPerMaterial` CBUFFER and global torch/reduced uniforms | Verified in build log and graphics PlayMode run | `/tmp/echo-build.log`, PlayMode graphics |
| R8 | Pool lacked decay and depth present in the reference | Hall was clean geometry with uniform surfaces | Added shader peeling plaster, rust runs, algae at waterline, tile grime, ceiling tile variation; geometry adds fallen ceiling tiles, planks, pails, locker, loose tiles, hanging cables, pool ladders, deck puddles | `Annex.shader`, `AnnexArchitecture.Pool` |
| R9 | UI controls unreadable / off-theme (white numeric fields, white scrollbars, oversized white toggles) | Default UI Toolkit theme values used for TextField, Toggle and Scroller on a dark terminal theme | Themed slider inputs (`unity-base-slider__text-field`), toggle inputs/checkmarks, scroller buttons/track/thumb; transparent dragger borders | `EchoUI.uss` |
| R10 | Horizontal scrollbar in portrait settings; FPS readout drawn before its slider | ScrollView content overflowed in narrow layout; `FpsSlider` added the readout label before the slider | `horizontalScrollerVisibility = Hidden`, portrait width rules, reordered row (title → slider → readout) | `EchoInterface.Frame/FpsSlider`, `EchoUI.uss` |
| R11 | Canvas/HUD anchoring risks on ultrawide, 16:10 and portrait | Fixed 1280×760 scaling with fixed paddings; no aspect adaptation; title page overflowed on 21:9 | `GeometryChangedEvent` toggles `echo-compact` (height < 560 or aspect > 2.05) and `echo-portrait` (aspect < 1); compact title typography/padding, portrait HUD/menu rules | `EchoInterface.Adapt`, `EchoUI.uss` |

## 3. Functional bug and UX remediation

| # | Issue | Impact | Fix |
| --- | --- | --- | --- |
| F1 | FPS cap was a single `Low quality / 30 FPS cap` toggle instead of a custom control | Players could not choose a cap; quality and frame rate were conflated | New drag-only `Slider` 30–240 FPS (`EchoSettings.MinFpsCap/MaxFpsCap`, default 60, integer rounding, live `N FPS` readout, name `fps-cap-slider`); quality is a separate toggle. `ApplySettings` clamps, sets `Application.targetFrameRate`, forces `QualitySettings.vSyncCount = 0`; `SaveStore.LoadSettings` clamps persisted values; EditMode + PlayMode tests added |
| F2 | Spillway echo delay did not match its stated timing | “return at 900 ms” was actually ~520 ms after the phrase; “300 ms” and “900 ms” were only 520 ms apart | `EchoAudio.Pattern` now waits the full `delay` after the three-tone phrase (300 ms vs 900 ms precisely) |
| F3 | “Reduced intensity” changed only audio and camera bob | Visual flicker/bob could not be reduced | `_EchoReduced` global disables fluorescent flicker in `Annex.shader`; audio/ bob paths already respected the flag |
| F4 | Flashlight and receiver state had no persistent feedback | Players could not confirm light/receiver state after the toast expired | HUD status chip line (`RECEIVER READY/ARMED/NOT FOUND` + `LIGHT ON/OFF`) with current key bindings |
| F5 | Main menu had no control reference | New players had to read the note for keybinds | Compact one-line control hints under the menu buttons |
| F6 | Fixed 1280×760 non-resizable windowed player | Ultrawide/portrait displays could not be exercised by players | `ProjectSettings.asset`: `fullscreenMode: 1` (FullScreenWindow), `resizableWindow: 1` (native resolution retained) |
| F7 | Settings sliders only applied on change; FPS cap could desync from saved value | Settings persistence inconsistent | Single `ApplySettings` path (FOV, cap, VSync, quality, MSAA, post FX, reduced flag, audio) invoked on every settings change and on load |
| F8 | Windows/Linux builds had no entry point | Cross-platform builds required manual setup | Added `BuildWindows` / `BuildLinux` menu methods guarded by `BuildPipeline.IsBuildTargetSupported` |

## 4. Performance remediation

| Item | Before | After |
| --- | --- | --- |
| Static geometry draw calls | Every `Box` a separate `MeshRenderer` (pool alone: 421 opaque primitives) | Runtime static batching per room (`StaticBatchingUtility.Combine` after moving immutable Annex surfaces into `Static geometry`). Seed 25 world: 1148 MeshRenderers, **945 statically batched**; Morning Stair pool batch is one combined mesh with 421 submeshes |
| Live objects | n/a | Gates, exhibit walls (swappable), pickup, all `Interactable` boards, TextMesh lettering and transparent contact shadows are excluded so state changes stay live (PlayMode tests cover gate presence, pickup use, off-screen shift) |
| Overdraw / full-screen cost | No post FX | Bloom/grain/vignette only on standard quality; `Low quality` disables the volume, post-processing on camera and MSAA |
| Frame pacing | Fixed 60 / 30 via toggle | Player-selectable 30–240 cap, VSync forced off so `targetFrameRate` is honoured |
| Asset loading | Per-session material set, single 512² R8 grain texture, one receiver model, two 3D fonts | Unchanged pattern; fonts replaced in place; no per-frame allocations added in the hot loop |

## 5. Reference fidelity comparison

Reference inputs: `Derelict swimming pool - backiee.jpg`, `Real World Backrooms_ The Creepiest Liminal Spaces on Earth.jpg`.
Updated captures: `Builds/Previews/{title,office,pool,text,settings}.png`.

| Reference target | Gap before | Addressed in this pass | Remaining gap |
| --- | --- | --- | --- |
| Backrooms: green fluorescent office, bright louvered ceiling panels, worn green carpet, off-white walls, exit/wayfinding signs | Flat uniform lighting, no bloom, weak fixture pools, plain walls/carpet | Symmetric four-fixture light pools, tube bloom + subtle flicker, stained/worn carpet and wall scuffs, ceiling tile variation, neutral tone map + contrast + subtle grain/vignette, new archival signage typeface | Stylised primitive architecture and procedural grain vs. photographic textures; no doorway trim detail beyond wayfinding |
| Derelict pool: hazy sunlit window wall, warm shafts, peeling plaster, teal water, debris, ladders, puddles | Clean saturated cyan pool, flat windows, disconnected haze, no decay, reflection artifact | HDR grimy windows, warm haze toward window wall, stronger sun shafts, peeling plaster/rust/algae shader, moss waterline, water reflection fix, ladders, fallen tiles, planks, pails, locker, cables, puddles reflecting windows | No foliage/trees beyond glazing, no skeletal/soft-body debris or photoreal tiling; outside view remains bright frosted glass |

## 6. Cross-resolution and platform validation

| Target | Resolution | UI layout test | Camera render test | Visual capture reviewed |
| --- | --- | --- | --- | --- |
| 16:9 desktop | 1280×720, 1600×900 | Pass | Pass (640×360) | `title.png`, `office.png`, `pool.png`, `text.png`, `settings.png` |
| 16:10 desktop | 1920×1200 | Pass | Pass (640×400) | captured and reviewed |
| 21:9 ultrawide | 2560×1080 | Pass | Pass (1120×480) | captured and reviewed (compact layout, all title buttons visible) |
| 9:16 mobile portrait | 1080×1920 | Pass | Pass (360×640) | captured and reviewed (no horizontal overflow; stacked FPS slider) |
| 19.5:9 mobile landscape | 2340×1080 | Pass | Pass (660×300) | captured and reviewed (compact layout) |

Platform matrix: macOS standalone built and smoke-launched (Metal, Apple M5, no exceptions; known runtime-PanelSettings ICU text-segmentation fallback warning only — all shipped text is ASCII/Latin). Windows/Linux modules are not installed in this editor; build helpers exist and document the limitation.

## 7. Watermark and branding verification

Audit performed after the production pass, covering source, assets, runtime UI trees, every screen capture and the built player.

| Surface | Check | Result |
| --- | --- | --- |
| Source and assets | Case-insensitive scan of `Assets`, `ProjectSettings`, scenes, shaders, USS, scripts and binary assets for watermark / trial / demo / unregistered / evaluation / "Made with Unity" tokens | No watermark components, textures, shaders or strings. The only binary hit was C2PA manifest metadata inside `EchoIcon.png`, not a visible mark; the icon artwork itself is clean |
| UI components | Full text and identifier scan of every screen's visual tree (labels, buttons, fields, element names, USS classes) for watermark/branding tokens | Clean; all visible text is intentional game copy (HUD, notes, reports, footers, debug overlay) |
| Screen review | 19 composited captures at 1600×900: main menu, new-dispatch confirm, pause, settings (top + key bindings), rebind, tutorial note, evidence reference/live/spillway, journal, both report panels, classify, alignment, complete, office HUD, pool HUD, diagnostics overlay | No visible watermarks, tiled overlays, corner logos or semi-transparent watermark traces |
| Scene hierarchy | Every scene object name and component checked in PlayMode test | No watermark/splash/trial/demo object |
| Startup splash | `ProjectSettings.asset` had `m_ShowUnitySplashScreen: 1` and `m_ShowUnitySplashLogo: 1`; the earlier build included the 2.7 MB `Splash Screen Unity Logo` built-in texture | Disabled both (`0`). Rebuilt app dropped 83.1 MB → 81 MB and the build report now contains **zero** `Splash Screen` entries. No custom splash logos are configured |
| Regression guard | Added `AllScreensExposeNoWatermarkOrForeignBrandingElements` (PlayMode) and `StartupSplashAndBrandingLogosAreDisabled` (EditMode) | Passing |

## 8. Residual risks

- Visual references are photographic; the project remains a stylised procedural slice (contract keeps photoreal environment art as a separate ownership stream).
- Performance validation is structural (batching counts, quality gating) plus automated render sanity; no profiler capture on non-macOS hardware was possible here.
- The ICU warning can be removed only by shipping a serialized `PanelSettings` asset with ICU data or enabling the advanced text setting; it does not affect the shipped ASCII/Latin copy.
