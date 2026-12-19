# Underfoot | The Hollow Oak Awakening

This is the current guide for the Unity experience. The river carries the oak’s song, and three runestones have fallen into its path.

## Play on Windows

Extract the [Windows x64 ZIP](Evidence/Underfoot-Windows-x64.zip) and launch `Underfoot.exe` from the extracted folder. Keep the data folder, libraries and executable together. The game requests the selected monitor’s native borderless fullscreen mode each time it starts. Alt+Enter toggles windowed mode for the session. Alt+F4 closes the player.

## Run in Unity

1. Open the repository root in a licensed **Unity 6000.6.4f1** editor. Keep the built-in renderer and legacy input.
2. Open **`Assets/Underfoot/Scenes/UnderfootDemo.unity`** and press **Play**. Click the Game tab if it does not have keyboard focus.
3. For a quick preview, [watch the walkthrough](Evidence/Underfoot.mp4). See [the project explanation and checks](AWAKENING_NOTES.md) for methods and limits.

The demo is the first enabled build scene. **Underfoot → Build or rebuild demo scene** is optional and replaces the generated scene and named assets. Save hand edits separately before rebuilding. Generation never runs automatically on import or Play. The course example remains in `Assets/Scenes/SampleScene.unity`.

## Controls

| Action | Keyboard | Pointer |
| --- | --- | --- |
| Walk and jump | WASD and Space | |
| Look | Arrow keys | Hold right mouse and drag |
| Change height | Tab, Left/Right to step, Tab or Enter to release | Drag the acorn |
| Tiny / Human | 1 / 2, or Home / End with height focused | Tiny / Human buttons |
| Talk to Pip or lift a marked stone | E once per interaction | |
| Pause and resume | Esc | Settings / Resume |
| Choose a setting | Up/Down or Tab/Shift+Tab, Left/Right to change, Enter to select | Click a row or its arrows |
| Mute everything | M | Sound button |
| Restart the journey | R | Restart journey in Settings |
| Choose an ending action | Tab or arrow keys, then Enter | Keep exploring / Play again |

Settings include 100%, 115% and 130% text, high contrast, camera sensitivity, vertical inversion, reduced camera motion, reduced effects, extra guidance, and separate music, ambience and effects levels. Preferences survive reset and are stored locally. Dialogue is captioned. The verification command runs with separate temporary settings.

## A route through the oak

- **The wishing hollow.** Walk forward into the ring below the golden seed or jump across its lip. Watch for bees lifting off the little flowers as you shrink. Walk up any side of the bowl. The slider takes over if adjusted mid-shrink. To skip the hollow, choose Tiny and walk around the rim.
- **The invitation.** Pip stands to the left of the stepping stones. Talk to him twice or follow the glowing mushrooms past the sign, around the right-hand root and up to the star above the arch. When Pip speaks, a golden moth and a written direction point toward the Old Oak sign. To bring the guide back, stand still for about five seconds or turn on Extra guidance.
- **The three notes.** Enter the arch while small. Stop on the near bank just before the bridge. Follow the on-screen Left or Right Arrow instruction until gold brackets appear. Press E to lift the named stone, watch it settle, then face another. Leaf, Star and Moon can move in any order. If a stone waits for room, step back or press 1. Manual camera movement cancels the spell framing.
- **The return.** The full score starts when the third stone lands. Watch water and light run through the hall. The root bridge leads to the far mushrooms. To finish, leave through the same arch and follow the moth around the outside of the root to Pip’s lit home. Enter at 8 cm and cross the rug toward the fire. Pip joins you on the other cushion. After a few quiet seconds the closing line appears. Keep exploring leaves Pip by the fire. Play again or R brings you both back to the clearing.

## Rebuild and test

Save your work before running **Underfoot → Verify saved demo in Play Mode**. It opens the saved demo, runs two complete walks and targeted regression checks, writes screenshots and `walkthrough.txt` under ignored `Logs/Underfoot/`, then exits Play Mode. The first route uses the slider and talks to Pip. The second walks into the hollow and skips dialogue with sound muted and assists on. Only the separate interruption, permutation, geometry and camera checks reposition the player.

For unattended testing with the editor closed, run this in PowerShell from the repository root. The process exits after the walkthrough. Omit `-nographics` so captures and shaders can be checked.

```powershell
$unity = 'C:\Program Files\Unity\Hub\Editor\6000.6.4f1\Editor\Unity.exe'
$project = (Get-Location).Path
$arguments = '-batchmode -projectPath "{0}" -executeMethod Underfoot.Editor.UnderfootVerification.RebuildAndCheck -logFile "{0}\Logs\journey.log"' -f $project
New-Item -ItemType Directory -Force Logs | Out-Null
$run = Start-Process -FilePath $unity -WindowStyle Hidden -ArgumentList $arguments -PassThru -Wait
$run.ExitCode
```

For a fast check without opening Unity, run `dotnet run --project Tools/RiverChecks/checks.csproj` with the .NET 10 SDK. The harness links the game’s river script, reads the authored positions and substitutes small test doubles for engine services. It cannot test actual collisions, rendering, playback or input devices.

To build the Windows player from the saved scene with the editor closed, use the same `$unity` and `$project` variables.

```powershell
$arguments = '-batchmode -quit -projectPath "{0}" -buildWindows64Player "{0}\Build\Windows\Underfoot.exe" -logFile "{0}\Logs\windows.log"' -f $project
$run = Start-Process -FilePath $unity -WindowStyle Hidden -ArgumentList $arguments -PassThru -Wait
$run.ExitCode
```

## Record a new walkthrough

For a fresh capture, use an empty `Logs/Underfoot/Film` folder. In the PowerShell command above, change `Underfoot.Editor.UnderfootVerification.RebuildAndCheck` to `Underfoot.Editor.UnderfootVerification.StartCheck` and add `-underfootFilm` inside the argument string. This records the saved scene at 20 frames per second with cuts during longer walks. It runs a shorter journey than the full test suite.

After Unity exits successfully, run `python -B Tools/render_walkthrough.py` with Python 3.10 or newer, NumPy, FFmpeg and ffprobe installed. The film pass also records the in-game stereo mixer during the three lifts into `landings.f32` with its sample rate in `sample-rate.txt`. The script mixes the original tracks offline using event times from the capture, checks both streams and decodes the resulting `Logs/FilmMix/Underfoot.mp4` for errors.
