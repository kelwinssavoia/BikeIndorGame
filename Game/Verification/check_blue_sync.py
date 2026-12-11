"""Check the native -sincroniaBlue capture against the decoded source recording."""
from pathlib import Path
import subprocess
import sys

import numpy as np
from scipy.signal import correlate

folder = Path(sys.argv[1])
source = (Path(__file__).resolve().parents[1] / "Assets/Trilha/Resources/Neon/Faixas/01-blue-da-ba-dee.mp3")
count_in = 4 * 60 / 125
first_beat = 0.0685

for stars, start in ((0, 0), (0, 38), (0, 127), (1, 0), (1, 38), (6, 38)):
    speed = 1 + stars * .04
    capture = folder / f"mix-{stars}-{start}"
    frequency, first_sample = capture.with_suffix(".txt").read_text().split()
    rate = int(frequency)
    first_sample = float(first_sample)
    mix = np.fromfile(capture.with_suffix(".f32"), np.float32)
    pcm = subprocess.check_output(["ffmpeg", "-loglevel", "error", "-i", str(source),
                                   "-ac", "1", "-ar", str(rate), "-f", "f32le", "-"])
    recording = np.frombuffer(pcm, np.float32)
    for seconds in (2.4, 3.25):
        pos = round(((first_sample + seconds) * speed - count_in + first_beat) * rate)
        length = round(.28 * rate)
        margin = round(.2 * rate)
        target = round(seconds * rate)
        window = mix[target-margin:target+length+margin]
        segment = recording[pos:pos+int(np.ceil(length*speed))+1]
        reference = np.interp(np.arange(length)*speed, np.arange(len(segment)), segment)
        cc = correlate(window, reference, mode="valid", method="fft")
        peak = cc.argmax()
        matched = window[peak:peak+length]
        similarity = cc[peak] / (np.linalg.norm(reference) * np.linalg.norm(matched))
        delay_ms = (peak-margin) * 1000 / rate
        print(f"Blue {speed:.2f}x {pos/rate:.2f} s: {delay_ms:+.1f} ms, correlation {similarity:.3f}")
        if not (abs(delay_ms) <= 10 and similarity > .9):
            raise SystemExit("Recording and note clock out of sync")
