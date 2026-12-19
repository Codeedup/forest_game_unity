# Underfoot | Project explanation and evidence

## The oak’s song

Underfoot asks what a familiar patch of woodland might mean to someone eight centimetres tall. A leaf becomes a landmark, a root becomes a bridge and a small door opens into a river hall. Pip draws on the garden gnome and the fairy-tale tradition of hospitality. Visitors can restore the shared water without talking to him. The spare cushion at his fire offers a welcome, though the ending assumes that sitting together indoors will feel like home.

Walk with WASD, look with the arrows and press E to interact. Enter the golden ring to shrink or press Tab and use the arrows to adjust height. Equal slider steps multiply height by a constant ratio. From 8 cm, one key tap requests about 8.64 cm. A linear slider with the same step count would jump to 12.05 cm, making it harder to adjust height near the tiny door. Capsule queries and a binary search limit growth under roots. Camera-relative movement projects the view onto the ground plane so looking up at the waterfall keeps the walker grounded.

World-space pigment samples blend according to surface normals. Dappled light and amber seeds lead toward cooler water. A dot product ranks nearby stones by view direction. Pressing E lifts the marked stone along a scripted arc. The third landing sends a wave along the river mesh. A shader raises the surface and changes its colour and shimmer. Light spreads into the roots and mushrooms.

Forest sounds and brief musical answers leave space for the oak’s song. Only when the third stone lands does the full flute, harp and vowel-like score begin. Players can follow the change with sound muted through the moving water, stone count and captions. Adjustable text, a guiding moth and reduced effects offer ways to change how much help or motion the player experiences.

## Final build and evidence

The sign uses hand-drawn mesh strokes. The dirt strip, paired lantern caps and gold leaf markings share one curve. Ground patches keep clear of that curve even where their centres sit off the path. At 8 cm, six honeybees visit wood anemones in the hollow and along the trail. They reuse the same meshes on every visit. Reduced effects or reduced camera motion keeps them perched.

The wanderer and Pip wear embroidered coats with shared pigment grain. The camera follows a spell from the raised hand to its cradle. The first landing sounds an open fifth, the second brings in bowed strings and the third answers with a five-second fanfare. Their light changes follow the order in which the stones land. Reduced effects leave the seals and river readable without the bursts. The final camera holds the three seals together before it follows the water.

Entering the house records the discovery. Crossing the rug after restoration starts the close-up. The wanderer settles first, then Pip walks in and sits down. The shot stays with the pair for six seconds before the closing line fades in. Players can keep exploring with Pip by the fire or reset the entire journey.

### Changes after playtesting

Feedback identified unclear directions and music that gave away the restoration too early. The forest now opens with ambience. The [first prompt](Evidence/01-opening-controls.png) names the ring and the shrink key. A review of Pip’s sightline showed the house in front of the player and the trail behind them. [Pip’s invitation](Evidence/02b-Pip-captions.png) now brings up a direction and the guiding moth immediately. At the bridge, [turn instructions](Evidence/04-turn.png) give way to the stone’s name and the E key when it comes into focus. The closing message uses [original illustrated woodgrain, acorns and fungi](Tools/Fireside.svg) with live, resizable text.

### Verification on Windows 11

- **Saved scene.** Unity 6000.6.4f1 passed [221 checks](Evidence/walkthrough.txt) in the final Play Mode run. These include the immediate turn cue at Pip and the score staying off through both early landings. The earlier clean import test covered the previous revision.
- **Journey.** The checks supply movement to the real controller. One route uses the slider, visits Pip and crosses the bridge. The second walks into the hollow and skips dialogue, with mute, larger text and reduced effects. Both reach the fire on foot. Isolated tests reposition the player for jump, stone-order, interruption, clearance and camera checks. The jumps measured 0.72 s at human size and 0.39 s at 8 cm. Landing compression affects only the rig.
- **Replay and controls.** Both ending actions, the selection change used by the keyboard, pause, reset during the entrance and Pip’s return to the clearing passed in Play Mode. The .NET river harness passed 1,340 assertions across 24 full sequences and additional cases including immediate recasts.
- **Windows player.** The updated x64 player reached 2880 × 1620 borderless fullscreen in a Windows 11 batch launch on Intel Arc with Direct3D 12. The log reported an unavailable Direct3D diagnostic queue and no gameplay exceptions. The archive passed its integrity check and all 163 files matched the build. Full journeys were tested in Play Mode. The earlier interactive Windows controls test covered the previous revision.
- **Capture.** The [walkthrough](Evidence/Underfoot.mp4) contains 769 Play Mode frames at 20 fps, lasting 38.45 seconds. Longer walks are cut. The offline mix starts the oak score at 22.70 seconds, on the third landing. FFmpeg decoded both streams without errors. The [stereo recording](Evidence/Runestone-landings.wav) comes directly from Unity’s mixer during the three lifts. It was reviewed by ear and peaked at 0.504. A separate instantaneous batch listener sample returned zero. Speaker playback, Mac performance and first-time navigation with the revised instructions remain unverified.

The editor timing samples in the log include a forced 1280 × 720 render and synchronous pixel readback on 90 frames per view. They measure editor work with capture overhead. See the [run guide](DEMO_GUIDE.md) for build and test commands.

### Captured views

[Opening](Evidence/01-opening-controls.png) · [Honeybees](Evidence/01b-miniature-garden.png) · [Pip](Evidence/02b-Pip-captions.png) · [Sign](Evidence/03-tiny-trail-1.png) · [Root bend](Evidence/03-tiny-trail-3.png) · [Arch](Evidence/03-tiny-trail-6.png)

[First note](Evidence/04-landing-1.png) · [Second note](Evidence/04-landing-2.png) · [Awakening](Evidence/04-landing-3.png) · [Muted victory](Evidence/04j-muted-720p.png) · [Hearth](Evidence/06-warm-home.png) · [Ending at 130%](Evidence/06-ending-large-720p.png)

## Original assets and approach

The project uses original procedural geometry and shaders for the woodland, river, runestones, clothing, characters and props. The editor bakes a repeatable pigment texture and combines decorative meshes by material. The runtime reuses its detail layers, stone bodies, line, particle systems and material property block. The levitation follows scripted kinematic paths with player-clearance checks. The river uses an authored surface and moving shader front. Neither feature simulates fluid dynamics.

The [audio register](Assets/Underfoot/Audio/README.md) lists the synthesis sources for the original tracks. No third-party models, textures, samples or packages were added. The existing Unity built-in font, interface sprites and course example remain in use.
