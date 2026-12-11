"""Compare five native studio seeks against the original Blue recording."""
from pathlib import Path
import subprocess
import sys

import numpy as np
from scipy.signal import correlate

folder = Path(sys.argv[1])
source = Path(__file__).resolve().parents[1] / "Assets/Trilha/Resources/Neon/Faixas/01-blue-da-ba-dee.mp3"
references = {}

for percent, position in ((100, 1000), (100, 38000), (50, 90000), (75, 25000), (100, 123000)):
    name = f"studio-{percent}-{position}"
    rate, first_block = (folder / (name + ".txt")).read_text().split()
    rate = int(rate)
    source_rate = round(rate * 100 / percent)
    if source_rate not in references:
        raw = subprocess.check_output(["ffmpeg", "-v", "error", "-i", str(source), "-ac", "1",
                                       "-ar", str(source_rate), "-f", "f32le", "-"])
        references[source_rate] = np.frombuffer(raw, dtype="<f4")
    mix = np.fromfile(folder / (name + ".f32"), dtype="<f4")
    center = round(float(first_block) * rate)
    margin = round(.35 * rate)
    window = references[source_rate][center - margin:center + margin + len(mix)]
    scores = correlate(window, mix, mode="valid", method="fft")
    peak = int(np.argmax(scores))
    matched = window[peak:peak + len(mix)]
    norm = np.linalg.norm(mix) * np.linalg.norm(matched)
    correlation = scores[peak] / max(norm, 1e-9)
    error_ms = (peak - margin) * 1000 / rate
    print(f"{position / 1000:g} s, {percent}% · {error_ms:+.2f} ms · correlação {correlation:.4f}")
    if correlation < .90 or abs(error_ms) > 10:
        raise SystemExit("O cursor do estúdio divergiu do áudio reproduzido.")
