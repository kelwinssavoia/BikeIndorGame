using System;
using System.IO;
using System.Text;
using Trilha;
using UnityEngine;

// Replay packets emitted by the actual .ino during the native firmware checks.
// This exercises the existing game parser without connecting to a real USB port.
public static class SensorFirmwareChecks
{
    static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    public static string Main()
    {
        string trace = Path.GetFullPath(Path.Combine(Application.dataPath,
            "../../Builds/Verification/sensor-firmware-trace.tsv"));
        Require(File.Exists(trace), "Generate the firmware trace with hardware/verification/SensorChecks.cpp first.");
        var stream = new PulseStream();
        int received = 0, edges = 0, slowEdges = 0, fastEdges = 0;
        stream.PedalPulse += _ => edges++;
        foreach (string entry in File.ReadLines(trace))
        {
            int split = entry.IndexOf('\t');
            Require(split > 0, "Malformed firmware checkpoint");
            string checkpoint = entry.Substring(0, split);
            string frame = entry.Substring(split + 1);
            if (checkpoint.EndsWith("-baseline", StringComparison.Ordinal))
            {
                if (checkpoint == "fast-baseline") slowEdges = edges;
                if (checkpoint == "wrap-baseline") fastEdges = edges;
                stream.Reset();
                edges = 0;
            }

            string[] fields = frame.Split(',');
            float now = uint.Parse(fields[1]) * .001f;
            byte[] bytes = Encoding.ASCII.GetBytes(frame + "\n");
            // A USB read may split any field, including the BIKE1 marker.
            stream.Feed(bytes, 3, now);
            byte[] remainder = new byte[bytes.Length - 3];
            Array.Copy(bytes, 3, remainder, 0, remainder.Length);
            stream.Feed(remainder, remainder.Length, now);
            received++;
            Require(stream.Count == uint.Parse(fields[2]), "Game lost pulse counter: " + checkpoint);
            Require(Math.Abs(stream.LastSeen - now) < .001f, "Game rejected firmware heartbeat: " + checkpoint);
            if (fields[4] == "0")
                Require(stream.PerMinute == 0, "Stopped or first passage produced stale RPM: " + checkpoint);
            if (checkpoint == "slow-moving")
                Require(stream.PerMinute > 34 && stream.PerMinute < 40, "Slow measured trace not interpreted near 37 RPM");
            if (checkpoint == "fast-moving")
                Require(stream.PerMinute > 117 && stream.PerMinute < 141, "Fast measured trace not interpreted near 134 RPM");
            if (checkpoint == "slow-resume-second")
                Require(Math.Abs(stream.PerMinute - 60) < .01f, "Pause affected resumed cadence");
            if (checkpoint == "fast-resume-second")
                Require(Math.Abs(stream.PerMinute - 60000000f / 447000) < .01f, "Fast resume affected cadence");
            if (checkpoint == "wrap-second")
                Require(Math.Abs(stream.PerMinute - 120) < .01f, "Device micros rollover affected game cadence");
        }
        Require(slowEdges == 14 && fastEdges == 12 && edges == 3, "Pedal events lost or duplicated across stop/resume");
        return $"PASS: {received} real firmware frames, fragmented USB reads, measured slow/fast cadence, stop/resume and clock rollover.";
    }
}
