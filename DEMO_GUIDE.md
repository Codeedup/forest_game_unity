# Underfoot

A hooded wanderer changes size to notice a woodland's overlooked details, find a small door into a great hollow oak with a river running through it, and visit a welcoming home beneath its roots.

## Run

Open this repository in **Unity 6000.6.4f1**, open `Assets/Underfoot/Scenes/UnderfootDemo.unity`, and press **Play**. The scene, materials, meshes, prefabs and references are already saved. The original `Assets/Scenes/SampleScene.unity` and its teaching scripts are preserved. Underfoot is the first enabled build scene. The repository is registered in Unity Hub as **forst_game_unity**.

If rebuilding the procedural artwork is necessary, stop Play Mode and choose **Underfoot > Build or rebuild demo scene**. This replaces only the generated Underfoot scene and its named assets. Save any changes to the generated scene elsewhere before rebuilding it. Generation never runs automatically on reload or Play.

## Short demonstration

1. Show the hooded human wanderer, permanent leaf, roots and mushrooms. Walk with **WASD** and orbit with **right mouse drag**.
2. Drag **YOUR HEIGHT** towards Tiny (8 cm). Moss, leaf lace and tiny mushrooms appear; releasing the slider gives one soft descending cue. Growing in open space gives a complementary rising cue. Blocked growth gives a text prompt instead of a successful grow sound.
3. Approach Pip, just left of the stepping stones, and press **E**. His captions point to the little door in the old oak; press **E** again for a second line.
4. Follow the trail of small glowing mushrooms (and the **OLD OAK >** sign) around the tip of the right-hand guardian root to an arched door at the foot of the oak. At human height the oak is simply a very large old tree and the door is knee-high: a 1.7 m wanderer cannot fit.
5. Shrink and walk in. A gentle ramp leads up to the bank of a wide, glowing river that runs right through the hollow trunk, fed by a waterfall from a crack in the wall and slipping away under an arching root. At 8 cm the hall is about 40 body-heights across and the river is about 12 body-heights wide. Invisible bank rails keep a small walker from falling into the channel; a fallen mossy root is the bridge to the far bank and its giant glowing mushroom. Growing inside the doorway is limited by the real passage geometry.
6. Walk into the warm home (always lit now) and try growing: real geometry limits available height. Return to Tiny to move freely.
7. Press **R** to restore the opening state, including size, discoveries and dialogue.

**M**, or **Sound on/off**, controls music, ambience, size cues and the river. The mute preference survives reset. Size feedback waits until a slider adjustment finishes, with a short cooldown and a minimum change to avoid jitter. The river loop is spatial, so it is heard near the oak door and fills the hollow, while the trunk muffles the forest ambience.

The earlier blocked-spring quest (route choice, squirrel patrol, seed trails and the twig) has been removed for now; the hollow oak is built by `Editor/UnderfootHollowOakBuilder.cs`.

Dialogue is captioned text. Each of Pip's lines also plays a short original babble (under 2 s), synthesised in code from the caption by `UnderfootGnomeVoice.cs`: soft pentatonic blips that rise at a question. It is not speech; the captions carry every word, and it follows the sound toggle. No recorded speech, microphone capture, speech recognition, paid asset, network service or new package is used. The installed package manifest supplies no speech recognizer; microphone capture alone would not recognize words. Optional push-to-talk recognition remains a future option.

## Formative evidence

| Requirement | Where to see it |
| --- | --- |
| C# object movement | `UnderfootPlayer.cs`: camera-relative CharacterController movement, gravity, turning and procedural walking |
| Continuous mathematical relationship | `UnderfootDemo.cs`: logarithmic height slider; `UnderfootPlayer.cs` and `UnderfootCamera.cs`: height-dependent collision, speed and framing |
| Logical conditions and spawning | `UnderfootDetails.cs`: below 50 cm, 34 moss clusters, raised leaf veins and bark relief appear; below 15 cm, 22 inkcap / rose bellcap colonies plus fine leaf veins and dew appear. All 59 created roots are reused, with hysteresis to prevent flicker |
| Physics and collisions | `UnderfootPlayer.cs`: CharacterController gravity and contacts against the hollow oak's mesh colliders (door passage, ramp, river banks, bridge) and capsule-overlap growth limits. No dynamic Rigidbody is in the scene since the twig was removed; the original seed prefab is preserved |
| Interaction and discovery | `UnderfootGnome.cs` and `UnderfootDemo.cs`: range and height checks, captioned hints, river-hall and home discovery, confined growth |
| Reproducible authoring | `Editor/UnderfootBuilder.cs`: saved scene, original procedural models and built-in-renderer materials |
| Sound | `UnderfootSoundscape.cs`: original flute and plucked-string tune, wind, leaf rustle, birds and faint insects; looping, mute fade, sheltered home ambience, debounced size cues and a spatial river loop; the forest ambience is muffled inside the oak |

Expand **Underfoot demo > Runtime - moss / tiny mushrooms** in the Play Mode hierarchy to inspect the created objects. They are instantiated on first crossing, hidden when growing, and reused thereafter, including after reset. The leaf details are attached to the permanent fallen leaf. Decorative detail has no colliders, and its meshes are combined by material to keep rendering costs modest. Legacy input and the built-in renderer are retained.

## Visual charm pass (`feature/visual-charm`)

The woodland now reads as a storybook clearing at golden hour turning to dusk. Everything is still generated by the builders (built-in renderer, no new packages, no downloaded assets), and gameplay geometry, colliders and routes are unchanged.

- **Light and atmosphere:** a small gradient dusk skybox (`DuskSky.shader`) with a warm horizon and early stars, a low amber sun with long shadows, cool lavender trilight ambient and blue-green exponential fog.
- **One image effect:** `UnderfootStorybookGrade` on the camera (one shader, four tiny passes): soft bloom for emissive glows, warm-highlight / cool-shadow split toning, a slight saturation lift and a vignette. All strengths are in the Inspector.
- **Living light:** bounded particle fireflies and motes (densest by the home), three soft canopy light shafts, and a gentle flicker on the home lights. Glows are emissive or additive; no extra real-time lights.
- **Forest and ground:** tapered, bent trunks with root flares, layered canopies with warm tops and hanging moss, two darker outer rings fading into fog; colour patches, a worn path edge, autumn leaves, clover, forget-me-nots and buttercups (kept off the routes). Decoration is combined by material, with no colliders.
- **The root home:** a curved root-wood vault, stone hearth with embers, round rug, books and jars, hanging herbs, a teapot with two cups and a tiny dusk window. Interior decoration sits on a layer the sun skips, so no light leaks through the walls.
- **Characters:** the wanderer has shy eye glints, a pumpkin scarf, a stitched hem and an emissive hand lantern; Pip has rosy cheeks, a bulbous nose, a curled hat tip and a belt.
- **Interface:** smaller parchment cards with dark ink text, captions low on screen, a lighter controls bar and an acorn slider handle.
- **River hall:** the river shimmers teal with ripple rings, a waterfall with mist and foam, glowing mushrooms, arching roots up the walls, hanging moss and a cool skylight beam. The interior sits on the sheltered layer with three interior-only lights, so nothing leaks onto the hut or clearing.
- **Sound:** three soft synthesised evening crickets in the forest ambience (the music is unchanged).

Review renders now include `00-dusk-wide`, `08-miniature-meadow`, `09-wanderer-portrait`, `10-oak-door-and-trail`, the `03`/`04*` hollow-oak views and `07-human-scale-oak` alongside the existing views.

## Checks and limits

The feature branch uses Unity **6000.6.4f1**, built-in rendering and legacy input. Existing course examples and package versions are retained. `Underfoot > Verify saved demo in Play Mode` runs the actual controller and PhysX against the saved scene; results and camera renders are written to ignored `Logs/Underfoot/`. Save any current scene before using the command, which opens the saved demo and exits Play Mode when finished.

For the hollow-oak pass (branch `model-slots`), the rebuilt walkthrough passes **all 43 checks** in Unity 6000.6.4f1 batch mode on Windows: the glowing trail to the door, growth limited inside the door, the ramp to the near bank, bank guards, the root bridge to the far bank, the 1.7 m wanderer kept out of the door, and the unchanged home, size, detail and sound checks. One visual-style review of the renders was done and its should-fix findings addressed.

Earlier, on `feature/visual-charm`, the rebuild plus Play Mode walkthrough passed **all 65 checks** in Unity 6000.6.4f1 batch mode on Windows (including a new check that the dusk sky and image effect are supported), and every render was inspected after each step. One independent visual-style review of the final renders was carried out and its must-fix and should-fix findings were addressed. Windows is the available test platform; performance and appearance on a recent Mac, and standalone builds, remain unverified. Automated audio checks establish playback and signal data, not a human listening review (batch mode has no audio device, so live output RMS reads 0).

## Local project and Hub warning

All scene, model, material, script and audio assets are stored in this repository. The inherited `S04_physics-101` / `cassieldotcom` Unity Cloud association caused HTTP 403 errors because this account could not access that organization. Its project and organization IDs have been cleared, Unity services remain disabled, and the unused Unity Version Control package has been removed. Work locally at the repository root and use Git / GitHub for version control. The template's recovery scene is preserved under `Assets/_Recovery/`.

Hub's yellow **Built-In Render Pipeline is deprecated** notice describes Unity's renderer roadmap, rather than a missing pipeline or broken shader. Unity 6.6 still supports this renderer; the notice can be dismissed in Hub. No URP conversion is needed to run this project. See [Unity's render-pipeline announcement](https://unity.com/topics/render-pipelines-strategy-for-2026).

Hub now shows the project as disconnected from Unity Cloud, with its GitHub remote intact. If Play Mode is silent, enable the speaker control in the **Game** view toolbar as well as **Sound on** in the game. Hub can retain its informational deprecated-renderer issue icon after dismissing the banner.

The optional **Underfoot > Verify saved demo in Play Mode** command runs a short acceptance walkthrough using the actual controller and physics, then exits Play Mode. It writes results and runtime camera renders to ignored `Logs/Underfoot/`. It opens the saved scene; save your current scene before running it. The captured images supplement the playable scene and omit the overlay UI.

Both audio loops are original, procedurally composed assets; no soundtrack or field recording was imported. They can be regenerated with `python Tools/generate_underfoot_audio.py` (NumPy required only for regeneration). Music and forest levels are adjustable on **Underfoot demo > Underfoot Soundscape** in the Inspector. Models and animation remain simple procedural artwork, focused on a short route and a sheltered furnished alcove.

## Presentation and next steps

Explain the concept, demonstrate movement / scale / spawning / physics, then show the relevant scripts. Changing body size changes what attracts attention and which spaces are accessible; the detail thresholds are an artistic model of attention, not a biological model of insect vision.

Over the next three weeks, first stabilise navigation and the camera at all sizes; then improve close-up woodland detail, encounters and intentional audio; finally develop and verify the separate WebGL/WebAudio application and prepare documentation and walkthroughs. Confirm this plan against the official assessment brief and deadline. A musical companion involving the gnome is a possible direction, not an agreed web design.

The main challenges are camera obstruction across scales, safe growth under roots and through the oak door, and procedural art that holds up close. The later final applications still need both visual and sonic elements; this formative prototype does not replace the official assessment requirements.
