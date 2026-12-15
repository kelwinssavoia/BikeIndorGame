#if TRILHA_CHECK || UNITY_EDITOR
using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Threading;
using UnityEngine;

namespace Trilha
{
    public sealed class BlueAudioProbe : MonoBehaviour
    {
        sealed class Capture
        {
            public readonly float[] Mono;
            public int Count;
            public double FirstBlock;
            public Capture(int length) => Mono=new float[length];
        }
        Capture active;
        public void Arm(int length) => Volatile.Write(ref active,new Capture(length));

        void OnAudioFilterRead(float[] data,int channels)
        {
            var capture=Volatile.Read(ref active);
            if(capture==null || capture.Count>=capture.Mono.Length) return;
            int offset=capture.Count;
            if(offset==0) capture.FirstBlock=AudioSettings.dspTime;
            int frames=Math.Min(data.Length/channels,capture.Mono.Length-offset);
            for(int i=0;i<frames;i++)
            {
                float mix=0;
                for(int c=0;c<channels;c++) mix+=data[i*channels+c];
                capture.Mono[offset+i]=mix/channels;
            }
            Volatile.Write(ref capture.Count,offset+frames);
        }

        public bool Full => Volatile.Read(ref active.Count)==active.Mono.Length;
        public void Save(string file,double zero,int rate)
        {
            using(var pcm=new BinaryWriter(File.Create(file+".f32")))
                foreach(float value in active.Mono) pcm.Write(value);
            File.WriteAllText(file+".txt",rate+" "+(active.FirstBlock-zero).ToString("R",CultureInfo.InvariantCulture));
        }
    }

    public sealed partial class TrailGame
    {
        IEnumerator CheckBlueAudio(string folder)
        {
            Directory.CreateDirectory(folder);
            P.muted=false;
            OpenMusicMenu();
            BeginNeon(NeonPlay.Notes);
            yield return null;
            var tap=FindAnyObjectByType<AudioListener>().gameObject.AddComponent<BlueAudioProbe>();
            int rate=AudioSettings.outputSampleRate;
            HoldNeon("Conferência de áudio");
            foreach(var sample in new[]{(0,0),(0,38),(0,127),(1,0),(1,38),(6,38)})
            {
                var (stars,sec)=sample;
                bool loop=stars==1 && sec==0;
                if(loop)
                {
                    neonMusic.StartLoop(notes.End-.35,notes,false);
                    while(neonMusic.Position<notes.End) yield return null;
                }
                while(notes.Stars<stars)
                {
                    foreach(double cue in notes.Times) notes.Pulse(cue);
                    if(!notes.CompleteLap(notes.End)) throw new InvalidOperationException("Volta incompleta");
                }
                if(loop)
                {
                    neonMusic.ScheduleLap(neonMusic.Position,notes);
                    while(neonMusic.Position<notes.LapStart-.12) yield return null;
                }
                tap.Arm(rate*4);
                if(!loop) neonMusic.StartLoop(notes.LapStart+sec,notes,false);
                double origin=AudioSettings.dspTime-neonMusic.TimeOfInput(Time.realtimeSinceStartupAsDouble);
                double deadline=Time.realtimeSinceStartupAsDouble+7;
                while(!tap.Full && Time.realtimeSinceStartupAsDouble<deadline) yield return null;
                if(!tap.Full) throw new InvalidOperationException("Mixer sem amostras");
                tap.Save(Path.Combine(folder,$"mix-{stars}-{sec}"),origin+notes.LapStart,rate);
            }
            Application.Quit();
        }
    }
}
#endif
