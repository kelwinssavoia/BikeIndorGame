using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using Trilha;
using UnityEngine;

public static class UsbCheck
{
    public static string Main()
    {
        string script = Path.GetFullPath(Path.Combine(Application.dataPath, "../Verification/usb_peer.py"));
        using var peer = Process.Start(new ProcessStartInfo("/usr/bin/python3", "\"" + script + "\"")
        {
            UseShellExecute = false,
            RedirectStandardOutput = true
        });
        using var usb = new UsbPedal(peer.StandardOutput.ReadLine());
        bool moving = false, stopped = false, disconnected = false, reconnected = false;
        var watch = Stopwatch.StartNew();
        while (watch.Elapsed.TotalSeconds < 7)
        {
            float t = (float)watch.Elapsed.TotalSeconds;
            usb.Poll(t);
            if (usb.Connected && usb.Stream.PerMinute == 120)
            {
                moving = true;
                if (disconnected) reconnected = true;
            }
            if (moving && usb.Connected && usb.Stream.PerMinute == 0) stopped = true;
            if (stopped && !usb.Connected && usb.Stream.PerMinute == 0) disconnected = true;
            Thread.Sleep(20);
        }
        if (!moving || !stopped || !disconnected || !reconnected)
            throw new Exception($"USB PTY failed: {moving}, {stopped}, {disconnected}, {reconnected}");
        return "PASS: macOS dylib, fragmented packets, 120 cycles/min, stopped heartbeat, disconnect and fresh reconnect.";
    }
}
