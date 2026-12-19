# Underfoot | Project explanation and evidence

## The oak’s song

Underfoot asks what a familiar patch of woodland might mean to someone eight centimetres tall. A leaf becomes a landmark, a root becomes a bridge and a small door opens into a river hall. The visitor restores a shared resource and receives a place at the table. Pip draws on the garden gnome and the fairy-tale tradition of hospitality. His invitation offers one route into the story. Players who prefer to explore independently can complete it without speaking to him.

The slider maps equal steps to equal ratios of height. The hollow uses the same calculation, so the controller, walking speed, model, camera and fine details follow the accepted height together. Before growth, capsule queries and a binary search estimate the space available. The moss ring and its descending floor share a triangulated surface with the clearing. Camera-relative movement projects the view onto the ground plane. This lets the player look up at a waterfall without climbing into the air.

World-space pigment samples blend across surfaces according to their normals. Fine grain, dappled light and amber seed lanterns lead toward cooler water. Each stone has a distinct gold mark. A dot product ranks nearby stones by horizontal view direction. One press lifts a kinematic body along an authored arc. The third landing sends a wave along the river mesh. The shader raises the surface and changes its colour and shimmer. Timed emission changes carry that light into the roots and mushrooms.

An original flute, harp and vowel-like score returns as the stream fills. A visible stone count, captions and the guiding moth carry the story with sound muted. Keyboard controls, adjustable text and reduced effects offer alternatives to dragging, fast camera moves and bright bursts. These decisions need feedback from players with different access needs. This Unity experience contributes to the graphics and sound assessment alongside the wider portfolio.

## Final build and evidence

The sign uses hand-drawn mesh strokes. The dirt strip, paired lantern caps and gold leaf markings share one curve. Ground patches keep clear of that curve even where their centres sit off the path. At 8 cm, six honeybees visit wood anemones in the hollow and along the trail. They reuse the same meshes on every visit. Reduced effects or reduced camera motion keeps them perched.

The wanderer and Pip wear embroidered coats with shared pigment grain. The camera follows a spell from the raised hand to its cradle. The first landing sounds an open fifth, the second brings in bowed strings and the third answers with a five-second fanfare. Their light changes follow the order in which the stones land. Reduced effects leave the seals and river readable without the bursts. The final camera holds the three seals together before it follows the water.

Entering the house records the discovery. Crossing the rug after restoration starts the close-up. The wanderer settles first, then Pip walks in and sits down. The shot stays with the pair for six seconds before the closing line fades in. Players can keep exploring with Pip by the fire or reset the entire journey.

### Verification on Windows 11

- **Saved scene.** Unity 6000.6.4f1 passed 205 checks after rebuilding and another 205 after importing only the staged Assets, Packages and ProjectSettings into an empty project directory. The [clean run log](Evidence/walkthrough.txt) includes a Unity Editor Search index exception during import. Both runs exited successfully.
- **Journey.** The checks supply movement to the real controller. One route uses the slider, visits Pip and crosses the bridge. The second walks into the hollow and skips dialogue, with mute, larger text and reduced effects. Both reach the fire on foot. Isolated tests reposition the player for jump, stone-order, interruption, clearance and camera checks. The jumps measured 0.72 s at human size and 0.39 s at 8 cm. Landing compression affects only the rig.
- **Replay and controls.** Both ending actions, the selection change used by the keyboard, pause, reset during the entrance and Pip’s return to the clearing passed in Play Mode. The .NET river harness passed 1,340 assertions across 24 full sequences and additional cases including immediate recasts.
- **Windows player.** The x64 build launched on Intel Arc with Direct3D 12. A saved 798 × 447 window switched to 2560 × 1440 borderless fullscreen. With game and screen preferences cleared it opened at 2880 × 1620 borderless fullscreen. Alt+Enter, Space, Tiny, reset, the settings button and Tab navigation were exercised in the player. Both launches logged an unavailable Direct3D diagnostic queue and no gameplay exceptions. Full journeys were tested in Play Mode.
- **Capture.** The [walkthrough](Evidence/Underfoot.mp4) contains 1,230 Play Mode frames at 20 fps. It cuts longer walks and uses an offline mix of the original tracks timed to the actions. FFmpeg decoded both streams without errors. The [separate stereo recording](Evidence/Runestone-landings.wav) comes straight from Unity’s Play Mode mixer during the three lifts and landings. Its absolute peak was 0.487. The recording was reviewed by ear. Speaker playback, Mac performance and first-time player feedback remain untested.

The editor timing samples in the log include a forced 1280 × 720 render and synchronous pixel readback on 90 frames per view. They measure editor work with capture overhead. See the [run guide](DEMO_GUIDE.md) for build and test commands.

### Captured views

[Opening](Evidence/01-opening-controls.png) · [Honeybees](Evidence/01b-miniature-garden.png) · [Pip](Evidence/02b-Pip-captions.png) · [Sign](Evidence/03-tiny-trail-1.png) · [Root bend](Evidence/03-tiny-trail-3.png) · [Arch](Evidence/03-tiny-trail-6.png)

[First note](Evidence/04-landing-1.png) · [Second note](Evidence/04-landing-2.png) · [Awakening](Evidence/04-landing-3.png) · [Muted victory](Evidence/04j-muted-720p.png) · [Hearth](Evidence/06-warm-home.png) · [Ending at 130%](Evidence/06-ending-large-720p.png)

## Original assets and approach

The project uses original procedural geometry and shaders for the woodland, river, runestones, clothing, characters and props. The editor bakes a repeatable pigment texture and combines decorative meshes by material. The runtime reuses its detail layers, stone bodies, line, particle systems and material property block. The levitation follows scripted kinematic paths with player-clearance checks. The river uses an authored surface and moving shader front. Neither feature simulates fluid dynamics.

The [audio register](Assets/Underfoot/Audio/README.md) lists the synthesis sources for the original tracks. No third-party models, textures, samples or packages were added. The existing Unity built-in font, interface sprites and course example remain in use.
