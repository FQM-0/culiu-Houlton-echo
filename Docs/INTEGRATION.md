# Integration

## Editor and project

The project was created in a new folder on `feature/echo-core` using the installed Unity 6000.7.1f1 desktop URP template. The package lock pins URP 17.7.0, Input System 6.7.0, Test Framework 1.9.0 and UGUI 2.7.0. The two scenes assemble a single main runtime. The runtime owns generated materials, clips, the URP grading volume and the static batches. The serialized AudioMixer exposes Master, Ambience, Effects and Receiver independently.

## TRAE handoff

Coordinate art edits through the ownership table in [the contract](ECHO_CONTRACT.md). A handoff can start with an original environment or prop FBX, a material list and a collider proxy. Use the original receiver as an import reference. The Blender source is in `ArtSource/Blender/EchoReceiver.blend`, and the checked-in FBX is in `Assets/Echo/Resources/Models`. The generator can be run from the project root with Blender in background mode and the supplied Python file.

To replace a room's visuals, retain its wall sockets, evidence panels and interaction bounds, and verify the walk from portal center to the clue. Keep the archived titles and live measurements readable from the approach. Art additions should be tested with muted audio and Low quality enabled. Register callbacks via `EchoGame.StateChanged` and draw presentation from `EchoGame.Snapshot()` where state binding is needed.

The bundled terminal UI, materials and synthesized audio are playable engineering assets. The wider TRAE environment art, UI prefab integration and soundscape remain open for a future art pass.

## Typography

All interface and in-world text now uses an original pairing shipped in `Assets/Echo/Resources`:

- **IM Fell English / IM Fell English SC** (Igino Marini, SIL OFL) — wordmark, titles, archival labels, kickers and in-world TextMesh signage. License: `Docs/IMFellEnglish-OFL.txt`.
- **Alegreya Sans Regular / Medium** (Huerta Tipográfica, SIL OFL) — body copy, buttons, settings labels, numeric fields and HUD chips. License: `Docs/AlegreyaSans-OFL.txt`.

The previous Barlow Condensed and Special Elite fonts and their license files were removed. UI Toolkit references the fonts by URL in `EchoUI.uss`; 3D lettering loads `Resources/IMFellEnglish.ttf`.

## Static batching invariant

`EchoWorld.Build` merges immutable opaque `Echo/Annex` surfaces per room into a `Static geometry` child. Do not move gates, exhibit walls (`BuildEvidence`), the receiver pickup, `Interactable` boards, `TextMesh` lettering or transparent contact quads into that container — their objects must stay individually toggleable/destroyable. New static architecture built through `Box` inside a room root is batched automatically.

## Branding and watermark guard

The Unity splash screen and Unity logo are disabled (`ProjectSettings.asset`) so the player launches straight into the main menu; no custom splash logos exist. `ProjectBrandingTests` (EditMode) and `PresentationTests.AllScreensExposeNoWatermarkOrForeignBrandingElements` (PlayMode) guard against reintroducing splash branding or watermark-like UI text/identifiers on any screen.

## Commands

From the project root on this Mac, set `unity=/Applications/Unity/Hub/Editor/6000.7.1f1/Unity.app/Contents/MacOS/Unity` in the shell:

```sh
"$unity" -batchmode -nographics -projectPath "$PWD" -runTests -testPlatform EditMode -testResults /tmp/echo-editmode.xml
"$unity" -batchmode -nographics -projectPath "$PWD" -runTests -testPlatform PlayMode -testResults /tmp/echo-playmode.xml
"$unity" -batchmode -projectPath "$PWD" -runTests -testPlatform PlayMode -testResults /tmp/echo-playmode-gfx.xml
"$unity" -batchmode -nographics -quit -projectPath "$PWD" -executeMethod Echo.Editor.EchoProject.BuildMac
```

The first PlayMode command is the headless gate (camera render test is ignored without a graphics device). Run the second PlayMode command without `-nographics` to execute the camera render validation. Additional editor menu entries `ECHO/Build Windows standalone` and `ECHO/Build Linux standalone` exist; they require the corresponding Unity build module (only `MacStandaloneSupport` and `WebGLSupport` are installed here), and the batch methods are `Echo.Editor.EchoProject.BuildWindows` / `BuildLinux`.

Allowable local test artefacts: `/tmp/echo-*.xml`, `/tmp/echo-*.log`. The Unity editor's `-batchmode` invocation needs access to its licensing client outside the command sandbox.
