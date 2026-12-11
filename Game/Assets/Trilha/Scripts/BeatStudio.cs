using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Trilha
{
    public sealed partial class TrailGame
    {
        [Serializable] class WaveBook { public WaveEntry[] tracks; }
        [Serializable] class WaveEntry { public string key,peaks; }

        WaveBook waveBook;
        NeonSong studioSong;
        StudioMap studioMap;
        AudioSource studioAudio;
        readonly AudioSource[] tickVoices=new AudioSource[8];
        AudioClip tickClip;
        Texture2D wave;
        InputAction tapAction;
        Rect tapButton;
        int studioRequest, cursor, pendingFree=-1, pickedNote=-1, pickedFree=-1, layer, zoomMs=8000;
        int tickIndex, tickChannel, playbackFrom;
        double studioOrigin;
        float studioRate=1;
        bool listening, hearMarks=true, dirty, confirmPublish, confirmClear;
        string studioMessage="";
        const int WaveHeight=100;
        static string Stamp(int ms) => $"{ms/60000:00}:{ms/1000%60:00}.{ms%1000:000}";

        void OpenStudio(NeonSong song)
        {
            if(page==Page.Studio && !SaveStudioDraft()) return;
            if(page==Page.Studio) ReleaseStudio();
            Go(Page.Studio);
            studioSong=song; studioMap=null; cursor=0; layer=0; pendingFree=pickedFree=pickedNote=-1;
            confirmPublish=confirmClear=dirty=false; studioMessage="Carregando a gravação…";
            StartCoroutine(LoadStudio(++studioRequest,song));
        }
        IEnumerator LoadStudio(int request,NeonSong song)
        {
            AudioClip clip=null;
            if(song.FilePath==null) clip=Resources.Load<AudioClip>("Neon/"+song.Resource);
            else yield return LoadFile(song,()=>request==studioRequest,c=>clip=c,true);
            if(request!=studioRequest) yield break;
            if(!clip){studioMessage="Falha ao abrir a gravação. "+musicMessage;yield break;}
            if(!studioAudio) {studioAudio=gameObject.AddComponent<AudioSource>();studioAudio.playOnAwake=false;studioAudio.volume=.8f;}
            studioAudio.clip=clip;
            try
            {
                var set=new NeonSet(false);
                if(!set.Add(song,clip)) throw new InvalidDataException("Configure o BPM e a primeira batida na biblioteca.");
                var initial=StudioMap.Read(StudioMap.PathFor(records.Folder,song,false)) ??
                    StudioMap.Read(StudioMap.PathFor(records.Folder,song,true)) ??
                    (song.Key==PedalChart.SongKey ? PedalChart.Load() : StudioMap.Empty());
                studioMap=new StudioMap(initial,song.Timing,set.TotalBeats);
                cursor=studioMap.Start;
                MakeWave(clip,song);
                tapAction=new InputAction(type:InputActionType.Button,binding:"<Keyboard>/f");
                tapAction.AddBinding("<Mouse>/leftButton");
                if(P.usb) usb.Stream.PedalPulse+=StudioPulse;
                tapAction.performed+=StudioTap; tapAction.Enable();
                studioMessage="Clique na onda para posicionar. Arraste uma batida ou a borda de um trecho livre para movê-la.";
            }
            catch(Exception e) {studioMap=null;studioMessage=e.Message;}
        }
        void MakeWave(AudioClip clip,NeonSong song)
        {
            byte[] peaks;
            if(song.FilePath==null)
            {
                waveBook??=JsonUtility.FromJson<WaveBook>(Resources.Load<TextAsset>("Neon/StudioWaves").text);
                peaks=Convert.FromBase64String(waveBook.tracks.First(t=>t.key==song.Key).peaks);
            }
            else
            {
                int step=Math.Max(1,clip.frequency/50), blocks=(clip.samples+step-1)/step;
                peaks=new byte[blocks];
                var chunk=new float[step*clip.channels*32];
                for(int b=0;b<blocks;b+=32)
                {
                    if(!clip.GetData(chunk,b*step)) return;
                    for(int j=0;j<32 && b+j<blocks;j++)
                    {
                        float max=0;
                        int count=Math.Min(step,clip.samples-(b+j)*step)*clip.channels;
                        for(int k=0;k<count;k++) max=Math.Max(max,Math.Abs(chunk[j*step*clip.channels+k]));
                        peaks[b+j]=(byte)Mathf.Clamp(max*255,0,255);
                    }
                }
            }
            int width=Math.Min(8192,SystemInfo.maxTextureSize);
            var pixels=new Color32[width*WaveHeight];
            for(int x=0;x<width;x++)
            {
                int a=Math.Clamp((int)((long)x*studioMap.End/(width*20L)),0,peaks.Length-1);
                int b=Math.Clamp((int)((long)(x+1)*studioMap.End/(width*20L)),a,peaks.Length-1);
                int peak=peaks[a];
                for(int i=a+1;i<=b;i++) peak=Math.Max(peak,peaks[i]);
                int h=(int)(peak/255f*(WaveHeight/2-2));
                for(int y=WaveHeight/2-h;y<=WaveHeight/2+h;y++) pixels[y*width+x]=new Color32(99,158,155,220);
            }
            wave=new Texture2D(width,WaveHeight,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
            wave.SetPixels32(pixels);wave.Apply(false,true);
        }
        bool SaveStudioDraft()
        {
            if(!dirty || studioMap==null) return true;
            try {studioMap.Write(StudioMap.PathFor(records.Folder,studioSong,false));dirty=false;return true;}
            catch(Exception e) {studioMessage="Falha ao salvar o rascunho. "+e.Message;return false;}
        }
        void ReleaseStudio()
        {
            usb.Stream.PedalPulse-=StudioPulse;
            studioRequest++; PauseStudio(); tapAction?.Dispose();tapAction=null;
            if(studioAudio && studioAudio.clip)
            {
                var clip=studioAudio.clip;studioAudio.clip=null;
                if(studioSong.FilePath!=null) Destroy(clip);
            }
            if(wave) Destroy(wave);
            wave=null;
        }
        int AtDsp(double dsp) => Math.Clamp((int)Math.Round((dsp-studioOrigin)*1000*studioRate),playbackFrom,studioMap.End);
        void StudioTap(InputAction.CallbackContext e)
        {
            if(e.control.device is Mouse mouse)
            {
                float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
                Vector2 p=mouse.position.ReadValue();
                if(!tapButton.Contains(new Vector2(p.x,Screen.height-p.y)/scale)) return;
            }
            StudioPulse(e.time);
        }
        void StudioPulse(double timestamp)
        {
            if(page!=Page.Studio || studioMap==null || loadingMusic) return;
            int at=listening ? AtDsp(AudioSettings.dspTime+timestamp-Time.realtimeSinceStartupAsDouble) : cursor;
            AddStudioNote(at);
        }
        void AddStudioNote(int at) => ChangeStudio(()=>studioMap.Note(at,layer),"Batida marcada em "+Stamp(at));
        void ChangeStudio(Action change,string success)
        {
            try {change();dirty=true;confirmPublish=confirmClear=false;pickedNote=pickedFree=-1;studioMessage=success;ResetTicks();}
            catch(ArgumentException e) {studioMessage=e.Message;}
        }
        void SeekStudio(int ms)
        {
            PauseStudio();cursor=Math.Clamp(ms,studioMap.Start,studioMap.End);
        }
        void PauseStudio()
        {
            if(listening && studioMap!=null) cursor=AtDsp(AudioSettings.dspTime);
            listening=false;
            if(studioAudio) studioAudio.Stop();
            foreach(var v in tickVoices) if(v) v.Stop();
        }
        void ToggleStudio()
        {
            if(listening){PauseStudio();return;}
            if(cursor>=studioMap.End) cursor=studioMap.Start;
            var clip=studioAudio.clip;
            double start=AudioSettings.dspTime+.06;
            playbackFrom=cursor;
            studioOrigin=start-cursor/(1000.0*studioRate);
            studioAudio.pitch=studioRate;
            studioAudio.timeSamples=Math.Clamp((int)Math.Round((cursor+studioMap.Chart.importLeadMs)*.001*clip.frequency),0,clip.samples-1);
            studioAudio.PlayScheduled(start);
            studioAudio.SetScheduledEndTime(studioOrigin+studioMap.End/(1000.0*studioRate));
            listening=true; ResetTicks();
        }
        void ResetTicks()
        {
            foreach(var v in tickVoices) if(v) v.Stop();
            tickIndex=0;
            while(tickIndex<studioMap.Marks.Length && studioMap.Marks[tickIndex].ms<cursor) tickIndex++;
        }
        void ScheduleTicks()
        {
            if(!hearMarks) return;
            double now=AudioSettings.dspTime;
            while(tickIndex<studioMap.Marks.Length)
            {
                var mark=studioMap.Marks[tickIndex];
                double when=studioOrigin+mark.ms/(1000.0*studioRate);
                if(when>now+.12) break;
                tickIndex++;
                if(when<now || mark.level>layer) continue;
                if(!tickClip)
                {
                    var data=new float[960];
                    for(int i=0;i<data.Length;i++) data[i]=.38f*Mathf.Sin(i*.36f)*Mathf.Exp(-i/120f);
                    tickClip=AudioClip.Create("Marca do estúdio",data.Length,1,48000,false);tickClip.SetData(data,0);
                }
                var v=tickVoices[tickChannel];
                if(!v) {v=tickVoices[tickChannel]=gameObject.AddComponent<AudioSource>();v.playOnAwake=false;v.clip=tickClip;}
                v.PlayScheduled(when);tickChannel=(tickChannel+1)%tickVoices.Length;
            }
        }
        void UpdateStudio()
        {
            if(loadingMusic) return;
            var k=Keyboard.current;
            if(k?.escapeKey.wasPressedThisFrame==true){LeaveStudio();return;}
            if(studioMap==null) return;
            if(listening){cursor=AtDsp(AudioSettings.dspTime);ScheduleTicks();if(cursor>=studioMap.End) PauseStudio();}
            if(k==null) return;
            if(k.spaceKey.wasPressedThisFrame) ToggleStudio();
            int step=k.shiftKey.isPressed ? 100 : 10;
            if(k.leftArrowKey.wasPressedThisFrame) SeekStudio(cursor-step);
            if(k.rightArrowKey.wasPressedThisFrame) SeekStudio(cursor+step);
            if(k.iKey.wasPressedThisFrame) StartFree();
            if(k.oKey.wasPressedThisFrame) EndFree();
            if(k.backspaceKey.wasPressedThisFrame || k.deleteKey.wasPressedThisFrame) DeletePicked();
            if((k.ctrlKey.isPressed || k.leftCommandKey.isPressed || k.rightCommandKey.isPressed) && k.zKey.wasPressedThisFrame) StudioHistory(k.shiftKey.isPressed);
        }
        void StartFree(){pendingFree=cursor;studioMessage="Início livre em "+Stamp(cursor)+". Posicione o fim e pressione O.";}
        void EndFree()
        {
            if(pendingFree<0){studioMessage="Marque o início do trecho livre primeiro.";return;}
            ChangeStudio(()=>{studioMap.Free(pendingFree,cursor);pendingFree=-1;},"Trecho livre criado. As batidas dentro dele foram retiradas.");
        }
        void DeletePicked()
        {
            if(pickedNote>=0) ChangeStudio(()=>studioMap.DeleteNote(pickedNote),"Batida excluída.");
            else if(pickedFree>=0) ChangeStudio(()=>studioMap.DeleteFree(pickedFree),"Trecho livre excluído.");
            else studioMessage="Clique em uma batida ou faixa livre para selecioná-la.";
        }
        void StudioHistory(bool forward)
        {
            if(!studioMap.History(forward)) return;
            dirty=true;confirmClear=confirmPublish=false;pickedNote=pickedFree=pendingFree=-1;ResetTicks();
            studioMessage=forward ? "Edição refeita." : "Edição desfeita.";
        }
        void LeaveStudio(){if(SaveStudioDraft()) OpenMusicMenu();}
        void SwitchStudio(int direction)
        {
            var choices=songs.Where(s=>s.Configured).ToArray();
            int next=(Array.FindIndex(choices,s=>s.Key==studioSong.Key)+direction+choices.Length)%choices.Length;
            OpenStudio(choices[next]);
        }
        void PublishStudio()
        {
            if(!studioMap.Playable){studioMessage="Marque pelo menos uma batida na camada Base.";return;}
            if(!confirmPublish){confirmPublish=true;studioMessage="Confirme para usar esta versão em Jogar por notas neste Mac.";return;}
            if(!SaveStudioDraft()) return;
            try {studioMap.Write(StudioMap.PathFor(records.Folder,studioSong,true));P.noteSong=studioSong.Key;records.Save();
                RefreshNoteList();confirmPublish=false;studioMessage="Mapa oficializado neste Mac. Ele já está selecionado em Jogar por notas.";}
            catch(Exception e){studioMessage=e.Message;}
        }
    }
}
