"""Render the original Circuito Neon synthwave score. Requires NumPy and FFmpeg."""
from pathlib import Path
import subprocess
import numpy as np

dest = Path(__file__).resolve().parents[2] / "Game/Assets/Trilha/Resources/Neon"
rate = 32000
rng = np.random.default_rng(110)
tau = 2 * np.pi

def section(bpm, level, beats=32, count_in=False):
    beat = 60 / bpm
    track = np.zeros((round(beats * beat * rate), 2))
    def add(at, duration, voice, pan=0):
        start = round(at * beat * rate)
        length = min(round(duration * beat * rate), len(track)-start)
        if length <= 0:
            return
        t = np.arange(length) / rate
        release = np.minimum(1, (length - np.arange(length)) / (.007 * rate))
        pcm = voice(t) * release
        track[start:start+length] += pcm[:, None] * np.array([1-pan, 1+pan])
    def note(midi):
        return 440 * 2 ** ((midi-69) / 12)
    for i in range(beats):
        add(i, .82, lambda t: .66*np.exp(-t*13)*np.sin(tau*(47*t + 1.9*(1-np.exp(-t*38)))))
        if count_in:
            add(i, .22, lambda t: .30*np.exp(-t*48)*np.sin(tau*t*(1200 if i==3 else 800)))
            continue
        root = [45, 41, 48, 43][i//8 % 4]
        minor = root == 45
        if i%2:
            add(i, .6, lambda t: .27*np.exp(-t*23)*rng.uniform(-1,1,len(t)) + .13*np.sin(tau*184*t)*np.exp(-t*28))
        for off in [0,.5]:
            add(i+off,.23,lambda t: .14*np.exp(-t*63)*np.diff(rng.uniform(-1,1,len(t)+1)), .25 if off else -.18)
        for off, key in [(0,root-12),(.75,root if i%2==0 else root-5)]:
            f=note(key)
            add(i+off,.53,lambda t: .33*np.minimum(1,t*80)*np.exp(-t*6)*(np.sin(tau*f*t)+.30*np.sin(2*tau*f*t)))
        if i%4 == 0:
            for interval,pan in [(0,-.28),(3 if minor else 4,.22),(7,-.10),(14,.36)]:
                f=note(root+12+interval)
                add(i,3.8,lambda t: .058*np.minimum(1,t*6)*np.exp(-t*.95)*(np.sin(tau*f*t)+.5*np.sin(tau*f*1.003*t)+.22*np.sin(2*tau*f*t)),pan)
        for sub in range(2 if level>1 else 1):
            key = [12,19,15 if minor else 16,22,19,24,22,19][(i+sub*3+level//2)%8]
            f=note(root+key)
            add(i+.25+sub*.5,.68,lambda t: .105*np.minimum(1,t*160)*np.exp(-t*9)*(np.sin(tau*f*t)+.45*np.sin(2*tau*f*t)),.34 if i%2 else -.34)
    return track

def encode(name, track):
    pcm = (np.tanh(track*1.1)*30000).astype("<i2")
    subprocess.run(["ffmpeg","-loglevel","error","-y","-f","s16le","-ar",str(rate),"-ac","2","-i","pipe:0","-c:a","libvorbis","-q:a","6",str(dest/f"{name}.ogg")],input=pcm.tobytes(),check=True)

if __name__ == "__main__":
    encode("Boulevard", np.concatenate([section(110,0,4,True)] + [section(110+10*i,i) for i in range(5)]))
    encode("BoulevardLoop", section(160,5))
