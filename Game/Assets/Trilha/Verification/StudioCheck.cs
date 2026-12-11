#if TRILHA_CHECK || UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Trilha
{
    public sealed partial class TrailGame
    {
        IEnumerator CheckStudioAudio(string output)
        {
            Directory.CreateDirectory(output);
            OpenMusicMenu();OpenStudio(NoteSong);yield return null;
            var tap=FindAnyObjectByType<AudioListener>().gameObject.AddComponent<BlueAudioProbe>();
            int rate=AudioSettings.outputSampleRate;
            hearMarks=false;
            foreach(var sample in new[]{(1f,1000), (1f,38000), (.5f,90000), (.75f,25000), (1f,123000)})
            {
                SeekStudio(sample.Item2);studioRate=sample.Item1;ToggleStudio();
                yield return new WaitForSecondsRealtime(.4f);
                tap.Arm(rate*2);
                float deadline=Time.realtimeSinceStartup+5;
                while(!tap.Full && Time.realtimeSinceStartup<deadline)yield return null;
                if(!tap.Full)throw new InvalidOperationException("Mixer do estúdio sem amostras");
                tap.Save(Path.Combine(output,$"studio-{Mathf.RoundToInt(studioRate*100)}-{sample.Item2}"),studioOrigin,rate);
                PauseStudio();
            }
            Application.Quit();
        }

        IEnumerator CheckStudio(string output)
        {
            void Check(bool pass,string why){if(!pass)throw new InvalidOperationException(why);}
            var keyboard=InputSystem.AddDevice<Keyboard>();
            IEnumerator KeyPress(Key key)
            {
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(key));yield return null;
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return null;
            }
            yield return new WaitForSecondsRealtime(.4f);
            OpenMusicMenu();var blue=NoteSong;
            OpenStudio(blue);yield return null;
            Check(studioMap!=null && studioMap.Playable && wave,"Faixa e onda do estúdio");
            int original=studioMap.Marks.Length;
            SeekStudio(2300);yield return KeyPress(Key.F);
            Check(studioMap.Marks.Any(m=>m.ms==2300),"Marcação com F");
            yield return KeyPress(Key.Space);yield return new WaitForSecondsRealtime(.42f);
            yield return KeyPress(Key.F);yield return KeyPress(Key.Space);
            Check(!listening && studioMap.Marks.Length==original+2 && Math.Abs(studioAudio.timeSamples)==0,"Gravação em movimento e pausa");
            int recorded=studioMap.Marks.Single(m=>m.ms>2450 && m.ms<2900).ms;
            SeekStudio(2200);yield return KeyPress(Key.I);SeekStudio(2890);yield return KeyPress(Key.O);
            Check(studioMap.Chart.freeSections.Any(f=>f.startMs==2200 && f.endMs==2890) && studioMap.Marks.Length==original,"Trecho livre");
            StudioHistory(false);Check(studioMap.Marks.Any(m=>m.ms==recorded),"Desfazer restaura notas");
            StudioHistory(true);Check(SaveStudioDraft(),"Salvar rascunho");
            Check(!File.Exists(StudioMap.PathFor(records.Folder,blue,true)),"Rascunho entrou no jogo antes de oficializar");
            LeaveStudio();OpenStudio(blue);yield return null;
            Check(studioMap.Chart.freeSections.Length==3,"Recuperar rascunho");
            SeekStudio(2650);ScreenCapture.CaptureScreenshot(Path.Combine(output,"estudio.png"));yield return new WaitForSecondsRealtime(.2f);
            yield return PrepareMusic(true,blue,studioMap.Chart);
            Check(practice && notes.FreeSectionCount==3,"Ensaio da edição");
            EndNeon("Ensaio");Check(records.Data.results.Count==0,"Ensaio alterou o histórico");
            OpenStudio(blue);yield return null;PublishStudio();PublishStudio();LeaveStudio();
            yield return PrepareMusic(true);
            Check(!practice && notes.FreeSectionCount==3,"Mapa oficial não carregou");
            EndNeon("Oficial");Go(Page.Home);
            OpenMusicMenu();OpenStudio(blue);SwitchStudio(1);yield return null;
            Check(studioMap!=null && !studioMap.Playable,"Segunda faixa deveria começar vazia");
            SeekStudio(studioMap.Start+1000);AddStudioNote(cursor);PublishStudio();PublishStudio();LeaveStudio();
            yield return PrepareMusic(true);
            Check(notes.Times.Length==1 && activeSet.Title!=blue.Title,"Seleção da segunda música");
            EndNeon("Segunda faixa");Go(Page.Home);
            // Import a known local recording through the same file loader as a player's WAV.
            Directory.CreateDirectory(MusicFolder);
            const int hz=24000, frames=hz*4;
            using(var w=new BinaryWriter(File.Create(Path.Combine(MusicFolder,"Teste.wav"))))
            {
                w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));w.Write(36+frames*2);
                w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));w.Write(16);w.Write((short)1);w.Write((short)1);
                w.Write(hz);w.Write(hz*2);w.Write((short)2);w.Write((short)16);
                w.Write(System.Text.Encoding.ASCII.GetBytes("data"));w.Write(frames*2);
                for(int i=0;i<frames;i++)w.Write((short)(i%(hz/2)<200 ? 8000*Math.Sin(i*.3) : 0));
            }
            records.Data.songTimings.Add(new SongTiming{key="file/Teste.wav",bpm=120});OpenMusicMenu();
            var local=songs.Single(s=>s.Key=="file/Teste.wav");OpenStudio(local);
            float deadline=Time.realtimeSinceStartup+8;
            while(studioMap==null && Time.realtimeSinceStartup<deadline)yield return null;
            Check(studioMap!=null && wave && studioMap.End==4000,"Onda da gravação local");
            SeekStudio(500);AddStudioNote(cursor);PublishStudio();PublishStudio();LeaveStudio();
            yield return PrepareMusic(true);
            Check(activeSet.Title=="Teste" && notes.Times.Length==1,"Mapa do WAV local ausente");
            EndNeon("Arquivo local");Go(Page.Home);Begin();
            yield return new WaitForSecondsRealtime(.5f);
            Check(cyclist!=null && GetComponentsInChildren<SkinnedMeshRenderer>().Any(s=>s.sharedMaterial.shader.name=="Trilha/Serra"),"Ciclista ausente da trilha");
            ScreenCapture.CaptureScreenshot(Path.Combine(output,"trilha-serra.png"));yield return new WaitForSecondsRealtime(.2f);
            File.WriteAllText(Path.Combine(output,"estudio.txt"),"Entrada F em reprodução e pausa, trecho livre, desfazer/refazer, rascunho em disco, ensaio sem ranking, oficialização e seleção de duas músicas do catálogo e um WAV local passaram.");
            Application.Quit();
        }
    }
}
#endif
