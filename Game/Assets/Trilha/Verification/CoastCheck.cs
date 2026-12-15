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
        IEnumerator CheckCoast(Gamepad pad, Mouse mouse, string folder, bool serial)
        {
            IEnumerator Press(GamepadButton key)
            {
                InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(key));
                yield return null;
                InputSystem.QueueStateEvent(pad, new GamepadState());
                yield return null;
            }
            void Assert(bool ok, string msg)
            {
                if (!ok) throw new InvalidOperationException("Costa do Farol: " + msg);
            }
            void Shot(string file) => ScreenCapture.CaptureScreenshot(Path.Combine(folder, "farol-" + file + ".png"));
            yield return new WaitForSecondsRealtime(1.4f);
            Shot("inicio");
            for (int i=0; i<3; i++) yield return Press(GamepadButton.DpadDown);
            yield return Press(GamepadButton.South);
            yield return new WaitForSecondsRealtime(.45f);
            Assert(page == Page.Coast && !trailScenery.activeSelf && island.activeSelf, "Menu");
            yield return Press(GamepadButton.DpadLeft);
            Assert(coastLevel == CoastRace.LevelCount - 1 && checkedFocus.StartsWith("Largar"), "Acesso direto ao Expert");
            Shot("expert");
            yield return Press(GamepadButton.South);
            Assert(race != null && race.Level == coastLevel && race.Laps == 5, "Largada no Expert");
            yield return Press(GamepadButton.Start);
            yield return Press(GamepadButton.DpadDown);
            yield return Press(GamepadButton.South);
            Assert(race == null && records.Data.results.Count == 0, "Abandono no Expert");
            yield return Press(GamepadButton.DpadRight);
            Assert(coastLevel == 0, "Volta ao Fácil");
            if (serial)
            {
                yield return Press(GamepadButton.DpadDown);
                yield return Press(GamepadButton.South);
                float deadline = Time.realtimeSinceStartup + 10;
                while ((!usb.Connected || Rhythm < 60) && Time.realtimeSinceStartup < deadline) yield return null;
                Assert(coastUsb && usb.Connected, "Conexão");
                if (!checkedFocus.StartsWith("Largar")) yield return Press(GamepadButton.DpadUp);
            }
            Shot("menu");
            yield return new WaitForSecondsRealtime(.4f);
            yield return Press(GamepadButton.South);
            Assert(race != null && race.State == Stage.Ready, "Largada");
            Assert(island.GetComponentsInChildren<MeshRenderer>().All(m => m.sharedMaterial.shader.isSupported), "Shader");
            int captured = 0;
            float[] stations = { 0, 17, 52, 115, 210, 282, 322, 396, 457, 510, 593 };
            float timeout = Time.realtimeSinceStartup + 125;
            bool pause = false, steered = false, vacuo = false, disconnected = false, grid = false;
            int best = race.Player.Place;
            while (race.State != Stage.Finished && Time.realtimeSinceStartup < timeout)
            {
                var p = race.Player;
                if (race.State == Stage.Paused && race.Reason.Contains("foco")) ResumeCoast();
                if (serial && race.State == Stage.Paused && race.Reason.Contains("USB"))
                {
                    float at = race.Clock;
                    while ((!usb.Connected || Rhythm < 60) && Time.realtimeSinceStartup < timeout) yield return null;
                    Assert(at == race.Clock && usb.Connected, "Reconexão USB");
                    yield return null;
                    Assert(checkedFocus.StartsWith("Retomar"), "Foco na retomada após reconexão");
                    disconnected = true;
                    yield return Press(GamepadButton.South);
                    Assert(race != null && race.State == Stage.Ready, "Retomada pelo controle após reconexão");
                }
                if (race.State == Stage.Ready)
                {
                    if (serial) InputSystem.QueueDeltaStateEvent(mouse.scroll, new Vector2(0,20));
                    else if (Rhythm < 60) InputSystem.QueueDeltaStateEvent(mouse.scroll,new Vector2(0,(60-Rhythm)/P.sensitivity));
                    if (!grid && race.Countdown < 1.7f) { Shot("grid"); grid = true; }
                }
                if (race.State == Stage.Riding)
                {
                    if (serial) Assert(sim.Rhythm == 0 && Mathf.Abs(p.Rpm - 65) < 1, "Pedalada USB");
                    if (captured < stations.Length && p.Distance >= stations[captured])
                    {
                        Shot(stations[captured].ToString("0"));
                        captured++;
                    }
                    if (p.Distance > 60 && !pause)
                    {
                        yield return Press(GamepadButton.Start);
                        Assert(race.State == Stage.Paused, "Pausa pelo controle");
                        float at = race.Clock;
                        Shot("pausa");
                        yield return new WaitForSecondsRealtime(.4f);
                        Assert(at == race.Clock, "Tempo parado");
                        yield return Press(GamepadButton.South);
                        Assert(race.State == Stage.Ready, "Retomada");
                        pause = true;
                    }
                    steered |= Mathf.Abs(p.Side) > 1;
                    vacuo |= p.Drafting;
                    best = Mathf.Min(best,p.Place);
                }
                float side = 1.25f*Mathf.Sin(p.Distance*.07f);
                foreach (var b in race.Field)
                {
                    if (p == b || b.Finish > 0) continue;
                    float gap = coast.Gap(p.Distance,b.Distance);
                    if (gap >= -2 && gap < 9 && Mathf.Abs(b.Side-p.Side) < 1.8f)
                        side = b.Side + (b.Side > p.Side ? -2 : 2);
                }
                float steer = Mathf.Clamp((.22f*coast.Bend(p.Distance+1)*p.Speed+(side-p.Side)*.24f-p.Yaw*.6f)/.54f,-1,1);
                var input = new GamepadState
                {
                    leftStick = new Vector2(steer*.8f+Mathf.Sign(steer)*.125f,0),
                    rightTrigger = serial ? 1 : 65f / Ride.MaxRhythm
                };
                InputSystem.QueueStateEvent(pad,input);
                yield return null;
            }
            Assert(pause && steered && race.Qualified && best < 6 && captured == stations.Length, "Volta ou colocação");
            Assert(!serial || disconnected, "Pausa USB ausente");
            var file = new Records(records.Folder);
            Assert(file.RaceLevel(serial) == 1 && file.RaceLevel(!serial) == 0 && file.Data.results.Single().racePlace == race.Player.Place, "Progresso por entrada");
            var result = file.Data.results.Single();
            Shot("resultado");
            yield return new WaitForSecondsRealtime(.5f);
            yield return Press(GamepadButton.South);
            Assert(race == null && coastLevel == 1,"Próximo nível");
            yield return Press(GamepadButton.South);
            Assert(race.Laps == 2, "Duas voltas");
            yield return Press(GamepadButton.Start);
            yield return Press(GamepadButton.DpadDown);
            yield return Press(GamepadButton.South);
            Assert(race == null && records.Data.results.Count == 1, "Abandono");
            yield return Press(GamepadButton.East);
            Assert(page == Page.Home && !island.activeSelf && trailScenery.activeSelf, "Retorno");
            Assert(checkedFocus.Contains("Costa do Farol"), "Foco no menu principal");
            for (int i=0; i<3; i++) yield return Press(GamepadButton.DpadUp);
            yield return Press(GamepadButton.South);
            Assert(playing && ride.Story == null, "Trilha");
            File.WriteAllText(Path.Combine(folder, serial ? "farol-usb.txt" : "farol-sim.txt"),
                $"PASS: Expert direto, Fácil em {result.racePlace}º lugar, {result.seconds:0.00} s, vácuo {vacuo}, pausa, avanço ao Médio, abandono e retorno à trilha.");
            Application.Quit();
        }
    }
}
#endif
