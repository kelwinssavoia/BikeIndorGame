using UnityEngine;

namespace Trilha
{
    public sealed class TrailWeather
    {
        const float RegionLength = 128;
        struct Sky
        {
            public Color zenith, horizon, ambient, sun;
            public Vector3 light;
            public float rain, night, mist;
            public Sky(int top, int far, int shade, int sunlight, Vector3 direction, float haze, float rain = 0, float night = 0)
            {
                zenith = Geometry.Paint(top);
                horizon = Geometry.Paint(far);
                ambient = Geometry.Paint(shade);
                sun = Geometry.Paint(sunlight);
                light = direction.normalized;
                mist = haze;
                this.rain = rain;
                this.night = night;
            }
        }

        readonly Sky[] skies =
        {
            new Sky(0x65ACEF, 0xCBE2ED, 0x668489, 0xFFF0CB, new Vector3(.55f, .72f, -.42f), .006f),
            new Sky(0x81B6CC, 0xC8D9BC, 0x466965, 0xFFE6AD, new Vector3(.53f, .58f, -.13f), .012f),
            new Sky(0x4D667F, 0xB0C3C8, 0x69818A, 0xB3C7CE, new Vector3(-.46f, .61f, .43f), .024f, 1),
            new Sky(0x797EB6, 0xFFB782, 0x736278, 0xFFB35F, new Vector3(-.23f, .17f, .84f), .010f),
            new Sky(0x0E1939, 0x38486D, 0x263246, 0x6583AE, new Vector3(.35f, .48f, .68f), .014f, 0, 1)
        };
        public static readonly string[] Names =
        {
            "Clareira",
            "Mata fechada",
            "Chuva",
            "Pôr do sol",
            "Noite"
        };
        readonly Light sun;
        readonly ParticleSystem shower;
        readonly AudioSource rainfall;
        float time;
        public float Rain { get; private set; }
        public float Darkness { get; private set; }
        public string Name { get; private set; }
        public bool Lamp { get; private set; }

        public void ToggleLamp() => Lamp = !Lamp;
        public void ResetLamp() => Lamp = false;
        public static bool Woodland(float d, int firstRegion)
        {
            int region = (Mathf.FloorToInt(Mathf.Max(0, d) / RegionLength) + firstRegion) % 5;
            return region == 1 || region == 2;
        }

        public TrailWeather(Transform parent)
        {
            sun = RenderSettings.sun;
            if (sun == null)
                sun = Object.FindAnyObjectByType<Light>();
            if (sun == null)
                sun = new GameObject("Luz do vale").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sun.shadowBias = .035f;
            sun.shadowNormalBias = .18f;
            sun.intensity = 1.1f;
            RenderSettings.sun = sun;
            var obj = new GameObject("Chuva na trilha");
            obj.transform.SetParent(parent, false);
            shower = obj.AddComponent<ParticleSystem>();
            shower.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = shower.main;
            main.loop = true;
            main.startLifetime = .68f;
            main.startSpeed = 0;
            main.startSize = .042f;
            main.maxParticles = 900;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            var velocity = shower.velocityOverLifetime;
            velocity.enabled = true;
            velocity.x = -1.8f;
            velocity.y = -17;
            velocity.z = -2;
            var shape = shower.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(20, 5, 28);
            var emission = shower.emission;
            emission.rateOverTime = 0;
            var renderer = obj.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale = .035f;
            renderer.lengthScale = 1.2f;
            renderer.sharedMaterial = new Material(Resources.Load<Shader>("TrailRain"));
            shower.Play();
            rainfall = parent.gameObject.AddComponent<AudioSource>();
            rainfall.loop = true;
            rainfall.playOnAwake = true;
            const int rate = 22050;
            var samples = new float[rate * 3];
            var random = new System.Random(92);
            float low = 0;
            for (int i = 0; i < samples.Length; i++)
            {
                float white = (float)random.NextDouble() * 2 - 1;
                low = Mathf.Lerp(low, white, .115f);
                samples[i] = (.22f * white + .9f * low) * Mathf.Min(1, i / 240f, (samples.Length - i) / 240f);
            }

            rainfall.clip = AudioClip.Create("Chuva na copa", samples.Length, 1, rate, false);
            rainfall.clip.SetData(samples, 0);
            rainfall.volume = 0;
            rainfall.Play();
        }

        public void Draw(Ride ride, Cyclist cyclist, Camera cam, bool menu, bool muted, float dt)
        {
            float d = menu ? 0 : ride.Distance;
            float region = (ride.Story == null ? d / RegionLength : 0) + ride.Course.FirstRegion;
            int k = Mathf.FloorToInt(region) % 5;
            float blend = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.68f, 1, region - Mathf.Floor(region)));
            var a = skies[k];
            var b = skies[(k + 1) % 5];
            Name = Names[blend < .5f ? k : (k + 1) % 5];
            Rain = Mathf.Lerp(a.rain, b.rain, blend);
            Darkness = Mathf.Lerp(a.night, b.night, blend);
            Vector3 dir = Vector3.Slerp(a.light, b.light, blend).normalized;
            sun.transform.rotation = Quaternion.LookRotation(-dir);
            sun.shadowStrength = Mathf.Lerp(.86f, .4f, Rain);
            Shader.SetGlobalVector("_TrailSun", dir);
            Shader.SetGlobalVector("_TrailSunColor", Color.Lerp(a.sun, b.sun, blend));
            Shader.SetGlobalVector("_TrailAmbient", Color.Lerp(a.ambient, b.ambient, blend));
            Shader.SetGlobalVector("_TrailHorizon", Color.Lerp(a.horizon, b.horizon, blend));
            Shader.SetGlobalVector("_TrailZenith", Color.Lerp(a.zenith, b.zenith, blend));
            Shader.SetGlobalVector("_TrailClimate", new Vector4(Rain, Darkness, Mathf.Lerp(a.mist, b.mist, blend), Lamp && !menu ? 1 : 0));
            Shader.SetGlobalVector("_LampPosition", cyclist.LampPosition);
            Shader.SetGlobalVector("_LampForward", cyclist.LampDirection);
            bool advance = menu || ride.State == Stage.Riding;
            if (advance)
                time += dt;
            Shader.SetGlobalVector("_TrailClock", new Vector4(d, time, 0, 0));
            shower.transform.position = cam.transform.position + Vector3.up * 7 + Vector3.forward * 10;
            var emission = shower.emission;
            emission.rateOverTime = Rain * 1050;
            if (advance && shower.isPaused)
                shower.Play();
            if (!advance && !shower.isPaused)
                shower.Pause();
            rainfall.volume = muted || !advance ? 0 : Rain * .32f;
        }
    }
}
