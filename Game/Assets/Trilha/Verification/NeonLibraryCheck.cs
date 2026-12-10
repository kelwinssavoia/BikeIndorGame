#if TRILHA_CHECK || UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Trilha
{
    public sealed partial class TrailGame
    {
        static void ExpectMusic(bool ok,string error)
        {
            if(!ok) throw new InvalidOperationException(error);
        }

        IEnumerator CheckMusicLibrary(string fixtures)
        {
            Directory.CreateDirectory(MusicFolder);
            foreach(string file in Directory.GetFiles(fixtures))
                if(new[]{".mp3",".ogg",".wav"}.Contains(Path.GetExtension(file)))
                    File.Copy(file,Path.Combine(MusicFolder,Path.GetFileName(file)));
            OpenMusicMenu();
            int included=songs.Count(s=>s.FilePath==null);
            ExpectMusic(included==24 && songs.Count==included+3 && songs.Count(s=>s.Configured)==included,"Descoberta das três faixas locais");
            for(int i=included;i<songs.Count;i++)
            {
                ChooseSong(i);
                yield return Preview(songs[i]);
                yield return new WaitForSecondsRealtime(.24f);
                ExpectMusic(songPreview && songPreview.isPlaying && songPreview.timeSamples>0,"Prévia de "+songs[i].Title+" / "+musicMessage);
                if(i==included)
                {
                    double start=(double)songPreview.timeSamples/songPreview.clip.frequency;
                    for(int tap=0;tap<5;tap++)
                    {
                        while(songPreview.isPlaying && (double)songPreview.timeSamples/songPreview.clip.frequency<start+tap*.5)
                            yield return null;
                        TapBeat();
                    }
                    ExpectMusic(taps==5 && Number(bpmText,out float measured) && Math.Abs(measured-120)<4,
                        "Marcação do BPM na prévia: "+bpmText);
                }
                bpmText="120"; offsetText="0,25";
                SaveTiming(songs[i]);
                ExpectMusic(songs[i].Configured && !songPreview.clip,"Salvar o BPM e o início");
            }
            records=new Records(records.Folder);
            Controls.Prepare(P);
            RefreshSongs();
            ExpectMusic(songs.All(s=>s.Configured),"Configurações após atualizar a biblioteca");
            P.sequence=false;
            ChooseSong(included);
            yield return PrepareMusic();
            ExpectMusic(page==Page.Neon && activeSet.TotalBeats==8,"Faixa local única / "+musicMessage);
            neonPaused=true;
            yield return CheckMusicBoundary(32);
            string singleKey=activeSet.Key;
            EndNeon("Teste da faixa única");
            OpenMusicMenu();
            P.sequence=true;
            yield return PrepareMusic();
            ExpectMusic(page==Page.Neon && activeSet.Sequence && singleKey!=activeSet.Key,"Iniciar sequência");
            neonPaused=true;
            yield return CheckMusicBoundary(32);
            yield return CheckMusicBoundary(96);
            int boundary=0;
            while(boundary<activeSet.TotalBeats)
            {
                boundary+=activeSet.At(boundary,out _).Beats;
                yield return CheckMusicBoundary(boundary);
            }
            EndNeon("Teste da sequência");
            ExpectMusic(records.Data.results.Select(r=>r.Category).Distinct().Count()==2,"Ranking independente");
            Go(Page.Home);
            File.WriteAllText(Path.Combine(fixtures,"resultado.txt"),"Passaram MP3, OGG, WAV, prévia, persistência, faixa única, subida, descida, troca, repetição e ranking.");
            Application.Quit();
        }

        IEnumerator CheckMusicBoundary(int beat)
        {
            const double bpm=120;
            neonMusic.StartAt(NeonRun.CountIn+1,beat-.8,false);
            float limit=Time.realtimeSinceStartup+4;
            while(neonMusic.Beat<beat+.5 && Time.realtimeSinceStartup<limit)
            {
                neonMusic.Update(bpm);
                yield return null;
            }
            var track=activeSet.At(beat,out int local);
            double pitch=bpm/track.Song.Timing.bpm;
            double expected=track.Song.Timing.offset+(local+neonMusic.Beat-beat)*60/track.Song.Timing.bpm;
            bool synced=neonMusic.Beat>=beat+.5 && GetComponents<AudioSource>().Any(a=>a.clip==track.Clip && a.isPlaying &&
                Math.Abs(a.pitch-pitch)<.001 && Math.Abs((double)a.timeSamples/a.clip.frequency-expected)<.16);
            ExpectMusic(synced,"Transição musical na batida "+beat+" / "+track.Song.Title);
            neonMusic.Stop();
        }
    }
}
#endif
