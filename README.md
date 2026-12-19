# Forest Game Unity

## Underfoot · The Hollow Oak Awakening

Shrink into the woodland, lift three enchanted runestones and bring the oak’s song back to its roots. See the [current run guide](DEMO_GUIDE.md) for controls, the route and testing commands, and [project notes](AWAKENING_NOTES.md) for the graphics and sound explanation and verification limits.

Open this repository in **Unity 6000.6.4f1**, open `Assets/Underfoot/Scenes/UnderfootDemo.unity` and press **Play**. The branch includes the saved scene and its generated assets. The preserved course exercise is in `Assets/Scenes/SampleScene.unity`.

[Download the Windows x64 player](Evidence/Underfoot-Windows-x64.zip) · [Watch the walkthrough](Evidence/Underfoot.mp4) · [See the Play Mode results](Evidence/walkthrough.txt)

Extract the whole ZIP before opening `Underfoot.exe`. The game starts in borderless fullscreen. Press Alt+Enter to change window mode.

![The oak’s song returning](Evidence/04-landing-3.png)

## Preserved course exercise

This repository is a Unity project for the formative assessment. The Unity project files (`Assets`, `Packages`, and `ProjectSettings`) are at the repository root.

### Falling blocks in SampleScene

The task is to reconstruct the falling blocks and hinged platform scene demonstrated in Session 5.

- Blocks spawn at regular intervals above the platform at random X/Z positions.
- Blocks start black and turn red when they hit the platform.
- Blocks are destroyed after falling a set distance.

The project includes a platform, scene objects that drop when the scene starts, and scripts for the exercise. Configure the scripts in the Unity Inspector as needed.

![Final Project](final.jpg)

![Starter Project](start.jpg)

Concepts used in this exercise:

- Physics from Session 4
- Object self-colouring from Session 2
- Spawning from Session 5
- Collision detection, covered in the Session 5 slides

## Open in Unity

1. Clone this repository.
2. Open the repository root in Unity `6000.6.4f1` (the version used for this demo).
3. Commit and push your changes to this repository.

## Stretch goal

Make falling objects turn black only when they collide with each other, and red when they collide with the platform.

We'll do a peer review of progress via each other's Git repositories in Session 6.
