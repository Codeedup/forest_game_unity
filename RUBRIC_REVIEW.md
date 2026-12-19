# Underfoot · Unity review

Three reviewers considered access and cultural context, graphics and sound programming, and visual design. Each read the IU000268 Level 5 criteria and examined the Unity work independently before exchanging findings. These bands describe the current evidence for this part of the portfolio. The unit is marked holistically.

| Criterion | Reviewers’ view | Evidence and what would strengthen it |
| --- | --- | --- |
| Enquiry | C · Good | Feedback about wayfinding and music prompted changes to the [opening](Evidence/01-opening-controls.png), [turn cue](Evidence/04-turn.png) and score. A wider range of first-hand responses would help establish how the interaction and story work for others. |
| Knowledge | B · Very good | Scale affects movement, view and sound. The [project explanation](AWAKENING_NOTES.md) relates the mathematics to the experience. Show a comparison of two approaches, such as how much control a linear slider gives at 8 cm compared with the chosen ratio scale. |
| Process | Strong B with a case for A | [Play Mode checks](Evidence/walkthrough.txt) cover changing height, two routes, interrupted spells, stone order, muted play and replay. Add a before-and-after observation of how a new player finds the trail. |
| Communication | B · Very good | Named actions, readable captions, [controls](DEMO_GUIDE.md) and the [short film](Evidence/Underfoot.mp4) explain the journey. All three reviewers noticed the welcoming house can draw people away from the trail during [Pip’s conversation](Evidence/02b-Pip-captions.png). The new turn cue needs an unprompted playtest. |
| Realisation | Strong B with a case for A | The [third landing](Evidence/04-landing-3.png) links light, water and sound to one action. The [hearth](Evidence/06-warm-home.png) and [woodland sign](Evidence/06-ending-large-720p.png) carry the same visual language. Check the saved scene on the lecturer’s target hardware. |

## Learning outcomes

- **LO1 · Process.** In [UnderfootBuilder](Assets/Underfoot/Editor/UnderfootBuilder.cs), multiplying the root’s world-to-local matrix by each piece’s local-to-world matrix keeps the pieces in place when they share a mesh. [Stone selection](Assets/Underfoot/Scripts/UnderfootRiver.cs) uses a horizontal dot product to find the stone the player faces.
- **LO2 · Realisation.** Surface displacement, colour and emission make the river change visible. [Ambience and score](Assets/Underfoot/Scripts/UnderfootSoundscape.cs) make the release audible. [Muted play](Evidence/04j-muted-720p.png) preserves the event through captions and light.
- **LO3 · Process.** The project builds geometry, tests growth clearance and moves stones along scripted arcs. [Pip’s voice](Assets/Underfoot/Scripts/UnderfootGnomeVoice.cs) uses harmonics, changing pitch and a volume envelope to generate audio samples in Unity.
- **LO4 · Enquiry.** Keyboard operation, adjustable text, contrast, reduced movement and [settings](Evidence/01-settings-720p.png) provide several ways to play. The new prompts address reported confusion. Verification confirms the prompts appear. Whether newcomers understand them remains open.
- **LO5 · Enquiry.** Restoring shared water and offering a spare cushion express care. Visitors can help without talking to Pip, yet the ending still defines welcome as joining him indoors. This is the least evidenced outcome. Ask people with different experiences what the invitation meant and record how their interpretations influenced a decision.

## Next playtest

Give a newcomer the controls and no route hints. Observe where they go after meeting Pip, how they recognise the third landing and whether they find the rug. Try a muted run with another player. Ask what changed in the woodland and what the second cushion suggested. Record any help needed and compare the result after one change.

## Unity delivery check

The detailed brief asks for a Unity source ZIP in `project1/code/`, a roughly 300-word `project1/project1.docx` covering the title, relationships and inspirations, and a working walkthrough as `project1/demo1.mp4` (preferably 10–40 seconds). The repository contains the source, written draft and video. The Windows playtest ZIP is separate. Final Moodle packaging and a Mac test remain open.
