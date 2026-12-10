"""Virtual ESP32 for the macOS USB transport acceptance check."""
import os
import pty
import time

master, slave = pty.openpty()
print(os.ttyname(slave), flush=True)
start = time.monotonic()
while (elapsed := time.monotonic() - start) < 7:
    if elapsed < 2.5 or elapsed > 4.5:
        uptime = elapsed if elapsed < 2.5 else elapsed - 4.5
        moving = elapsed < 1.8 or elapsed > 4.5
        count = int(min(uptime, 1.8) * 2) if elapsed < 2.5 else int(uptime * 2)
        line = f'BIKE1,{int(uptime * 1000)},{count},500000,{int(moving)}\n'.encode()
        os.write(master, line[:8])
        time.sleep(.005)
        os.write(master, line[8:])
    time.sleep(.095)
