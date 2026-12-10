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
            ExpectMusic(songs.Count==5 && songs.Count(s=>s.Configured)==2,"Descoberta das três faixas locais");
            for(int i=2;i<songs.Count;i++)
            {
                ChooseSong(i);
                yield return Preview(songs[i]);
                yield return new WaitForSecondsRealtime(.24f);
                ExpectMusic(songPreview && songPreview.isPlaying && songPreview.timeSamples>0,"Prévia de "+songs[i].Title+" / "+musicMessage);
                if(i==2)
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
            ChooseSong(2);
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
            yield return CheckMusicBoundary(64); // Next song, faster.
            yield return CheckMusicBoundary(96); // Slow the same song down.
            yield return CheckMusicBoundary(128); // Imported MP3.
            yield return CheckMusicBoundary(136); // Imported OGG.
            yield return CheckMusicBoundary(144); // Imported WAV.
            yield return CheckMusicBoundary(152); // Wrap back to Boulevard.
            EndNeon("Teste da sequência");
            ExpectMusic(records.Data.results.Select(r=>r.Category).Distinct().Count()==2,"Ranking independente");
            Go(Page.Home);
            File.WriteAllText(Path.Combine(fixtures,"resultado.txt"),"Passaram MP3, OGG, WAV, prévia, persistência, faixa única, subida, descida, troca, repetição e ranking.");
            Application.Quit();
        }

        IEnumerator CheckMusicBoundary(int beat)
        {
            var chart=activeSet.Tempo;
            double boundary=chart.TimeAt(beat);
            neonMusic.StartAt(boundary-.4,false);
            float limit=Time.realtimeSinceStartup+4;
            while(neonMusic.Position<boundary+.40 && Time.realtimeSinceStartup<limit)
            {
                neonMusic.Update();
                yield return null;
            }
            double at=neonMusic.Position;
            var track=activeSet.At(beat,out int local);
            double pitch=chart.BpmAt(beat)/track.Song.Timing.bpm;
            double expected=track.Song.Timing.offset+local*60/track.Song.Timing.bpm+(at-boundary)*pitch;
            bool synced=GetComponents<AudioSource>().Any(a=>a.clip==track.Clip && a.isPlaying &&
                Math.Abs(a.pitch-pitch)<.001 && Math.Abs((double)a.timeSamples/a.clip.frequency-expected)<.16);
            ExpectMusic(synced,"Transição musical na batida "+beat+" / "+track.Song.Title);
            neonMusic.Stop();
        }
    }
}
#endif
