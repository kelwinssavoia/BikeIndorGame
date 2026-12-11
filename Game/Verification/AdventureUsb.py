"""Run the adventure test player with a steady 65 RPM BIKE1 stream."""
from pathlib import Path
import os
import pty
import subprocess
import time

folder = Path(__file__).resolve().parents[2] / "Builds/Verification"
binary = folder / "TrailCheck.app/Contents/MacOS/Trilha Indoor"
master, slave = pty.openpty()
report = folder / "rota-usb.txt"
start = time.monotonic()
wall_time = time.time()
with subprocess.Popen([str(binary), "-rotaBruta", "-bike-port", os.ttyname(slave),
                       "-screen-width", "1440", "-screen-height", "810", "-screen-fullscreen", "0",
                       "-logFile", str(folder / "rota-usb.log")]) as player:
    try:
        while player.poll() is None:
            elapsed = time.monotonic() - start
            if elapsed > 105:
                raise TimeoutError("Verifique rota-usb.log")
            pulse = int(elapsed * 65 / 60)
            os.write(master, f"BIKE1,{int(elapsed * 1000)},{pulse},923077,1\n".encode())
            time.sleep(.1)
    finally:
        if player.poll() is None:
            player.terminate()
        os.close(slave)
        os.close(master)
if player.returncode or not report.exists() or report.stat().st_mtime < wall_time:
    raise RuntimeError("Verifique rota-usb.log")
print(report.read_text())
