using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace Trilha
{
    // Times in this model are absolute milliseconds in the decoded recording.
    public sealed class StudioMap
    {
        public PedalChart Chart { get; private set; }
        public readonly int Start, End;
        readonly SongTiming timing;
        readonly Stack<string> undo=new Stack<string>(), redo=new Stack<string>();
        public struct Mark { public int ms, level; }
        public Mark[] Marks { get; private set; }
        public StudioMap(PedalChart initial, SongTiming timing, int beats)
        {
            this.timing=timing;
            Start=(int)Math.Ceiling(timing.offset*1000.0);
            End=(int)Math.Floor(timing.offset*1000.0+beats*60000.0/timing.bpm);
            Chart=JsonUtility.FromJson<PedalChart>(JsonUtility.ToJson(initial));
            Index();
        }
        public static PedalChart Empty() => new PedalChart {
            sections=new[]{new PedalChart.Section { label="Pedalada",recordingMs=Array.Empty<int>() }},
            accents=Array.Empty<PedalChart.Accents>(), freeSections=Array.Empty<PedalChart.FreeSection>()
        };
        void Index()
        {
            Marks=Chart.sections.SelectMany(s=>s.recordingMs.Select(t=>new Mark {ms=t}))
                .Concat(Chart.accents.SelectMany(a=>a.recordingMs.Select(t=>new Mark {ms=t,level=a.stars})))
                .OrderBy(m=>m.ms).ToArray();
        }
        void Edit(Action action)
        {
            undo.Push(JsonUtility.ToJson(Chart)); redo.Clear();
            action(); Index();
        }
        public bool History(bool forward)
        {
            var from=forward ? redo : undo;
            if(from.Count==0) return false;
            (forward ? undo : redo).Push(JsonUtility.ToJson(Chart));
            Chart=JsonUtility.FromJson<PedalChart>(from.Pop()); Index(); return true;
        }
        void Put(int ms,int level)
        {
            if(level==0)
            {
                double bar=(ms/1000.0-timing.offset)*timing.bpm/240;
                var section=Chart.sections.LastOrDefault(s=>s.bar<=bar) ?? Chart.sections[0];
                section.recordingMs=section.recordingMs.Append(ms).OrderBy(t=>t).ToArray();
            }
            else
            {
                var accent=Chart.accents.FirstOrDefault(a=>a.stars==level);
                if(accent==null)
                {
                    accent=new PedalChart.Accents {stars=level,recordingMs=Array.Empty<int>()};
                    Chart.accents=Chart.accents.Append(accent).OrderBy(a=>a.stars).ToArray();
                }
                accent.recordingMs=accent.recordingMs.Append(ms).OrderBy(t=>t).ToArray();
            }
        }
        void RemoveWhere(Func<int,bool> remove)
        {
            foreach(var s in Chart.sections) s.recordingMs=s.recordingMs.Where(t=>!remove(t)).ToArray();
            foreach(var a in Chart.accents) a.recordingMs=a.recordingMs.Where(t=>!remove(t)).ToArray();
        }
        public void Note(int ms,int level,int replacing=-1)
        {
            if(ms<Start || ms>=End) throw new ArgumentException("Posicione a batida dentro do trecho jogável.");
            if(Chart.freeSections.Any(f=>ms>=f.startMs && ms<f.endMs)) throw new ArgumentException("Este ponto está em um trecho livre.");
            if(Marks.Any(m=>m.ms!=replacing && Math.Abs(m.ms-ms)<40)) throw new ArgumentException("Já existe uma batida neste ponto.");
            if(replacing==ms) return;
            Edit(()=>{if(replacing>=0) RemoveWhere(t=>t==replacing); Put(ms,level);});
        }
        public void DeleteNote(int ms) => Edit(()=>RemoveWhere(t=>t==ms));
        public void Free(int start,int end,int replacing=-1)
        {
            if(start<Start || end>End || end<=start) throw new ArgumentException("O fim precisa vir depois do início, dentro da música.");
            if(Chart.freeSections.Where((f,i)=>i!=replacing).Any(f=>start<f.endMs && end>f.startMs))
                throw new ArgumentException("Este intervalo cruza outro trecho livre.");
            Edit(()=>{
                Chart.freeSections=Chart.freeSections.Where((f,i)=>i!=replacing)
                    .Append(new PedalChart.FreeSection{startMs=start,endMs=end}).OrderBy(f=>f.startMs).ToArray();
                RemoveWhere(t=>t>=start && t<end);
            });
        }
        public void DeleteFree(int index) => Edit(()=>Chart.freeSections=Chart.freeSections.Where((f,i)=>i!=index).ToArray());
        public void Clear() => Edit(()=>{int lead=Chart.importLeadMs;Chart=Empty();Chart.importLeadMs=lead;});
        public bool Playable => Marks.Any(m=>m.level==0);
        public static string Hash(string s)
        {
            using var sha=SHA256.Create();
            return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(s)),0,12).Replace("-","").ToLowerInvariant();
        }
        public static string PathFor(string folder,NeonSong song,bool official)
        {
            string id=Hash(song.Key+"|"+song.Revision+"|"+song.Timing.bpm.ToString("R",System.Globalization.CultureInfo.InvariantCulture)+"|"+song.Timing.offset.ToString("R",System.Globalization.CultureInfo.InvariantCulture));
            string name=string.Concat(song.Title.Take(48).Select(c=>char.IsLetterOrDigit(c) ? c : '-'));
            return Path.Combine(folder,"Estudio",official ? "Oficiais" : "Rascunhos",name+"-"+id+".json");
        }
        public static PedalChart Read(string path)
        {
            if(!File.Exists(path)) return null;
            var c=JsonUtility.FromJson<PedalChart>(File.ReadAllText(path));
            if(c?.sections==null || c.sections.Length==0 || c.sections.Any(s=>s?.recordingMs==null) ||
                c.accents==null || c.accents.Any(a=>a?.recordingMs==null) || c.freeSections==null || c.freeSections.Any(f=>f==null))
                throw new InvalidDataException("O arquivo de marcações está incompleto.");
            return c;
        }
        public void Write(string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
            try {
                File.WriteAllText(tmp,JsonUtility.ToJson(Chart,true));
                if(File.Exists(path)) File.Replace(tmp,path,null);
                else File.Move(tmp,path);
            } finally {if(File.Exists(tmp)) File.Delete(tmp);}
        }
    }
}
