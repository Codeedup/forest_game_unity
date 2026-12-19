"""Offline mix & encode. Run python -B Tools/render_walkthrough.py from the repository."""
import argparse
from collections import defaultdict
import json
from pathlib import Path
import re
import subprocess as sp
import wave
import numpy as np

OUT = Path(__file__).resolve().parents[1] / 'Logs/FilmMix'
OUT.mkdir(parents=True, exist_ok=True)
AUDIO = OUT.parents[1] / 'Assets/Underfoot/Audio'
SOURCE = OUT.parent / 'Underfoot/Film'
FPS, RATE = 20, 44100
SAMPLES = RATE // FPS


def read_frames(src):
    files = sorted(int(f.stem) for f in src.glob("*.jpg") if re.fullmatch(r"\d{5}", f.stem))
    if not files or files[0] != 0:
        raise RuntimeError(f"No 00000.jpg at {src}")
    for i, frame in enumerate(files):
        if i != frame:
            raise RuntimeError(f"Missing {i:05}.jpg, refusing silent frame drop")
    cues = defaultdict(list)
    for line in (src / "cues.txt").read_text(encoding='utf-8-sig').splitlines():
        if not line.strip():
            continue
        number, label = line.split()
        frame = int(number)
        if not 0 <= frame <= len(files):
            raise ValueError(f"Cue outside render: {frame} {label}")
        cues[label.lower()].append(frame)
    print(f'{len(files)} frames, {len(files)/FPS:.2f} s at {FPS} fps. Cues {dict(cues)}')
    for label in ("shrink", "hall", "lift", "land", "song", "home"):
        if not cues[label]:
            print(f'WARNING no {label} cue')
    return len(files), cues


def wav(stem):
    with wave.open(str(AUDIO / f"Underfoot_{stem}.wav"), "rb") as w:
        if (w.getframerate(), w.getsampwidth(), w.getnchannels()) != (RATE,2,2):
            raise ValueError(f"Expected stereo 16-bit 44100 Hz source in {stem}")
        return np.frombuffer(w.readframes(w.getnframes()),'<i2').reshape(-1,2).astype(np.float32)/32768


def smooth(t):
    t = np.clip(t,0,1)
    return t*t*(3-2*t)


def mix(nframes, cues, target):
    size = nframes * SAMPLES
    t = np.arange(size,dtype=np.float32) / RATE
    result = np.zeros((size,2),np.float32)

    def at(label):
        return min(cues[label],default=nframes+10*FPS) / FPS

    def layer(stem,level,first=0):
        clip = wav(stem)
        # Blend the stream's edges only. The music already includes circular tails.
        if stem == 'Spring':
            overlap = int(.035*RATE)
            f = smooth(np.arange(overlap,dtype=np.float32)/overlap)
            clip[-overlap:] = clip[-overlap:] * np.sqrt(1-f[:,None]) + clip[:overlap] * np.sqrt(f[:,None])
            clip = clip[overlap:]
        for start in range(int(first*SAMPLES), size, len(clip)):
            count = min(size-start, len(clip))
            result[start:start+count] += clip[:count] * level[start:start+count,None]

    hall = smooth((t-at("hall")+.44)/.94)
    song = smooth((t-at("song"))/1.38)
    home = smooth((t-at("home")+.42)/1.25)
    # Meadow and canopy recede inside. Oak begins on the final landing.
    layer("Forest_Air", .40 - .245*hall + .065*home)
    layer("Meadow_Waltz", (.326-.247*hall)*np.sqrt(1-song))
    layer("Spring", (.10*hall+.219*smooth((t-at("song"))/2.7)) * (1-home))
    if cues["song"]:
        layer("Oak", .42*np.sqrt(song), min(cues["song"]))
    for marker,stem,gain in (("shrink","Shrink",.215), ("lift","Lift",.295), ("land","Chime",.263)):
        clip = wav(stem)
        for i,frame in enumerate(cues[marker]):
            start = frame*SAMPLES
            count = min(size-start,len(clip))
            rise = 1 + .055*min(i,2) if marker != "shrink" else 1
            result[start:start+count] += clip[:count] * (gain*rise)
    for frame, (stem, gain) in zip(cues["land"], (("FirstLight", .32), ("SecondLight", .38), ("Awakening", .46)), strict=True):
        start = frame * SAMPLES
        clip = wav(stem)[:size-start]
        result[start:start+len(clip)] += clip * gain
    result *= (smooth(t/.25)*smooth((t[-1]-t)/.86))[:,None]
    # One gain for the entire film preserves the quiet river and climactic dynamics.
    rms = float(np.sqrt(np.mean(result**2)))
    peak = float(np.max(np.abs(result)))
    if rms <= 0: raise ValueError("Empty mix")
    result *= min(.084/rms,.785/peak,1.6)
    pcm = np.rint(result*32767).astype('<i2')
    print(f'Mix RMS {np.sqrt(np.mean(result**2)):.5f}, peak {np.max(np.abs(result)):.5f}, {len(pcm)} samples/channel')
    with wave.open(str(target),'wb') as w:
        w.setnchannels(2)
        w.setsampwidth(2)
        w.setframerate(RATE)
        w.writeframes(pcm.tobytes())


def encode(src, nframes, wavfile, video):
    temp = video.with_suffix('.partial.mp4')
    sp.run(['ffmpeg','-y','-loglevel','error','-framerate',str(FPS),'-start_number','0',
        '-i',str(src / '%05d.jpg'),'-i',str(wavfile),'-map','0:v:0','-map','1:a:0',
        '-vf','scale=in_range=full:out_range=limited:in_color_matrix=bt601:out_color_matrix=bt709,format=yuv420p',
        '-color_primaries','bt709','-color_trc','bt709','-colorspace','bt709',
        '-c:v','libx264','-preset','fast','-crf','19','-threads','4',
        '-c:a','aac','-b:a','192k','-movflags','+faststart',str(temp)], check=True)
    info=json.loads(sp.check_output(['ffprobe','-v','error','-show_entries',
        'stream=codec_name,r_frame_rate,nb_frames,duration,width,height,pix_fmt,channels,sample_rate,bit_rate',
        '-of','json',str(temp)]))['streams']
    v,a=info
    print(v); print(a)
    assert (v['codec_name'],v['width'],v['height'],v['r_frame_rate'],v['pix_fmt']) == ('h264',1280,720,'20/1','yuv420p')
    assert (a['codec_name'],a['channels'],int(a['sample_rate'])) == ('aac',2,RATE)
    assert int(v['nb_frames'])==nframes
    assert abs(float(a['duration'])-nframes/FPS)<.025
    sp.run(['ffmpeg','-loglevel','error','-xerror','-i',str(temp),'-f','null','-'],check=True)
    temp.replace(video)
    print(f'PASS full decode, streams, duration and frame count. {video} ({video.stat().st_size/1048576:.2f} MiB)')


if __name__=='__main__':
    cli=argparse.ArgumentParser(description=__doc__)
    cli.add_argument('--source',type=Path,default=SOURCE)
    cli.add_argument('--name',default='Underfoot',type=str)
    args=cli.parse_args()
    if not re.fullmatch(r'[a-zA-Z0-9_-]+',args.name): cli.error('Choose a simple basename')
    frames, events = read_frames(args.source)
    master = OUT / (args.name+'.wav')
    mix(frames, events, master)
    encode(args.source,frames,master,OUT/(args.name+'.mp4'))
