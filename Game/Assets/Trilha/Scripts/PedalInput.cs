using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;

namespace Trilha
{
    public sealed class SimPedal
    {
        public float Rhythm { get; private set; }

        public void Scroll(float delta, int sensitivity)
        {
            // In uniform scroll units a wheel notch is one; retain trackpad fractions.
            Rhythm = Mathf.Clamp(Rhythm + delta * sensitivity, 0, 200);
        }
    }

    public sealed class PulseStream
    {
        const uint FastestCycleUs = (uint)(60000000 / Ride.MaxRhythm);
        const int MaxBatch = 16;
        readonly StringBuilder line = new StringBuilder(80);
        bool discard, baseline;
        uint clock, counter;
        uint periodUs, skippedUs;
        int pulsesPerCycle = 1;
        double deviceOrigin;
        public event Action<double> PedalPulse;
        public float LastSeen { get; private set; } = -100;
        public float PerMinute { get; private set; }
        public int Generation { get; private set; }
        public uint Count => counter;
        public double PulseInterval => periodUs / 1000000.0;
        public int PulsesPerCycle
        {
            get => pulsesPerCycle;
            set
            {
                int calibration = Mathf.Clamp(value, 1, 8);
                if (calibration == pulsesPerCycle) return;
                pulsesPerCycle = calibration;
                ClearCadence();
            }
        }

        void ClearCadence()
        {
            periodUs = skippedUs = 0;
            PerMinute = 0;
        }

        public void Reset()
        {
            baseline = discard = false;
            line.Clear();
            LastSeen = -100;
            ClearCadence();
            Generation++;
        }

        public void Feed(byte[] data, int length, float now)
        {
            for (int i = 0; i < length; i++)
            {
                char c = (char)data[i];
                if (c == '\n')
                {
                    if (!discard)
                        Parse(now);
                    discard = false;
                    line.Clear();
                }
                else if (c != '\r' && !discard)
                {
                    if (line.Length >= 79)
                        discard = true;
                    else
                        line.Append(c);
                }
            }
        }

        void Parse(float now)
        {
            var p = line.ToString().Split(',');
            if (p.Length != 5 || p[0] != "BIKE1" || !uint.TryParse(p[1], out var ms) || !uint.TryParse(p[2], out var n) || !uint.TryParse(p[3], out var interval) || (p[4] != "0" && p[4] != "1"))
                return;
            if (baseline && ms == clock)
                return;
            if (baseline && (ms < clock || n < counter))
            {
                baseline = false;
                Generation++;
            }

            bool moving = p[4] == "1";
            if (!baseline || !moving) ClearCadence();
            double reportedAt = ms * .001;
            if (!baseline) deviceOrigin = now - reportedAt;
            else
            {
                deviceOrigin = Math.Min(deviceOrigin, now - reportedAt);
                if (n != counter)
                {
                    // BIKE1 samples every 100 ms. The first passage after a stop
                    // is a real contact, but has no period yet.
                    double last = deviceOrigin + reportedAt - Math.Min(.05, (ms - clock) * .0005);
                    if (moving) Measure(n - counter, interval, last);
                    else if (n - counter <= MaxBatch) PedalPulse?.Invoke(last);
                }
            }

            // Even rejected contacts advance the device counter and heartbeat.
            baseline = true;
            clock = ms;
            counter = n;
            LastSeen = now;
        }

        void Measure(uint added, uint interval, double last)
        {
            if (interval == 0 || interval > 8000000) return;
            uint minimumUs = FastestCycleUs / (uint)pulsesPerCycle;
            if (added > 1 && interval < minimumUs)
            {
                // BIKE1 only reports the last interval. A turn and its echo in
                // one packet give us one contact but no usable speed sample.
                skippedUs = interval;
                if (added <= MaxBatch) PedalPulse?.Invoke(last - interval * .0000005);
                return;
            }
            if (added == 1)
            {
                // If the rate more than doubles, wait for a second plausible
                // fast interval before counting both contacts as a sprint.
                if (skippedUs >= minimumUs && interval >= minimumUs && interval * 2 < periodUs)
                    added = 2;
                else
                {
                    // Older boards time the next contact from the echo. Add the
                    // rejected time back so a split turn measures a full turn.
                    interval += skippedUs;
                    if (interval < minimumUs || interval * 2 < periodUs)
                    {
                        skippedUs = interval;
                        return;
                    }
                }
            }

            skippedUs = 0;
            periodUs = interval;
            float sample = 60000000f / periodUs;
            PerMinute = PerMinute == 0 ? sample : Mathf.Lerp(PerMinute, sample, .65f);
            if (PedalPulse != null && added <= MaxBatch)
                for (int i = (int)added - 1; i >= 0; i--)
                    PedalPulse(last - i * PulseInterval);
        }
    }

    public sealed class UsbPedal : IDisposable
    {
        [DllImport("BikeSerial")]
        static extern int bike_open(string path);
        [DllImport("BikeSerial")]
        static extern int bike_read(int fd, [Out] byte[] data, int length);
        [DllImport("BikeSerial")]
        static extern void bike_close(int fd);
        readonly byte[] buffer = new byte[1024];
        readonly string preferredPort;
        public UsbPedal(string port = null)
        {
            var args = Environment.GetCommandLineArgs();
            int pos = Array.IndexOf(args, "-bike-port");
            preferredPort = port ?? (pos >= 0 && pos + 1 < args.Length ? args[pos + 1] : null);
        }

        public readonly PulseStream Stream = new PulseStream();
        public string Port { get; private set; }
        public bool Connected { get; private set; }

        int fd = -1, attempt;
        float pollAt, opened;
        public void Poll(float now)
        {
            if (now < pollAt)
                return;
            pollAt = now + .05f;
#if UNITY_STANDALONE_OSX || UNITY_EDITOR_OSX
            if (fd < 0)
            {
                pollAt = now + .5f;
                var candidates = preferredPort != null ? new[]
                {
                    preferredPort
                }

                : Directory.GetFiles("/dev", "cu.*").Where(p => p.Contains("usb", StringComparison.OrdinalIgnoreCase) || p.Contains("wch", StringComparison.OrdinalIgnoreCase) || p.Contains("SLAB", StringComparison.OrdinalIgnoreCase)).OrderBy(p => p).ToArray();
                if (candidates.Length == 0)
                    return;
                Port = candidates[attempt++ % candidates.Length];
                fd = bike_open(Port);
                opened = now;
                return;
            }

            if (Connected && now - Stream.LastSeen > 1.2f)
            {
                Dispose();
                return;
            }

            int size = bike_read(fd, buffer, buffer.Length);
            bool previouslyConnected = Connected;
            if (size > 0)
                Stream.Feed(buffer, size, now);
            Connected = now - Stream.LastSeen <= 1.2f;
            if (size < 0 || (!Connected && (previouslyConnected || now - opened > 3)))
                Dispose();
#endif
        }

        public void Dispose()
        {
            if (fd >= 0)
                bike_close(fd);
            fd = -1;
            Connected = false;
            Port = "";
            Stream.Reset();
        }
    }
}
