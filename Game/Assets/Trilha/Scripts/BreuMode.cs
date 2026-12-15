using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Trilha
{
    enum BreuPage { Title, Route, Brief, Ready, Ride, Pause, Caught, Arrival, Diary, Finish, Options, Wheel, Front }
    public sealed partial class TrailGame
    {
        BreuSave expedition => breuUsb ? (P.breu ??= new BreuSave()) : (P.breuPractice ??= new BreuSave());
        bool breuUsb, breuHint;
        GameObject badlands;
        BreuLandscape landscape;
        BreuAtmosphere sky;
        BreuPage bPage;
        BreuTrip crossing, poster, wheelView;
        int departure, diary, outro;
        float bReady, bAutosave, bRpm, bClose;
        string[][] script;
        string bReason;
        float oldFar;

        void OpenBreu()
        {
            if(!badlands){
                badlands=new GameObject("BREU");
                badlands.transform.SetParent(transform,false);
                landscape=new BreuLandscape(badlands.transform);
                sky=new BreuAtmosphere(badlands);
                poster=new BreuTrip(0,false,false,false,60,false){ distance=41, lamp=false };
                wheelView=new BreuTrip(0,true,false,false,60,false){ distance=0, lamp=false };
                string file=Resources.Load<TextAsset>("Breu/Frequencia").text.Replace("\r","");
                script=Array.ConvertAll(file.Trim().Split(new[]{"\n%\n"},StringSplitOptions.None),s=>s.Split('\n'));
                BreuChart();
            }
            oldFar=cam.farClipPlane;cam.farClipPlane=490;
            breuUsb=P.usb;
            trailScenery.SetActive(false);
            if(rearCamera)rearCamera.enabled=false;
            visorSurface.enabled=false;
            badlands.SetActive(true); sky.Begin();
            usb.Stream.PedalPulse+=BreuTurn;
            cyclist.Restore();
            Go(Page.Breu);SelectBreu();
        }
        void LeaveBreu()
        {
            usb.Stream.PedalPulse-=BreuTurn;
            records.Save();
            badlands.SetActive(false);sky.Leave();cam.farClipPlane=oldFar;
            visorSurface.enabled=false;trailScenery.SetActive(true);
            sounds.Air(false,0,0,0);
        }
        void PageB(BreuPage next)
        {
            bPage=next;ResetMenu();breuHint=false;
        }
        void SelectBreu()
        {
            var save=expedition;
            departure=save.Complete ? BreuMap.Exits(save.Station)[0] : save.chapter;
            if(save.InTransit) departure=save.current.link;
            PlanBreu();
            PageB(BreuPage.Title);
        }
        void PlanBreu()
        {
            var s=expedition;
            crossing=s.InTransit ? s.current : new BreuTrip(departure,s.scenic,BreuMap.From[departure]!=s.Station,!s.Complete,P.comfort,s.extraTime);
        }
        void MapBreu()
        {
            if(expedition.AtWheel){ BeginWheel();return; }
            if(expedition.pending){ diary=expedition.chapter-1;PageB(BreuPage.Arrival);return; }
            PlanBreu();PageB(BreuPage.Route);
        }
        void LaunchBreu()
        {
            if(breuUsb&&!usb.Connected) return;
            if(!expedition.InTransit) expedition.current=crossing;
            crossing=expedition.current;
            bReady=3;bAutosave=crossing.time+15;accumulator=0;
            sim=new SimPedal();sensorGeneration=usb.Stream.Generation;
            sky.Reset();records.Save();bRpm=0;
            PageB(BreuPage.Ready);
        }
        void PauseBreu(string reason)
        {
            if(bPage==BreuPage.Wheel){records.Save();SelectBreu();return;}
            if(bPage!=BreuPage.Ride && bPage!=BreuPage.Ready)return;
            bReason=reason;PageB(BreuPage.Pause);
            sounds.Air(false,0,0,0);records.Save();
        }
        void BackBreu()
        {
            switch(bPage){
                case BreuPage.Title:Go(Page.Home);break;
                case BreuPage.Pause:LaunchBreu();break;
                case BreuPage.Brief:MapBreu();break;
                default:SelectBreu();break;
            }
        }
        void ResolveBreu(int choice)
        {
            int correct=int.Parse(script[diary][10]);
            if(correct!=2&&choice!=correct){breuHint=true;Sound(Cue.Stop);return;}
            var s=expedition;s.pending=false;
            if(choice==1)s.choices|=1<<diary;
            if(correct==2)
            {
                outro=choice;s.endings|=1<<choice;
                PageB(BreuPage.Finish);
            }
            else {SelectBreu();MapBreu();}
            records.Save();Sound(Cue.Clear);
        }
        void EndBreu()
        {
            if(crossing.failed){
                expedition.current=null;
                bClose=0;bRpm=0;crossing.speed=0;sky.CloseFront();
                PageB(BreuPage.Front);Sound(Cue.Burst);
            }else{
                expedition.Dock(crossing);diary=crossing.link;
                if(expedition.AtWheel)BeginWheel();else PageB(BreuPage.Arrival);
                Sound(Cue.Record);
            }
            records.Save();
        }

        void BreuTurn(double stamp)
        {
            if(page==Page.Breu && bPage==BreuPage.Wheel && breuUsb)
                expedition.turns+=1f/Mathf.Max(1,P.pulses);
        }
        void BeginWheel()
        {
            diary=9;bRpm=0;sim=new SimPedal();bAutosave=expedition.turns+4;
            PageB(BreuPage.Wheel);sky.Reset();
        }
        void SpinBreu(float dt)
        {
            if(Controls.Press(P,Command.Pause)||Controls.Press(P,Command.Rest)){
                PauseBreu("");return;
            }
            var s=expedition;
            ReadSimPedal();bRpm=Rhythm;
            if(!breuUsb){
                if(SimTrigger)bRpm=Mathf.Max(bRpm,(Gamepad.current?.rightTrigger.ReadValue()??0)*120);
                s.turns+=bRpm*dt/60;
            }
            if(!s.AtWheel){
                s.turns=BreuSave.TurnGoal;
                PageB(BreuPage.Arrival);Sound(Cue.Record);records.Save();
            }else if(s.turns>=bAutosave){
                bAutosave=s.turns+4;records.Save();Sound(Cue.Clear);
            }
        }

        void UpdateBreu(float dt)
        {
            bool riding=bPage==BreuPage.Ride||bPage==BreuPage.Ready;
            float elapsed=0;
            bool brake=false;
            if(bPage==BreuPage.Front){
                elapsed=Mathf.Min(.1f,dt);
                bClose+=elapsed;
                if(bClose>=1.65f)PageB(BreuPage.Caught);
            }
            else if(bPage==BreuPage.Wheel){
                elapsed=breuUsb&&!usb.Connected?0:Mathf.Min(dt,.15f);
                SpinBreu(elapsed);
            }
            else if(!riding){
                MenuInput();
                if(page!=Page.Breu)return;
            }
            else if(breuUsb&&(!usb.Connected||usb.Stream.Generation!=sensorGeneration))
                PauseBreu("O sensor USB perdeu o sinal. Reconecte para continuar.");
            else if(Controls.Press(P,Command.Pause)||Controls.Press(P,Command.Rest))
                PauseBreu("Tempo e distância congelados.");
            else
            {
                ReadSimPedal();
                var pad=Gamepad.current;
                bRpm=Rhythm;
                if(!breuUsb&&SimTrigger) bRpm=Mathf.Max(bRpm,(pad?.rightTrigger.ReadValue()??0)*120);
                if(Controls.Press(P,Command.Lamp)) crossing.lamp=!crossing.lamp;
                if(bPage==BreuPage.Ready){
                    if(bReady>0) bReady=Mathf.Max(0,bReady-dt);
                    if(bReady<=0 && bRpm>0){PageB(BreuPage.Ride);Sound(Cue.Start);}
                }
                else
                {
                    float steer=pad?.leftStick.ReadValue().x??0;
                    if(Controls.Held(P,Command.Left)) steer=-1;
                    if(Controls.Held(P,Command.Right)) steer=1;
                    bool duck=Controls.Held(P,Command.Duck)||(pad?.leftStick.ReadValue().y??0)<-.65f;
                    float pressure=Controls.Brake(P);
                    brake=pressure>.15f;
                    if(Controls.Press(P,Command.Jump)) crossing.Leap();
                    int hits=crossing.hits, caches=crossing.caches;
                    bool tape=crossing.tape;
                    float before=crossing.time;
                    const float step=1f/120;
                    accumulator+=Mathf.Min(dt,.25f);
                    while(accumulator>=step){
                        crossing.Tick(step,bRpm,steer,pressure,duck);
                        accumulator-=step;
                    }
                    elapsed=crossing.time-before;
                    if(hits<crossing.hits) Sound(Cue.Impact);
                    if(caches<crossing.caches||tape!=crossing.tape)Sound(Cue.Clear);
                    if(crossing.Over)EndBreu();
                    else if(crossing.time>=bAutosave){bAutosave+=15;records.Save();}
                }
            }

            bool preview=bPage==BreuPage.Title||bPage==BreuPage.Route||bPage==BreuPage.Options||bPage==BreuPage.Diary;
            if(preview || bPage==BreuPage.Finish)elapsed=Mathf.Min(dt,.1f);
            bool wheel=bPage==BreuPage.Wheel || bPage==BreuPage.Finish || (bPage==BreuPage.Arrival && expedition.pending && expedition.Complete);
            var trip=preview?poster:wheel?wheelView:crossing;
            landscape.Show(trip);
            cyclist.DrawBreu(trip,preview || bPage==BreuPage.Finish?0:bRpm,elapsed,brake);
            var road=trip.Road;
            float d=trip.distance,flow=Mathf.InverseLerp(0,14,trip.speed);
            var loc=road.Point(d-4.48f,.81f*trip.side+.44f,2.27f-.32f*flow+.32f*trip.Height);
            var aim=road.Point(d+8,.48f*trip.side,.88f);
            cam.fieldOfView=58+flow*10;
            if(preview){
                loc=road.Point(d-3.08f,-1.94f,1.28f+.12f*Mathf.Sin(sky.Clock*.21f));
                aim=road.Point(d+4.3f,-1.03f,1.46f);
                cam.fieldOfView=46;
            }
            else if(wheel){
                float ratio=expedition.turns/BreuSave.TurnGoal;
                loc=road.Point(-2.48f-ratio*1.2f,-2.12f,.96f+ratio*.66f);
                aim=road.Point(1,-.63f,1.31f);
            }
            else if(trip.stumble>2.96f && !expedition.calm)
                loc+=Vector3.up*(Mathf.Sin(trip.stumble*49)*.052f);
            cam.transform.SetPositionAndRotation(loc,Quaternion.LookRotation(aim-loc));
            sky.Draw(trip,cyclist,cam,elapsed,wheel?expedition.turns/BreuSave.TurnGoal:-1,P.muted,expedition.calm);
            bool live=bPage==BreuPage.Ride || bPage==BreuPage.Front;
            visorSurface.enabled=live && sky.Rain>.08f;
            if(visorSurface.enabled){
                visor.SetFloat("_Travel",d);
                visor.SetVector("_RideGlass",new Vector4(sky.Rain*.68f,flow*.32f,sky.Clock,cam.aspect));
            }
            sounds.Air(live&&!P.muted,trip.speed,Mathf.InverseLerp(.72f,1,trip.Front),elapsed);
        }
    }
}
