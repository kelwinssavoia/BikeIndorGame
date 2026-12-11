"""Simulate a BIKE1 sensor, including a signal loss during the first lap."""
from pathlib import Path
import os
import pty
import subprocess
import time

folder = Path(__file__).resolve().parents[2] / "Builds/Verification"
binary = folder / "TrailCheck.app/Contents/MacOS/Trilha Indoor"
master, slave = pty.openpty()
report = folder / "farol-usb.txt"
start = time.monotonic()
wall_time = time.time()
with subprocess.Popen([str(binary), "-costaDoFarol", "-bike-port", os.ttyname(slave),
                       "-screen-width", "1440", "-screen-height", "810", "-screen-fullscreen", "0",
                       "-logFile", str(folder / "farol-usb.log")]) as player:
    try:
        while player.poll() is None:
            elapsed = time.monotonic() - start
            if elapsed > 150:
                raise TimeoutError("Verifique farol-usb.log")
            if not 26 < elapsed < 29:
                pulse = int(elapsed * 65 / 60)
                os.write(master, f"BIKE1,{int(elapsed * 1000)},{pulse},923077,1\n".encode())
            time.sleep(.1)
    finally:
        if player.poll() is None:
            player.terminate()
        os.close(slave)
        os.close(master)
if player.returncode or not report.exists() or report.stat().st_mtime < wall_time:
    raise RuntimeError("Verifique farol-usb.log")
print(report.read_text())
