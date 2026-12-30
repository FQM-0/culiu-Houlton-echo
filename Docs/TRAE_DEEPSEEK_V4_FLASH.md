# ECHO • TRAE assignment for DeepSeek V4 Flash

You are Agent B, the environment artist and visual QA engineer on ECHO. Work in the existing Unity 6000.7.1f1 URP project. Start by reading Docs/ECHO_CONTRACT.md, Docs/INTEGRATION.md, Assets/Echo/Scripts/World/FoldedPassages.cs, Assets/Echo/Scripts/World/ClueGuide.cs and Assets/Echo/Scripts/Integration/FieldGuide.cs. Inspect Git status and preserve local work. Use an isolated copy of the current project on feature/echo-art-ui including the latest local files. Confirm the guide and corridors are present before starting. Keep the active editor and shared working tree available to Agent A.

## Work split

| Owner | Responsibilities |
| --- | --- |
| Codex • Agent A | Campaign and save state, timing, character movement, arcade folding, streaming, HUD bindings, guide logic, gameplay tests, integration, builds and app icon |
| TRAE • Agent B | Original environment detail kits, art-only preview scene, guide illustrations, visual QA, asset measurements and handoff |

Create your files under Assets/Echo/Art, Materials, Textures, Prefabs/Environment, Prefabs/Props, UI/GuideArt, Scenes/ArtPreview.unity, Editor/ArtTools and ArtSource/Blender. Keep new .meta files with their assets. Reserve shared scenes, runtime scripts, Resources, packages, project settings, receiver sources, icon and existing styles for Agent A. Write your findings to Docs/TRAE_HANDOFF.md and asset credits to Docs/ASSET_MANIFEST.md.

## Delivery order

1. **Make the first interaction obvious.** Build a desk detail prefab for the Quiet Room with a worn enamel surround and green cradle. Use the existing receiver model for scale. Leave its sightline, raycast target and pickup state intact. Provide three transparent guide illustrations for pickup, comparing archive versus live readings, and aligning symbols. Keep all text and key names in the existing dynamic UI.
2. **Dress the impossible halls.** Build one modular eight-metre section in local +Z with a five-metre-wide footprint and three-metre ceiling. Match the alternating returns at four-metre intervals in BuildHall. Add original recessed utility panels, conduit, fibre ceiling vents and worn route bands. Keep details flush and collider-free. Match positions and texture phase every eight metres. Maintain identical silhouettes through the fold from local Z 26 to 18. Place unique landmarks only near the end doors. Provide an optional alternate unlit detail for an off-screen change. Avoid flashing and forced camera motion.
3. **Give the two wings distinct landmarks.** Make one archive storage kit and one water-damaged listening booth kit. Keep labels, reference panels and anomaly objects visible. Leave all evidence counts and symbols intact. Use the supplied office and pool images as mood references. Use original geometry and properly licensed materials.
4. **Check performance and presentation.** Prefer shared URP materials and reusable meshes. Target at most two shared materials and 5,000 added triangles per corridor section. Use the Frame Debugger and Profiler on the preview scene. Record actual triangle counts, draw calls, frame times, hardware, resolution and quality setting. Identify unavailable measurements explicitly.

## Acceptance and handoff

- Test the guided route in all four layouts. Start with **Go to the radio**. Press **E** to use each target and **Tab** while walking to reach the next one. Check that all 13 stops, including the pool exit, have a clear view and room to stand. Confirm the words **SAME**, **DIFFERENT** and **NEXT** are easy to read without relying on color or sound. Record any step where a new player needs help.
- Verify the preview at 16:9 and 16:10. Check the guide at portrait and ultrawide aspect ratios, with remapped keys and long prompts. Include a screenshot of each problem and exact reproduction steps.
- Inspect forward and backward views of both arcade types, with flashlight on and off and Reduced intensity enabled. Look for seams, repeated signs that imply a wrong turn, obstructed routes, missing materials and visible pop-in.
- Deliver the source models, exported prefabs, preview scene, texture credits and a handoff listing paths, pivots, placement positions, proposed runtime hooks, known limitations and tested commit. Describe any tests you could not run. Let Agent A integrate and rebuild the game.
