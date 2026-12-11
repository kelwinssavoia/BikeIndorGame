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
        readonly StringBuilder line = new StringBuilder(80);
        bool discard, baseline;
        uint clock, counter;
        double deviceOrigin;
        public event Action<double> PedalPulse;
        public float LastSeen { get; private set; } = -100;
        public float PerMinute { get; private set; }
        public int Generation { get; private set; }
        public uint Count => counter;
        public double PulseInterval { get; private set; }

        public void Reset()
        {
            baseline = discard = false;
            line.Clear();
            LastSeen = -100;
            PerMinute = 0;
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

            // BIKE1 samples the counter every 100 ms. Reconstruct each new contact,
            // including the very first turn (its period is still zero).
            double reportedAt=ms*.001;
            if(!baseline) deviceOrigin=now-reportedAt;
            else
            {
                deviceOrigin=Math.Min(deviceOrigin,now-reportedAt);
                uint added=n-counter;
                if(PedalPulse!=null && added>0 && added<=16)
                {
                    double last=deviceOrigin+reportedAt-Math.Min(.05,(ms-clock)*.0005);
                    double spacing=interval*.000001;
                    for(int i=(int)added-1;i>=0;i--)
                        PedalPulse(last-i*spacing);
                }
            }

            if (!baseline || p[4] == "0")
                PerMinute = 0;
            else if (n != counter)
                {
                PulseInterval = interval / 1000000.0;
                float sample = interval >= 25000 && interval <= 8000000 ? 60000000f / interval : 0;
                PerMinute = sample == 0 || PerMinute == 0 ? sample : Mathf.Lerp(PerMinute, sample, .65f);
            }
            baseline = true;
            clock = ms;
            counter = n;
            LastSeen = now;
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
