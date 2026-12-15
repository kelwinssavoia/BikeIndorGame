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
        IEnumerator CheckBreu(Gamepad pad, Mouse mouse, string folder, bool serial)
        {
            void Check(bool ok,string what) {
                if(!ok) throw new InvalidOperationException("BREU / "+what);
            }
            IEnumerator Tap(GamepadButton k=GamepadButton.South)
            {
                InputSystem.QueueStateEvent(pad,new GamepadState().WithButton(k));
                yield return null;
                InputSystem.QueueStateEvent(pad,new GamepadState());
                yield return null;
                yield return null;
            }
            IEnumerator Capture(string name)
            {
                yield return null;
                yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(Path.Combine(folder,"breu-"+name+".png"));
                yield return new WaitForSecondsRealtime(.12f);
            }
            var up=GamepadButton.DpadUp;var down=GamepadButton.DpadDown;
            yield return new WaitForSecondsRealtime(.5f);
            yield return Tap(up);yield return Tap();
            Check(page==Page.Breu && bPage==BreuPage.Title,"menu");
            yield return Capture("titulo");
            yield return Tap(down);yield return Tap(down);yield return Tap(); // Diário bloqueado.
            Check(bPage==BreuPage.Options,"opções");
            yield return Tap(GamepadButton.East);
            Check(badlands.GetComponentsInChildren<MeshRenderer>().All(m=>m.sharedMaterial.shader.isSupported)
                && RenderSettings.skybox.shader.isSupported,"shader");
            if(serial){
                yield return Tap(down);yield return Tap();
                float until=Time.realtimeSinceStartup+12;
                while((!usb.Connected || Rhythm<60)&&Time.realtimeSinceStartup<until)yield return null;
                Check(breuUsb&&usb.Connected,"USB");
            }
            yield return Tap();Check(bPage==BreuPage.Route,"mapa");
            yield return Capture("mapa");
            yield return Tap();Check(bPage==BreuPage.Brief,"objetivo");
            yield return Tap();Check(bPage==BreuPage.Ready,"preparação");
            float deadline=Time.realtimeSinceStartup+12;
            while(bPage!=BreuPage.Ride&&Time.realtimeSinceStartup<deadline){
                if(bPage==BreuPage.Pause)LaunchBreu();
                if(!serial&&Rhythm<60)InputSystem.QueueDeltaStateEvent(mouse.scroll,new Vector2(0,(60-Rhythm)/P.sensitivity));
                yield return null;
            }
            Check(bPage==BreuPage.Ride,"início");
            if(serial){
                InputSystem.QueueStateEvent(pad,new GamepadState { rightTrigger=1 });
                InputSystem.QueueDeltaStateEvent(mouse.scroll,new Vector2(0,20));yield return null;yield return null;
                Check(Mathf.Abs(bRpm-65)<1 && sim.Rhythm==0,"exclusividade");
                File.WriteAllText(Path.Combine(folder,"cortar-sinal.txt"),"test");
                deadline=Time.realtimeSinceStartup+14;
                while(bPage!=BreuPage.Pause&&Time.realtimeSinceStartup<deadline)yield return null;
                Check(bPage==BreuPage.Pause && bReason.Contains("USB"),"perda de conexão");
                float clock=crossing.time;
                while((!usb.Connected||Rhythm<60)&&Time.realtimeSinceStartup<deadline)yield return null;
                Check(usb.Connected&&clock==crossing.time,"reconexão");
                yield return Tap();
                Check(bPage==BreuPage.Ready,"continuar USB");
                File.WriteAllText(Path.Combine(folder,"breu-usb.txt"),"PASS USB 65, perda, relógio, retorno");
                Application.Quit();yield break;
            }
            float started=Time.realtimeSinceStartup;
            int frames=0;
            while(Time.realtimeSinceStartup<started+5){
                frames++;
                yield return null;
            }
            yield return Capture("play");
            Check(crossing.distance>12,"movimento");
            yield return Tap(GamepadButton.Start);
            Check(bPage==BreuPage.Pause,"pausa");
            float at=crossing.distance;
            yield return new WaitForSecondsRealtime(.3f);
            Check(crossing.distance==at,"pausa sem avanço");
            var disk=new Records(records.Folder);
            Check(disk.Current.breuPractice.InTransit && disk.Current.breuPractice.current.distance==at,"disco");
            records=disk; SelectBreu();MapBreu();LaunchBreu();bReady=0;sim.Scroll(12,5);
            yield return null;yield return null;
            Check(crossing.distance>=at && bPage==BreuPage.Ride,"continuação");
            crossing.time=crossing.limit-.03f;sim=new SimPedal();
            yield return null;yield return null;yield return null;
            yield return Capture("frente");
            yield return new WaitForSecondsRealtime(1.9f);
            Check(bPage==BreuPage.Caught && !expedition.InTransit && expedition.chapter==0,"fracasso");
            yield return Tap();
            for(int k=0;k<BreuMap.Count;k++)
            {
                if(k>0){yield return Tap();yield return Tap();}
                Check(bPage==BreuPage.Ready&&crossing.link==k,"fase "+k);
                bReady=0;sim.Scroll(12,5);yield return null;yield return null;
                Check(bPage==BreuPage.Ride,"estrada "+k);
                for(int j=0;j<3;j++){
                    float position=crossing.Road.Length*(j==0?.22f:j==1?.48f:.85f);
                    while(crossing.distance<position&&!crossing.Over)AutoBreu(crossing);
                    Check(!crossing.Over,"ritmo "+k);
                    yield return Capture(k+"-"+j);
                    if(k==3&&j==1){
                        yield return Tap(GamepadButton.North);
                        Check(!crossing.lamp,"farol");
                        yield return Capture("escuro");
                        yield return Tap(GamepadButton.North);
                    }
                }
                while(!crossing.Over)AutoBreu(crossing);
                yield return null;yield return null;
                if(k==9){
                    Check(bPage==BreuPage.Wheel && expedition.AtWheel,"reserva final");
                    sim.Scroll(12,5);yield return new WaitForSecondsRealtime(.35f);
                    Check(expedition.turns>.1f,"giro parado");
                    yield return Tap(GamepadButton.Start);
                    records=new Records(records.Folder);
                    Check(expedition.turns>.1f && expedition.AtWheel,"retomada final");
                    MapBreu();expedition.turns=BreuSave.TurnGoal-.1f;sim.Scroll(12,5);
                    yield return new WaitForSecondsRealtime(.4f);
                }
                Check(bPage==BreuPage.Arrival&&expedition.chapter==k+1&&expedition.pending,"chegada "+k);
                int answer=int.Parse(script[k][10]);
                if(k<9){
                    if(answer==0)yield return Tap(down);
                    yield return Tap();
                    Check(breuHint&&expedition.pending,"segunda leitura");
                    yield return Tap(answer==0?up:down);
                }
                yield return Tap();
                Check(!expedition.pending,"leitura "+k);
            }
            Check(bPage==BreuPage.Finish,"desfecho");
            yield return Tap();
            Check(bPage==BreuPage.Route&&!crossing.story,"expedição");
            yield return Tap();yield return Tap();yield return Tap(GamepadButton.Start);
            Check(bPage==BreuPage.Pause,"expedição iniciada");
            yield return Tap(down);yield return Tap(down);yield return Tap();
            SelectBreu();
            diary=9;PageB(BreuPage.Diary);
            yield return null;yield return Tap(down);yield return Tap();
            Check(bPage==BreuPage.Finish&&expedition.endings==3,"diário");
            var final=new Records(records.Folder).Current;
            Check(final.breuPractice.Complete&&final.breuPractice.endings==3&&(final.breu==null||final.breu.chapter==0),"perfil");
            Go(Page.Home);yield return null;yield return null;
            Check(!badlands.activeSelf && trailScenery.activeSelf && Shader.GetGlobalFloat("_BreuDust")==0,"saída");
            Check(checkedFocus.Contains("BREU"),"foco no menu principal");
            yield return Tap(down);yield return Tap();Check(playing,"retorno à trilha");
            File.WriteAllText(Path.Combine(folder,"breu-check.txt"),$"PASS • {final.breuPractice.meters:0} m • {frames/5f:0.0} fps • {final.breuPractice.TapeCount} fitas");
            Application.Quit();
        }

        static void AutoBreu(BreuTrip t)
        {
            int steer=0;bool duck=false;
            if(t.next<t.Marks.Length){
                var mark=t.Marks[t.next];
                float seconds=(mark.At-t.distance)/Mathf.Max(1,t.speed);
                if(seconds<1.2f)steer=mark.Side;
                if(seconds<.44f&&mark.Kind==BreuEvent.Gap)t.Leap();
                duck=mark.Kind==BreuEvent.Cable&&seconds<.8f;
            }
            t.Tick(1f/120,t.comfort,steer,0,duck);
        }
    }
}
#endif
