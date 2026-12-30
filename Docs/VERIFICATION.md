# Vertical slice verification

Re-verified on 2026-12-23 on the development Mac (Apple M5, Metal). See [AUDIT.md](AUDIT.md) for the implementation status map, rendering diagnosis and reference comparison, and [CHANGE_LOG.md](CHANGE_LOG.md) for file-level changes.

## Field guide and arcade update

Unity 6000.7.1f1 passed 9 Edit Mode and 13 Play Mode tests. The new tests exercise remapped guide prompts, movement through four hallways in both directions across four layouts, pool culling and effect recovery under simulated frame delays. The macOS build passed local signature verification after ad hoc signing. Actual sustained FPS and perceived seam visibility still need a hardware playthrough.

The frame cap now uses display synchronization for exact supported divisors. Sustained missed frame deadlines temporarily disable bloom and film grain. The arcade geometry stays resident and the game activates room banks by position. Reduced intensity bypasses the spatial folds.

## Previous results

| Check | Result |
| --- | --- |
| Unity editor | 6000.7.1f1 (d6f3d73be958), URP 17.7.0 |
| Edit Mode | **9 passed, 0 failed** (`-batchmode -nographics`). 256 seeds, four layouts, socket matching, prerequisite reachability, incorrect reports, replay protection, partial alignment, corrupt-save recovery, settings persistence/FPS-cap clamping, and startup splash/branding logo disabled. |
| Play Mode (headless) | **9 passed, 0 failed, 1 ignored** (`.skip` for camera render without a graphics device). Includes the watermark/branding scan across every screen. |
| Play Mode (graphics) | **10 passed, 0 failed** (`-batchmode` without `-nographics`). Includes every screen watermark scan, FPS slider, static batching, quality toggles, 5-aspect UI layout and camera render validation at 16:9, 16:10, 21:9, 9:16 and ~19.8:9. |
| macOS standalone | Built with `-executeMethod Echo.Editor.EchoProject.BuildMac` (`BuildOptions.StrictMode`): `Builds/macOS/ECHO.app`, 81 MB. Splash screen disabled — build report contains no `Splash Screen Unity Logo` entry (previous build contained the 2.7 MB texture). |
| macOS smoke launch | Player launched with `-batchmode -logFile`: Engine 6000.7.1f1, Metal on Apple M5, UI Toolkit runtime panel built and laid out, no gameplay exceptions. Only warning: Unity's ICU text-segmentation fallback for runtime-created PanelSettings (all shipped strings are ASCII/Latin). |
| Cross-resolution | UI and camera validated at 1280×720, 1600×900 (16:9); 1920×1200 (16:10); 2560×1080 (21:9); 1080×1920 (9:16 portrait); 2340×1080 (19.5:9). Captures reviewed in `Builds/Previews/`. |
| Windows | Not built: the Windows build module is not installed in this editor. `ECHO → Build Windows standalone` was added and fails with a clear message when the module is absent. |
| Linux | Not built for the same reason; `ECHO → Build Linux standalone` entry added. |
| Android / iOS | Not configured; mobile aspects were validated through UI/rendering tests and captures, not on a device. |

## Rendering, performance and UX verification

- Post-processing volume active on standard quality, disabled together with camera post-processing and MSAA on Low quality (PlayMode test).
- Fluorescent flicker disabled by Reduced intensity (`_EchoReduced`) and audio/bob reductions respected.
- Static batching: seed 25 world has 945 statically batched renderers out of 1148; the pool's 421 immutable primitives combine into one mesh with 421 submeshes. Gates, exhibit walls, pickup, interactables, lettering and contact shadows remain separate (verified by play tests).
- FPS cap slider: drag-only UI Toolkit slider, valid range **30–240 FPS**, integer values, default 60, live readout, clamped in `ApplySettings` and `SaveStore.LoadSettings`, persisted through settings save; VSync forced off so the cap is honoured.
- Settings persistence and corrupt/legacy values recover to valid ranges.
- Pool walk route, exhibit shift, report/classify/alignment flow, muted campaign completion and checkpoint continue remain unchanged and passing.

## Watermark / branding verification

- Source/assets/scan: no watermark strings, textures, shaders, UI components or scene objects (`EchoIcon.png` only contains non-visual C2PA metadata; artwork is clean).
- Visual review: 19 captured screens at 1600×900 — main menu, new-dispatch confirm, pause, settings (top and key bindings), rebind prompt, tutorial note, evidence reference/live/spillway, journal, report passages/recordings, classify, alignment, completion, office HUD, pool HUD, debug overlay. No visible, tiled or semi-transparent watermark traces.
- Startup: Unity splash and Unity logo disabled in `ProjectSettings.asset`; rebuilt player has no splash asset and launches directly into the main menu.
- Automated guards: `PresentationTests.AllScreensExposeNoWatermarkOrForeignBrandingElements` and `ProjectBrandingTests.StartupSplashAndBrandingLogosAreDisabled`.

## Current scope

The slice has a complete campaign with ten rooms, twelve anomaly definitions and a finished epilogue. New in this pass: runtime URP grade, symmetric fluorescent lighting with subtle flicker, derelict-pool set dressing and shader decay, dark-themed settings controls, responsive layout for ultrawide/portrait/mobile aspects, full custom font replacement, runtime static batching, and the draggable FPS cap slider.

Still outstanding from the original roadmap: photoreal environment meshes/textures and prefab integration, optional Flooded Atrium, timed 15–30 minute playthrough measurement, and non-macOS player builds (modules not installed).

See [Integration](INTEGRATION.md) for exact Unity test and build commands.

## Pool escape task

The pool now contains two required deck controls. Drain the pool, enable exit power, then use the exit. Tab follows this sequence. Water is removed after draining and a green light appears above the powered exit. Pool progress is saved as poolStage, with zero as the default for older saves.

PoolPlayMode.xml records 14 passing checks, including the guided escape route in all four layouts, rejection of early exit and power attempts, persistence of both pool stages, and water and exit light visibility. PoolEditMode.xml records nine passing checks. These are automated checks, with no child playtesting.
