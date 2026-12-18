# Underfoot | The Hollow Oak Awakening

This is the current guide for the Unity experience. The river carries the oak’s song, and three runestones have fallen into its path.

## Run the journey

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

Settings include 100%, 115% and 130% text, high contrast, camera sensitivity, vertical inversion, reduced camera motion, reduced effects, extra guidance, and separate music, ambience and effects levels. Preferences survive reset and are stored locally. Dialogue is captioned. The verification command runs with separate temporary settings.

## A route through the oak

- **The wishing hollow.** Walk forward into the ring below the golden seed or jump across its lip. Walk up any side of the bowl. The slider takes over if adjusted mid-shrink. To skip the hollow, choose Tiny and walk around the rim.
- **The invitation.** Pip stands to the left of the stepping stones. Talk to him twice or follow the glowing mushrooms past the sign, around the right-hand root and up to the star above the arch. If you lose the trail, stand still for about nine seconds or turn on Extra guidance. A golden moth and a written direction point the way.
- **The three notes.** Enter the arch while small. Stop on the near bank just before the bridge. Turn right toward the falls. Brackets and the name in the prompt identify the selected stone. Press E, watch it settle, then face another. Leaf, Star and Moon can move in any order. If a stone waits for room, step back or press 1. Manual camera movement cancels the spell framing.
- **The return.** Watch water and light run through the hall. The root bridge leads to the far mushrooms. To finish, leave through the same arch and follow the moth around the outside of the root to Pip’s lit home. Enter at 8 cm. You can stay, explore, or replay with R.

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

## Record a new walkthrough

For a fresh capture, use an empty `Logs/Underfoot/Film` folder. In the PowerShell command above, change `Underfoot.Editor.UnderfootVerification.RebuildAndCheck` to `Underfoot.Editor.UnderfootVerification.StartCheck` and add `-underfootFilm` inside the argument string. This records the saved scene at 20 frames per second with cuts during longer walks. It runs a shorter journey than the full test suite.

After Unity exits successfully, run `python -B Tools/render_walkthrough.py` with NumPy, FFmpeg and ffprobe installed. The script mixes the original tracks offline using event times from the capture, checks both streams and decodes the resulting `Logs/FilmMix/Underfoot.mp4` for errors.
