using System;
using System.Collections.Generic;
using UnityEngine;

namespace Trilha
{
    [Serializable]
    public sealed class BreuSave
    {
        // Each bit represents an arrival, a recovered tape, or a choice already made.
        public int chapter, tapes, choices, endings, journeys, roads, home;
        public bool extraTime, calm, scenic, pending;
        public bool InTransit => current!=null && current.limit>0 && !current.Over;
        public float meters, seconds;
        public float turns;
        public const int TurnGoal=24;
        public bool AtWheel => Complete && pending && turns<TurnGoal;
        public BreuTrip current;
        public int Station => chapter < BreuMap.Count ? chapter : home;
        public bool Complete => chapter >= BreuMap.Count;
        public int TapeCount
        {
            get { int n = 0; for(int k = 0; k < BreuMap.Count; k++) n += (tapes >> k) & 1; return n; }
        }
        public void Dock(BreuTrip trip)
        {
            if (current != trip || !trip.Arrived) return;
            meters += trip.distance;
            seconds += trip.time;
            journeys++;
            roads |= 1 << trip.link;
            if (trip.tape) tapes |= 1 << trip.link;
            if (trip.story) { chapter++; pending=true; }
            home = trip.Destination;
            current = null;
        }
    }

    public enum BreuBiome { Basin, Viaduct, Forest, Mine, Salt, Harbour, City, Ridge, Dam, Return }

    public static class BreuMap
    {
        public const int Count = 10;
        public static readonly string[] Names = { "Caldeira", "Cisternas", "São Bento", "Horto", "Pedreira", "Salinas", "Doca Seca", "Distrito 8", "Pico Norte", "Barragem" };
        public static readonly Vector3[] Sites = {
            new(630, 65, 1600), new(1540, 32, 570), new(3150, 52, 690), new(4730, 100, 400),
            new(5920, 162, 1440), new(5470, 12, 2770), new(6010, 12, 4140), new(4190, 58, 4410),
            new(3020, 181, 3290), new(1400, 82, 3170)
        };
        public static readonly string[] Roads = { "Baixada", "Linha suspensa", "Reserva", "Galerias", "Mar de sal", "Cais", "Avenida", "Serra", "Vertedouro", "Vale" };
        public static readonly int[] From = {0,1,2,3,4,5,6,7,8,9, 1,2,3,5,8};
        public static readonly int[] To   = {1,2,3,4,5,6,7,8,9,0, 9,8,5,7,0};
        public static BreuBiome Zone(int link) => (BreuBiome)(link<Count ? link : link-Count+2);
        public static bool Night(int link) => link==2 || link==3 || link==6 || link==8 || link==11;
        public static int Other(int link, int node) => From[link] == node ? To[link] : From[link];
        public static int[] Exits(int node)
        {
            var result = new List<int>();
            for(int i=0;i<From.Length;i++) if(From[i]==node || To[i]==node) result.Add(i);
            return result.ToArray();
        }
        // The navigation chart and the road mesh sample the same horizontal alignment.
        public static Vector3 Shape(int link, float t, bool detour)
        {
            Vector3 a=Sites[From[link]], b=Sites[To[link]], chord=b-a;
            Vector3 cross=Vector3.Cross(Vector3.up,chord).normalized;
            float bend = (link%2==0?1:-1) * (detour ? -1 : 1);
            float envelope=Mathf.Sin(t*Mathf.PI);
            float lateral = envelope * (detour ? 228 : 67) + Mathf.Sin(t*Mathf.PI*4)*(detour ? 67 : 35)
                          + envelope*13*Mathf.Sin(t*Mathf.PI*9 + link);
            return a + chord*t + cross*(lateral*bend) + Vector3.up*envelope*
                   ((link%3-1)*18 + 4.6f*Mathf.Sin(17*t+link) + 1.5f*Mathf.Cos(38*t));
        }
    }

    public sealed class BreuRoad
    {
        const int Samples=512;
        readonly Vector3[] points=new Vector3[Samples+1];
        readonly float[] meters=new float[Samples+1];
        public readonly float Length;
        public readonly int Link;
        public readonly bool Reverse, Scenic;
        public BreuBiome Zone => BreuMap.Zone(Link);
        public BreuRoad(int link, bool scenic, bool reverse)
        {
            Link=link; Reverse=reverse; Scenic=scenic;
            for(int i=0;i<=Samples;i++)
            {
                float t=i/(float)Samples;
                points[i]=BreuMap.Shape(link,reverse ? 1-t : t,scenic);
                if(i>0) meters[i]=meters[i-1]+Vector3.Distance(points[i-1],points[i]);
            }
            Length=meters[Samples];
        }
        public Vector3 Center(float s)
        {
            int lo=0,hi=Samples;
            while(hi-lo>1)
            {
                int m=(lo+hi)/2;
                if(meters[m]<s) lo=m; else hi=m;
            }
            return Vector3.LerpUnclamped(points[lo],points[hi],(s-meters[lo])/(meters[hi]-meters[lo]));
        }
        public Quaternion Face(float s) => Quaternion.LookRotation(Center(s+2)-Center(s-2));
        public Vector3 Point(float s,float side=0,float up=0) =>
            Center(s)+Face(s)*new Vector3(side,up,0);
        public bool Underground(float s)
        {
            float f=s/Length;
            if(Reverse) f=1-f;
            return Zone switch {
                BreuBiome.Mine => f>.11f && f<.84f,
                BreuBiome.Dam => f>.32f && f<.65f,
                BreuBiome.City => f>.53f && f<.67f,
                BreuBiome.Ridge => f>.25f && f<.39f,
                _ => false
            };
        }
    }

    public enum BreuEvent { Barrier, Cable, Gap, Cache, Tape }
    public readonly struct BreuMark
    {
        public readonly float At;
        public readonly int Side;
        public readonly BreuEvent Kind;
        public BreuMark(float at,int side,BreuEvent kind){ At=at; Side=side; Kind=kind; }
        public bool Pickup => Kind==BreuEvent.Cache || Kind==BreuEvent.Tape;
    }

    [Serializable]
    public sealed class BreuTrip
    {
        public int link, next, hits, caches, comfort;
        public bool scenic, reverse, story, tape, lamp=true, failed;
        public float distance, time, limit, side, speed, stumble, jump, crouch, lean, messageTime, gain;
        public float reserve, cooldown;
        public bool Charged => reserve>=1;
        public bool InBand(float rpm) => rpm>=comfort*.80f && rpm<=comfort*1.1f;
        public string message;
        [NonSerialized] BreuRoad road;
        [NonSerialized] BreuMark[] marks;
        public BreuRoad Road => road ??= new BreuRoad(link,scenic,reverse);
        public BreuMark[] Marks => marks ??= Plan();
        public float Remaining => Mathf.Max(0,limit-time);
        public float Front => Mathf.Clamp01(time/limit);
        public float Progress => distance/Road.Length;
        public bool Arrived => distance>=Road.Length;
        public bool Over => Arrived || failed;
        public int Destination => reverse ? BreuMap.From[link] : BreuMap.To[link];
        public float Height => jump>0 ? .84f*Mathf.Sin(jump*Mathf.PI/.92f) : 0;
        public float Pace => Remaining<=0 ? 0 : (Road.Length-distance)/Remaining/Ride.SpeedFor(1);

        public BreuTrip(int edge,bool detour,bool back,bool campaign,int rpm,bool extra)
        {
            link=edge; scenic=detour; reverse=back; story=campaign; comfort=Mathf.Clamp(rpm,1,200);
            float pace=campaign ? Mathf.Lerp(.77f,.94f,edge/9f) : .89f;
            if(detour) pace-=.065f;
            limit=(Road.Length/Ride.SpeedFor(comfort)/pace+5)*(extra?1.3f:1);
        }

        BreuMark[] Plan()
        {
            var events=new List<BreuMark>();
            int count=Mathf.FloorToInt((Road.Length-140)/(scenic?112:link<2?91:76));
            int tapeAt=count/2;
            var rng=new System.Random(link*821+(scenic?151:17));
            for(int i=0;i<count;i++)
            {
                var type=(BreuEvent)((i+link)%3);
                if(i==tapeAt && link<BreuMap.Count) type=BreuEvent.Tape;
                else if(i%6==3) type=BreuEvent.Cache;
                else if(i%4==0) type=BreuEvent.Barrier;
                float s=84+(Road.Length-168)*i/(count-1)+rng.Next(-6,7);
                events.Add(new BreuMark(s,rng.Next(2)==0 ? -1 : 1,type));
            }
            return events.ToArray();
        }
        public void Leap()
        {
            if(jump<=0 && crouch<.25f && !Over) jump=.92f;
        }
        public void Tick(float dt,float rpm,float steer,float brake,bool duck)
        {
            if(Over || dt<=0) return;
            dt=Mathf.Min(dt,Remaining);
            time+=dt;
            jump=Mathf.Max(0,jump-dt);
            messageTime=Mathf.Max(0,messageTime-dt);
            stumble=Mathf.Max(0,stumble-dt);
            cooldown=Mathf.Max(0,cooldown-dt);
            if(!Charged && cooldown<=0 && brake<.1f && InBand(rpm))
                reserve=Mathf.Min(1,reserve+dt/12);
            crouch=Mathf.MoveTowards(crouch,duck && jump<=0 ? 1 : 0,dt*6);
            float target=Ride.SpeedFor(rpm)*(1-Mathf.Clamp01(brake))*(stumble>0?.34f:1);
            speed=Mathf.MoveTowards(speed,target,dt*(speed>target ? 10 : 5));
            float delta=Mathf.Clamp(steer,-1,1)*2.49f-side;
            lean=Mathf.Lerp(lean,-delta*5.1f,dt*7);
            side=Mathf.MoveTowards(side,side+delta,dt*Mathf.Min(7,speed*1.9f));
            distance=Mathf.Min(Road.Length,distance+speed*dt);
            while(next<Marks.Length && distance>=Marks[next].At) Pass(Marks[next++]);
            if(!Arrived && time>=limit) failed=true;
        }
        void Pass(BreuMark e)
        {
            bool aligned=e.Side*side>1.05f;
            if(e.Pickup)
            {
                if(!aligned) return;
                if(e.Kind==BreuEvent.Tape) { tape=true; message="Gravação recuperada"; }
                else
                {
                    caches++;
                    float bonus=Mathf.Min(12,limit*.045f);
                    limit+=bonus; gain+=bonus;
                    message=$"Janela ampliada    +{bonus:0} s";
                }
            }
            else
            {
                bool clear=e.Kind==BreuEvent.Cable ? crouch>.65f :
                    e.Kind==BreuEvent.Gap ? Height>.23f : aligned;
                if(clear) return;
                hits++;
                if(Charged){
                    stumble=1.2f;speed*=.52f;reserve=0;cooldown=50;
                    message="Reserva usada    /    Recuperação rápida";
                    messageTime=2.1f;return;
                }
                stumble=3.6f; speed*=.27f;
                message="Impacto    /    Retomando velocidade";
            }
            messageTime=2.1f;
        }
    }
}
