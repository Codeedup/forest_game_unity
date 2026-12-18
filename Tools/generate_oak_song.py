"""Regenerate the original awakening score and stone cues with Python + NumPy.

Run python Tools/generate_oak_song.py from the project root. No recorded samples.
"""
import numpy as np
from generate_underfoot_audio import RATE, hz, note, place, room, filtered_noise, save

TAU = np.pi * 2


def glass(pitch):
    # Tapped, slightly inharmonic glass. The high partials fade first.
    t = np.arange(round(2.1 * RATE)) / RATE
    phase = TAU * hz(pitch) * t
    ring = (np.sin(phase) * np.exp(-3.6 * t)
            + .31 * np.sin(phase * 2.003) * np.exp(-6 * t)
            + .13 * np.sin(phase * 3.97) * np.exp(-10 * t)
            + .082 * np.sin(phase * 6.1) * np.exp(-23 * t))
    return ring * (1 - np.exp(-220 * t)) * np.minimum(1, (2.1 - t) * 5)


def choir(pitch, length):
    # A gentle open vowel below the flute, with independently breathing voices.
    t = np.arange(round((length + .35) * RATE)) / RATE
    bend = .0019 * np.sin(TAU * t * (4 + pitch % 5 * .18))
    phase = TAU * hz(pitch) * np.cumsum(1 + bend) / RATE
    vowel = np.sin(phase) + .21 * np.sin(2 * phase) + .125 * np.sin(3 * phase + .35)
    envelope = np.sin(np.pi * t / (length + .35)) ** 1.25
    return vowel * envelope


def oak():
    # 16 bars in G major. Match the Meadow Waltz pulse, 84 dotted quarters per minute.
    eighth = 60 / 84 / 3
    bar = 6 * eighth
    # Each row gives a bass, harp voicing and flute events (onset, MIDI note, length).
    score = [
        (43, (55, 59, 62), [(0, 74, 2), (2, 71, 1), (3, 79, 3)]),
        (48, (55, 60, 64), [(0, 76, 3), (3, 74, 2)]),
        (40, (55, 59, 64), [(0, 71, 2), (2, 74, 1), (3, 76, 2)]),
        (42, (57, 62, 66), [(0, 69, 4)]),
        (47, (55, 59, 62), [(0, 74, 2), (2, 71, 1), (3, 69, 1), (4, 67, 2)]),
        (48, (55, 60, 64), [(0, 64, 2), (2, 67, 1), (3, 72, 2)]),
        (45, (55, 60, 64), [(0, 71, 1), (1, 69, 2), (3, 67, 1), (4, 64, 1)]),
        (38, (54, 57, 62), [(0, 66, 2), (2, 69, 3)]),
        (43, (55, 59, 62), [(0, 67, 1), (1, 71, 1), (2, 74, 1), (3, 79, 3)]),
        (45, (57, 60, 64), [(0, 76, 2), (2, 72, 1), (3, 76, 2)]),
        (47, (57, 62, 66), [(0, 78, 2), (2, 74, 1), (3, 71, 2)]),
        (40, (55, 59, 64), [(0, 76, 2), (2, 74, 2), (4, 71, 1)]),
        (48, (55, 60, 64), [(0, 72, 2), (2, 76, 1), (3, 79, 3)]),
        (47, (55, 59, 62), [(0, 74, 2), (2, 71, 3)]),
        (38, (54, 57, 60), [(0, 69, 2), (2, 72, 1), (3, 66, 2)]),
        (43, (55, 59, 62), [(0, 67, 4)]),
    ]
    mix = np.zeros((round(bar * len(score) * RATE), 2))
    for i, (bass, chord, melody) in enumerate(score):
        at = i * bar
        place(mix, note(bass, bar * .8, 'bass'), at, .20, -.06)
        for k, degree in enumerate((0, 2, 1, 2, 0, 1)):
            if i in (3, 7, 15) and k in (2, 4, 5):
                continue
            place(mix, note(chord[degree], .34, 'string'), at + k * eighth + .009 * (k % 2),
                  .10 if k % 3 == 0 else .072, -.42 if k % 2 else .36)
        for k, pitch in enumerate(chord):
            place(mix, choir(pitch, bar), at - .14 + k * .02,
                  .047 if i < 8 else .065, (k - 1) * .52)
        for step, pitch, length in melody:
            place(mix, note(pitch, length * eighth * .82, 'flute'), at + step * eighth + .028,
                  .122 if length >= 2 else .092, .10)
        if i in (0, 8, 12):
            # The lifting spell becomes the first ascending figure of the song.
            for k, pitch in enumerate((*chord, chord[0] + 12)):
                place(mix, glass(pitch + 12), at + k * eighth, .099, -.5 + k * .3)
        elif i % 2 == 1:
            for k, pitch in enumerate(reversed(chord)):
                place(mix, glass(pitch + 12), at + (3 + k) * eighth, .074 - .009 * k, .42 - k * .40)
    # Circular delays wrap all choir, pluck and chime tails through the loop point.
    save("Underfoot_Oak.wav", room(mix), .64)


def finish_cue(name, mix, peak):
    # Unlike the score, a one-shot has a true beginning and end. Reflections never wrap.
    dry = mix.copy()
    for seconds, gain in ((.063, .115), (.159, .072), (.237, .045)):
        delay = round(seconds * RATE)
        mix[delay:] += dry[:-delay, ::-1] * gain
    fade = round(.105 * RATE)
    mix[-fade:] *= np.linspace(1, 0, fade)[:, None] ** 2
    save(name, mix, peak)


def strike(mix, when, pitch, gain, pan):
    count = len(mix) - round(when * RATE)
    place(mix, glass(pitch)[:count], when, gain, pan)


def lift():
    duration = 1.65
    mix = np.zeros((round(RATE * duration), 2))
    t = np.arange(len(mix)) / RATE
    arc = np.sin(np.pi * t / duration)
    phase = TAU * np.cumsum(hz(43) * 2 ** (arc * 7 / 12)) / RATE
    weight = (np.sin(phase) + .47 * np.sin(phase * 2)) * arc * .104
    place(mix, weight, 0)
    for channel in range(2):
        mix[:, channel] += filtered_noise(len(t), 580, 3900, .77) * arc ** 1.5 * .024
    for i, (at, pitch) in enumerate(((0, 67), (.19, 71), (.39, 74), (.67, 79), (1.03, 74), (1.32, 71))):
        strike(mix, at, pitch, .245 - i * .019, .34 * np.sin(i * 1.6))
    finish_cue("Underfoot_Lift.wav", mix, .53)


def chime():
    mix = np.zeros((round(RATE * .94), 2))
    # A round wooden footfall and a pair of glass notes mark a safe landing.
    t = np.arange(len(mix)) / RATE
    wood = np.sin(TAU * (hz(43) * t + 1.15 * (1 - np.exp(-38 * t))))
    place(mix, wood * np.minimum(t / .006, 1) * np.exp(-15 * t), 0, .29)
    strike(mix, .017, 67, .225, -.18)
    strike(mix, .082, 74, .174, .23)
    finish_cue("Underfoot_Chime.wav", mix, .55)


if __name__ == "__main__":
    oak()
    lift()
    chime()
