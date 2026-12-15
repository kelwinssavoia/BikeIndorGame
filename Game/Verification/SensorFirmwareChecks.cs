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

    // A BIKE1 board already in use can count a second contact and measure the
    // next period from it. Replay both ways a 100 ms report can group the edges.
    static void DoubleContacts()
    {
        var stream = new PulseStream();
        int edges = 0;
        stream.PedalPulse += _ => edges++;
        void Packet(int ms, int count, int period)
        {
            byte[] bytes = Encoding.ASCII.GetBytes($"BIKE1,{ms},{count},{period},{(period == 0 ? 0 : 1)}\n");
            stream.Feed(bytes, bytes.Length, ms * .001f);
        }

        Packet(100, 0, 0);
        Packet(1050, 1, 0);
        Packet(2050, 2, 1000000);
        Packet(2150, 3, 80000);
        Require(stream.PerMinute == 60 && stream.PulseInterval == 1 && edges == 2,
            $"80 ms echo changed 60 RPM to {stream.PerMinute} or added a turn ({edges})");
        Packet(2250, 3, 80000);
        Require(stream.Count == 3 && stream.LastSeen == 2.25f, "Rejected pulse lost USB heartbeat or counter");
        Packet(3050, 4, 920000);
        Require(stream.PerMinute == 60 && edges == 3, "Echo shortened the following turn");

        Packet(4090, 6, 80000);
        Require(stream.PerMinute == 60 && edges == 4, "Batched double contact must count once");
        Packet(5050, 7, 920000);
        Require(stream.PerMinute == 60 && edges == 5, "Batched echo shortened the following turn");
        Packet(5450, 8, 400000);
        Require(stream.PerMinute == 60 && edges == 5, "Isolated acceleration above twice the previous rate");
        Packet(6050, 9, 600000);
        Require(stream.PerMinute == 60 && edges == 6, "Split turn was not recovered");

        Packet(6210, 10, 160000);
        Packet(6370, 11, 160000);
        Require(stream.PerMinute == 60 && edges == 6, "Two echoes created a new turn");
        Packet(7050, 12, 680000);
        Require(stream.PerMinute == 60 && edges == 7, "Multiple echoes shortened the turn");

        Packet(7150, 13, 80000);
        Packet(8750, 13, 0);
        Packet(9050, 14, 0);
        Packet(9150, 15, 80000);
        Require(stream.PerMinute == 0 && stream.PulseInterval == 0 && edges == 8, "Echo at restart");
        Packet(9350, 16, 220000);
        Require(stream.PerMinute == 200 && edges == 9, "Lost a real turn at the game limit");

        Packet(100, 0, 0);
        Packet(1100, 1, 1000000);
        Packet(1547, 2, 447000);
        Packet(1987, 3, 440000);
        Require(stream.PerMinute > 100 && edges == 12, "Sustained acceleration mistaken for echoes");

        stream.PulsesPerCycle = 2;
        Packet(2200, 4, 213000);
        Require(Math.Abs(stream.PerMinute / 2 - 140.845f) < .01f, "Two pulses per cycle at high cadence");
        Packet(2250, 5, 50000);
        Packet(2413, 6, 163000);
        Require(stream.PulseInterval == .213 && edges == 14, "Echo with two pulses per cycle");

        stream.PulsesPerCycle = 8;
        Packet(2513, 8, 37500);
        Require(stream.PerMinute / 8 == 200 && edges == 16, "Fast valid batch at eight pulses per cycle");
    }

    public static string Main()
    {
        DoubleContacts();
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
        return $"PASS: {received} real firmware frames, double contacts, fragmented USB reads, measured slow/fast cadence, stop/resume and clock rollover.";
    }
}
