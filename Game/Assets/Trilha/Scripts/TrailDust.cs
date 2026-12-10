using UnityEngine;
using UnityEngine.Rendering;

namespace Trilha
{
    // Absolute trail coordinates keep drifting dust behind the wheel when the scene is rebased.
    public sealed class TrailDust
    {
        readonly ParticleSystem cloud;
        readonly ParticleSystem.Particle[] live = new ParticleSystem.Particle[80];
        Course course;
        float previousDistance, remainder;
        bool airborne;
        int sequence;
        public TrailDust(Transform parent)
        {
            var holder = new GameObject("Poeira da roda");
            holder.transform.SetParent(parent, false);
            cloud = holder.AddComponent<ParticleSystem>();
            cloud.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = cloud.main;
            main.loop = true;
            main.playOnAwake = false;
            main.maxParticles = live.Length;
            main.startLifetime = .8f;
            main.startSpeed = 0;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            var emission = cloud.emission;
            emission.enabled = false;
            var size = cloud.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0, .27f), new Keyframe(1, 1)));
            var opacity = cloud.colorOverLifetime;
            opacity.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(.85f, .14f), new GradientAlphaKey(0, 1) });
            opacity.color = new ParticleSystem.MinMaxGradient(gradient);
            var renderer = holder.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = new Material(Resources.Load<Shader>("TrailDustBillboard"));
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            cloud.Play();
        }

        public void Draw(Ride ride, bool playing, float dt, float rain)
        {
            float d = ride.Distance;
            if (course != ride.Course)
            {
                course = ride.Course;
                cloud.Clear();
                previousDistance = d;
                remainder = 0;
                airborne = false;
            }

            if (!playing || ride.State != Stage.Riding)
            {
                if (!cloud.isPaused)
                    cloud.Pause();
                return;
            }

            if (cloud.isPaused)
                cloud.Play();
            float travel = d - previousDistance;
            previousDistance = d;
            int count = cloud.GetParticles(live);
            for (int i = 0; i < count; i++)
                live[i].position -= Vector3.forward * travel;
            cloud.SetParticles(live, count);
            if (!ride.Airborne && rain < .4f)
            {
                remainder += travel + (airborne ? 1.8f : 0);
                while (remainder > .43f)
                {
                    remainder -= .43f;
                    float phase = sequence++ * 2.39996f;
                    Vector3 pos = course.Point(d - .76f, ride.Side + .11f * Mathf.Sin(phase), ride.DeckHeight + .085f) - Vector3.forward * d;
                    var mote = new ParticleSystem.EmitParams
                    {
                        position = pos,
                        velocity = new Vector3(Mathf.Sin(phase) * .29f, .32f + .14f * Mathf.Cos(phase), -.28f),
                        startSize = .32f + .14f * Mathf.Cos(phase),
                        startLifetime = .65f + .15f * Mathf.Sin(phase),
                        rotation = phase * 10
                    };
                    cloud.Emit(mote, 1);
                }
            }

            airborne = ride.Airborne;
        }
    }
}
