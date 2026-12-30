# ECHO

A first-person mystery set beneath the Meridian Annex. The building reconstructs its rooms from incomplete recordings. Compare the archived references with what you find, recover three memories, and reconstruct the way out.

## Play

On the development Mac, open **Builds/macOS/ECHO.app**. To work on the project, add this **ECHO** folder in Unity Hub and use Unity **6000.7.1f1**. Open `Assets/Echo/Scenes/Bootstrap.unity` and press Play. **ECHO → Build macOS standalone** in the Unity editor rebuilds the app.

| Control | Action |
| --- | --- |
| WASD and mouse | Move and look |
| E | Interact with the focused object |
| F | Toggle flashlight |
| R | Toggle receiver sampling mode |
| J | Field journal |
| Esc | Pause or close the current panel |
| Tab while walking | Go straight to the next clue, quiz or exit |
| Tab and Return in menus | Select and press a button |

Start with **Go to the radio**. Press **E** to pick it up. Press **Tab** while walking to face the next clue, then **E** to check it. On a clue page, click **Go to…** to move on. You can also walk on your own. Reopen the guide from the pause menu.

Each clue shows its old and new versions together. Pick the room marked **DIFFERENT** in the sign and sound quizzes. Answer **Same** or **Different** for each display to get your third key. Copy the shape marked **NEXT** to unlock the pool. There, drain the pool with the first button and turn on the exit power with the second button. The water disappears and a green light marks the open exit. Tab guides you to each button and the exit. Wrong answers let you retry in place and keep completed shapes. Settings include a draggable frame-rate cap slider (30–240 FPS), remappable gameplay keys, captions, sensitivity, FOV, camera bob, reduced intensity, a low-quality mode and independent audio levels.

Progress saves locally under Unity's persistent data path. Continue places you at the last calibrated anchor and restores evidence, classifications, and partial alignment. Wrong decisions preserve completed rewards. A new dispatch chooses a new seed and replaces the current continue slot.

## Project files

- `Assets/Echo/Scenes` contains the game entry and runtime scenes.
- `Assets/Echo/Scripts` contains world generation, the player controller, puzzle rules, save and audio systems, and the UI.
- `Assets/Echo/Resources` contains the original receiver FBX, audio mixer, terminal styles and the IM Fell English / Alegreya Sans fonts.
- `ArtSource/Blender` contains the editable receiver source and reproducible export script.
- `Assets/Echo/Tests` contains Unity Edit Mode and Play Mode coverage.
- `Docs` contains the integration contract, handoff details, production audit, change log and verification report.

The campaign uses four orientations of a ten-room floor plan with seeded anomalies. The exhibit shift changes the display only after its room has been vacated and leaves the door sockets and structural collision intact.
