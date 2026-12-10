using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Networking;

namespace Trilha
{
    public sealed partial class TrailGame
    {
        List<NeonSong> songs;
        NeonSet activeSet;
        int selectedSong, musicRequest;
        bool loadingMusic, previewLoading;
        AudioSource songPreview;
        int previewRequest, taps;
        double firstTap, lastTap;
        string bpmText, offsetText, musicMessage;
        string MusicFolder => Path.Combine(records.Folder,"Musicas");

        void OpenMusicMenu()
        {
            Go(Page.Music);
            RefreshSongs();
        }

        void RefreshSongs()
        {
            musicMessage="";
            try
            {
                records.Data.songTimings ??= new List<SongTiming>();
                songs=NeonSong.Scan(MusicFolder,records.Data.songTimings);
            }
            catch(Exception e) when(e is IOException || e is UnauthorizedAccessException)
            {
                musicMessage="Falha ao abrir a pasta de músicas. "+e.Message;
                return;
            }
            ChooseSong(Math.Max(0,songs.FindIndex(s=>s.Key==P.neonSong)));
        }

        void ChooseSong(int index)
        {
            StopPreview();
            selectedSong=index;
            var song=songs[index];
            P.neonSong=song.Key;
            bpmText=song.Configured ? song.Timing.bpm.ToString("0.###",CultureInfo.InvariantCulture) : "";
            offsetText=song.Timing.offset.ToString("0.###",CultureInfo.InvariantCulture);
        }

        static bool Number(string value,out float number) =>
            float.TryParse(value.Trim().Replace(',','.'),NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out number)
            && !float.IsNaN(number) && !float.IsInfinity(number);

        void SaveTiming(NeonSong song)
        {
            if(!Number(bpmText,out float bpm) || bpm<60 || bpm>300 || !Number(offsetText,out float offset) || offset<0)
            {
                musicMessage="Use um BPM entre 60 e 300 e um início em segundos a partir de zero.";
                return;
            }
            song.Timing.bpm=bpm;
            song.Timing.offset=offset;
            if(!records.Data.songTimings.Contains(song.Timing)) records.Data.songTimings.Add(song.Timing);
            records.Save();
            ChooseSong(selectedSong);
            musicMessage="Tempo da faixa salvo.";
        }

        void StopPreview()
        {
            previewRequest++;
            previewLoading=false;
            taps=0;
            if(!songPreview || !songPreview.clip) return;
            songPreview.Stop();
            var clip=songPreview.clip;
            songPreview.clip=null;
            Destroy(clip);
        }

        IEnumerator LoadFile(NeonSong song,Func<bool> current,Action<AudioClip> loaded)
        {
            string ext=Path.GetExtension(song.FilePath).ToLowerInvariant();
            AudioType type=ext==".mp3" ? AudioType.MPEG : ext==".ogg" ? AudioType.OGGVORBIS : AudioType.WAV;
            using var web=UnityWebRequestMultimedia.GetAudioClip(new Uri(song.FilePath).AbsoluteUri,type);
            // Keep long collections of compressed files compressed in memory.
            ((DownloadHandlerAudioClip)web.downloadHandler).compressed=type!=AudioType.WAV;
            var operation=web.SendWebRequest();
            while(!operation.isDone)
            {
                if(!current()) yield break;
                yield return null;
            }
            if(!current()) yield break;
            if(web.result!=UnityWebRequest.Result.Success)
            {
                musicMessage="Falha ao ler "+song.Title+". Confira o arquivo e atualize a lista.";
                yield break;
            }
            var clip=DownloadHandlerAudioClip.GetContent(web);
            if(!clip || clip.samples<=0 || clip.loadState==AudioDataLoadState.Failed)
            {
                if(clip) Destroy(clip);
                musicMessage="Áudio inválido em "+song.Title+".";
                yield break;
            }
            loaded(clip);
        }

        IEnumerator Preview(NeonSong song)
        {
            StopPreview();
            int request=previewRequest;
            previewLoading=true;
            yield return LoadFile(song,()=>request==previewRequest,clip=>
            {
                if(!songPreview)
                {
                    songPreview=gameObject.AddComponent<AudioSource>();
                    songPreview.playOnAwake=false;
                    songPreview.volume=.78f;
                }
                songPreview.clip=clip;
                songPreview.Play();
                musicMessage="Marque pelo menos quatro batidas seguidas. A primeira define o início.";
            });
            if(request==previewRequest) previewLoading=false;
        }

        void TapBeat()
        {
            double now=(double)songPreview.timeSamples/songPreview.clip.frequency;
            double gap=now-lastTap;
            if(taps==0 || gap>1.03 || gap<.19)
            {
                taps=1;
                firstTap=lastTap=now;
                musicMessage="Primeira batida marcada. Continue no mesmo pulso.";
                return;
            }
            lastTap=now;
            taps++;
            if(taps<4) { musicMessage=$"{taps} batidas marcadas. Continue até quatro."; return; }
            // Average across taps and round to 0.1 BPM. More taps improve the estimate.
            double bpm=60*(taps-1)/(now-firstTap);
            bpmText=bpm.ToString("0.0",CultureInfo.InvariantCulture);
            offsetText=firstTap.ToString("0.000",CultureInfo.InvariantCulture);
            musicMessage=$"{taps} batidas · {bpmText} BPM. Continue marcando ou salve o tempo.";
        }

        void MusicMenu(float x,float y)
        {
            Heading(x,y,"CIRCUITO NEON","Escolha como a música vai conduzir a pedalada.");
            if(loadingMusic)
            {
                Txt(x,y+145,685,48,musicMessage,22,Cream);
                if(Btn(x,y+500,200,46,"Cancelar")) Go(Page.Home);
                return;
            }
            if(songs==null || songs.Count==0)
            {
                Txt(x,y+145,690,90,musicMessage,18,Orange);
                if(Btn(x,y+410,210,46,"Tentar de novo")) RefreshSongs();
                if(Btn(x,y+480,210,46,"Voltar")) Go(Page.Home);
                return;
            }
            if(Row(x,y+98,"Modo musical",P.sequence ? "Músicas em sequência" : "Música única"))
            {
                P.sequence=!P.sequence; records.Save(); musicMessage="";
            }
            if(Row(x,y+153,P.sequence ? "Biblioteca" : "Faixa",songs[selectedSong].Title+"   "+(selectedSong+1)+"/"+songs.Count))
            {
                ChooseSong((selectedSong+1)%songs.Count);
                musicMessage=""; records.Save();
            }
            var song=songs[selectedSong];
            int ready=songs.Count(s=>s.Configured);
            Txt(x,y+209,695,30,P.sequence ? $"{ready} faixas em ordem · Acelera e desacelera entre 55 e 80 RPM." :
                "A mesma faixa acelera de 55 a 80 RPM e continua no teto.",19,Mint);
            if(song.FilePath!=null)
            {
                Txt(x,y+252,125,34,"BPM original",16,Sub);
                bpmText=GUI.TextField(new Rect(x+127,y+250,77,39),bpmText,8,fieldStyle);
                Txt(x+220,y+252,170,34,"1ª batida (segundos)",16,Sub);
                offsetText=GUI.TextField(new Rect(x+390,y+250,84,39),offsetText,10,fieldStyle);
                if(Btn(x+493,y+249,194,42,"Salvar tempo")) SaveTiming(song);
                bool listening=songPreview && songPreview.isPlaying;
                if(!previewLoading && Btn(x,y+297,226,39,listening ? "Parar prévia" : "Ouvir e marcar"))
                {
                    if(listening) StopPreview();
                    else StartCoroutine(Preview(song));
                }
                if(listening && Btn(x+240,y+297,241,39,"Marcar batida")) TapBeat();
            }
            else Txt(x,y+252,686,34,"Faixa incluída no jogo.",19,Sub);

            Txt(x,y+348,695,32,"Adicionar músicas",24,Cream,true);
            Txt(x,y+384,697,29,"Copie MP3, OGG ou WAV para a pasta e atualize a lista.",18,Sub);
            Txt(x,y+412,697,29,"Selecione o arquivo e salve o tempo. Você também pode marcar a batida.",18,Sub);
            if(Btn(x,y+451,306,42,"Abrir pasta de músicas"))
                Application.OpenURL(new Uri(MusicFolder).AbsoluteUri);
            if(Btn(x+321,y+451,218,42,"Atualizar lista")) RefreshSongs();

            string notice=musicMessage;
            if(string.IsNullOrEmpty(notice) && !song.Configured) notice="Informe o tempo desta faixa para incluí-la na partida.";
            if(string.IsNullOrEmpty(notice) && P.sequence && ready<songs.Count) notice=$"{songs.Count-ready} faixa(s) aguardando configuração.";
            Txt(x,y+499,695,50,notice,17,Orange);
            if(Btn(x,y+546,208,48,"Voltar")) Go(Page.Home);
            if((P.sequence || song.Configured) && Btn(x+228,y+546,462,48,"Começar a pedalar",true))
                StartCoroutine(PrepareMusic());
        }

        IEnumerator PrepareMusic()
        {
            StopPreview();
            int request=++musicRequest;
            loadingMusic=true;
            var selection=P.sequence ? songs.Where(s=>s.Configured).ToArray() : new[]{songs[selectedSong]};
            if(!P.sequence && selection[0].Key=="boulevard")
            {
                loadingMusic=false;
                BeginNeon();
                yield break;
            }
            var prepared=new NeonSet(P.sequence);
            try
            {
                foreach(var song in selection)
                {
                    musicMessage="Carregando "+song.Title+"…";
                    AudioClip clip=null;
                    if(song.FilePath==null)
                        clip=Resources.Load<AudioClip>("Neon/"+song.Resource);
                    else
                    {
                        yield return LoadFile(song,()=>request==musicRequest,c=>clip=c);
                        if(request!=musicRequest)
                        {
                            if(clip) Destroy(clip);
                            yield break;
                        }
                        if(!clip) yield break;
                    }
                    if(!prepared.Add(song,clip))
                    {
                        if(song.FilePath!=null && clip) Destroy(clip);
                        musicMessage="Confira "+song.Title+". São necessárias quatro batidas após o início indicado.";
                        yield break;
                    }
                    yield return null;
                    if(request!=musicRequest) yield break;
                }
                prepared.Identify();
                activeSet=prepared;
                prepared=null;
                BeginNeon();
            }
            finally
            {
                prepared?.Dispose();
                if(request==musicRequest) loadingMusic=false;
            }
        }
    }
}
