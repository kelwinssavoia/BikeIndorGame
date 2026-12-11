using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace Trilha
{
    [Serializable]
    public sealed class SongTiming
    {
        public string key;
        public float bpm, offset;
    }

    [Serializable]
    public sealed class NeonSongbook
    {
        [Serializable]
        public sealed class Entry
        {
            public string id, title;
            public float bpm, offset;
            public int beats;
        }
        public Entry[] tracks;
    }

    public sealed class NeonSong
    {
        public readonly string Key, Title, Resource, FilePath;
        public readonly SongTiming Timing;
        public readonly string Revision;
        public readonly int PlayableBeats;
        public NeonSong(string key,string title,string resource,string file,SongTiming timing,int playableBeats=0)
        {
            Key=key; Title=title; Resource=resource; FilePath=file; Timing=timing; PlayableBeats=playableBeats;
            if(file!=null)
            {
                var info=new FileInfo(file);
                Revision=info.Length+"/"+info.LastWriteTimeUtc.Ticks;
            }
        }
        public bool Configured => Timing.bpm>=60 && Timing.bpm<=300 && Timing.offset>=0 && Timing.offset<float.MaxValue;
        public static List<NeonSong> Scan(string folder, List<SongTiming> settings)
        {
            var book=JsonUtility.FromJson<NeonSongbook>(Resources.Load<TextAsset>("Neon/Songbook").text);
            var songs=new List<NeonSong>(book.tracks.Length);
            foreach(var entry in book.tracks)
            {
                string key="pack/"+entry.id;
                var timing=new SongTiming { key=key, bpm=entry.bpm, offset=entry.offset };
                songs.Add(new NeonSong(key,entry.title,"Faixas/"+entry.id,null,timing,entry.beats));
            }
            Directory.CreateDirectory(folder);
            foreach(string path in Directory.GetFiles(folder).OrderBy(Path.GetFileName,StringComparer.Ordinal))
            {
                string ext=Path.GetExtension(path).ToLowerInvariant();
                if(ext!=".mp3" && ext!=".ogg" && ext!=".wav") continue;
                string name=Path.GetFileName(path), key="file/"+name;
                if(name.StartsWith(".",StringComparison.Ordinal)) continue;
                var timing=settings.FirstOrDefault(x=>x!=null && x.key==key) ?? new SongTiming {key=key};
                songs.Add(new NeonSong(key,Path.GetFileNameWithoutExtension(name),null,path,timing));
            }
            return songs;
        }
    }

    public sealed class NeonSet : IDisposable
    {
        public sealed class Track
        {
            public NeonSong Song;
            public AudioClip Clip;
            public int Beats;
        }
        readonly List<Track> tracks=new List<Track>();
        public readonly bool Sequence;
        public NeonTempo Tempo => Sequence ? NeonTempo.Sequence : NeonTempo.Single;
        public string Key { get; private set; }
        public string Title => Sequence ? "Sequência" : tracks[0].Song.Title;
        public int TotalBeats { get; private set; }
        public NeonSet(bool sequence) { Sequence=sequence; }

        public bool Add(NeonSong song,AudioClip clip)
        {
            if(!clip || !song.Configured) return false;
            double available=(double)clip.samples/clip.frequency-song.Timing.offset;
            // Only complete four-beat bars can be joined without moving the downbeat.
            int beats=(int)Math.Floor((available*song.Timing.bpm/60+.0001)/4)*4;
            if(song.PlayableBeats>0)
            {
                if(song.PlayableBeats>beats || song.PlayableBeats%4!=0) return false;
                beats=song.PlayableBeats;
            }
            if(beats<4) return false;
            tracks.Add(new Track {Song=song,Clip=clip,Beats=beats});
            TotalBeats+=beats;
            return true;
        }

        public void Identify(string mapRevision=null)
        {
            var id=new StringBuilder(Sequence ? "sequence-v1" : "single-v1");
            foreach(var t in tracks)
            {
                var song=t.Song;
                id.Append('|').Append(song.Key.Length).Append(':').Append(song.Key).Append('|')
                    .Append(song.Timing.bpm.ToString("R",CultureInfo.InvariantCulture)).Append('|')
                    .Append(song.Timing.offset.ToString("R",CultureInfo.InvariantCulture)).Append('|').Append(t.Beats);
                id.Append('|').Append(song.Revision);
            }
            if(mapRevision!=null) id.Append("|map/").Append(mapRevision);
            using var sha=SHA256.Create();
            Key=BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(id.ToString())),0,12).Replace("-","");
        }

        public Track At(int beat,out int beatInSong)
        {
            beatInSong=Math.Max(0,beat)%TotalBeats;
            foreach(var track in tracks)
            {
                if(beatInSong<track.Beats) return track;
                beatInSong-=track.Beats;
            }
            throw new InvalidOperationException("Seleção musical vazia.");
        }
        public void Dispose()
        {
            foreach(var track in tracks)
                if(track.Song.FilePath!=null && track.Clip) UnityEngine.Object.Destroy(track.Clip);
            tracks.Clear();
        }
    }
}
