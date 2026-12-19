# Original Underfoot audio

- `Underfoot_Meadow_Waltz.wav`: Archived 22.86-second 6/8 sketch, omitted from the playable scene and video, with a breathy flute, soft plucked strings and a restrained bass accompaniment.
- `Underfoot_Forest_Air.wav`: 48-second stereo woodland bed of filtered wind and leaf rustle, sparse original bird calls, faint insects and three soft synthesised evening crickets for the dusk mood.

Both are original procedural compositions / sound designs made for this project, not field recordings or samples from an existing soundtrack. There are no third-party audio attribution requirements. The broad mood is a gentle, cosy countryside; no melody from the atmosphere references is used.

The deterministic source is `Tools/generate_underfoot_audio.py` at the repository root. Run it with Python and NumPy to regenerate the supplied 44.1 kHz, 16-bit stereo WAV files. Notes, tails and ambience are arranged across a circular buffer for continuous loops. Unity imports the clips as Vorbis and the soundscape component handles comfortable playback levels and fades.

## Size and river feedback

- `Underfoot_Shrink.wav`: 0.60-second soft descending glass/wood tone with filtered leaf rustle.
- `Underfoot_Grow.wav`: 0.68-second warmer ascending pluck and gentle upper note.
- `Underfoot_Spring.wav`: 6-second quiet stereo stream with synthesized droplets, mixed at a trickle behind the runestones and brought forward as the river returns.

These are original procedural designs, with no imported samples or voice recordings. Run `python Tools/generate_underfoot_feedback.py` (NumPy) to regenerate only these three clips, leaving the original music and forest ambience untouched. Playback level, mute and reset are handled by `UnderfootSoundscape.cs`. No speech output or microphone recognition is included; Pip always uses captions.

## The oak’s song

These six assets were composed and synthesised for Underfoot. No external recordings, sample packs, licensed melodies or source downloads were used. Run `python -B Tools/generate_oak_song.py` with NumPy from the project root to regenerate the 44.1 kHz, 16-bit stereo masters.

| Asset | Role |
| --- | --- |
| `Underfoot_Lift.wav` | A rising glass figure for the 1.65-second lift |
| `Underfoot_Chime.wav` | A short landing response at each cradle |
| `Underfoot_FirstLight.wav` | Glass notes over an open fifth after the first landing |
| `Underfoot_SecondLight.wav` | A higher answer with bowed strings and a dominant chord after the second |
| `Underfoot_Awakening.wav` | A five-second fanfare of bass drum, strings, choir and glass harmonising with the opening bars of the tune |
| `Underfoot_Oak.wav` | A 16-bar G major loop in 6/8, with harp, flute and vowel-like synthesis, fading in from the forest ambience on the final landing |

`UnderfootGnomeVoice.cs` also synthesises short nonverbal sounds from Pip’s captions. Voice, lift and landing chimes share the effects level. The song and three musical answers use the music level, and the stream shares the ambience level with the forest. Master mute applies to all three.
