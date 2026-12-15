"""Drive the native macOS serial transport and interrupt it during a BREU ride."""
from pathlib import Path
import os
import pty
import subprocess
import time

folder = Path(__file__).resolve().parents[2] / "Builds/Tempestade/qa"
binary = folder / "BreuCheck.app/Contents/MacOS/Trilha Indoor"
master, slave = pty.openpty()
signal = folder / "cortar-sinal.txt"
report = folder / "breu-usb.txt"
started = time.monotonic()
epoch = time.time()
cut = None
with subprocess.Popen([str(binary), "-breu", "-bike-port", os.ttyname(slave),
                       "-screen-width", "1440", "-screen-height", "810", "-screen-fullscreen", "0",
                       "-logFile", str(folder / "usb.log")]) as player:
    try:
        while player.poll() is None:
            elapsed = time.monotonic() - started
            if elapsed > 65:
                raise TimeoutError("Verifique usb.log")
            if cut is None and signal.exists() and signal.stat().st_mtime >= epoch:
                cut = elapsed
            if cut is None or elapsed - cut > 3:
                pulse = int(elapsed * 65 / 60)
                os.write(master, f"BIKE1,{int(elapsed * 1000)},{pulse},923077,1\n".encode())
            time.sleep(.1)
    finally:
        if player.poll() is None:
            player.terminate()
        os.close(slave)
        os.close(master)
if player.returncode or not report.exists() or report.stat().st_mtime < epoch:
    raise RuntimeError("Verifique usb.log")
print(report.read_text())
