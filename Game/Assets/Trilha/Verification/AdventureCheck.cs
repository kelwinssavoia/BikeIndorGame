#if TRILHA_CHECK || UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Trilha
{
    public sealed partial class TrailGame
    {
        IEnumerator CheckAdventure(Gamepad pad, Mouse mouse, string folder, bool serial)
        {
            IEnumerator Press(GamepadButton button)
            {
                InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(button));
                yield return null;
                InputSystem.QueueStateEvent(pad, new GamepadState());
                yield return null;
            }
            void Capture(string name) => ScreenCapture.CaptureScreenshot(Path.Combine(folder, "rota-" + name + ".png"));
            yield return new WaitForSecondsRealtime(.6f);
            yield return Press(GamepadButton.DpadDown);
            yield return Press(GamepadButton.DpadDown);
            yield return Press(GamepadButton.South);
            if (page != Page.Adventure || storySim) throw new InvalidOperationException("Aventura não abriu em USB");
            if (serial)
            {
                float timeout = Time.realtimeSinceStartup + 8;
                while ((!usb.Connected || Rhythm < 60) && Time.realtimeSinceStartup < timeout) yield return null;
                if (!usb.Connected) throw new InvalidOperationException("Sensor ausente");
            }
            else
            {
                if (usb.Connected) yield return Press(GamepadButton.DpadDown);
                yield return Press(GamepadButton.South);
                if (!storySim) throw new InvalidOperationException("Treino inacessível");
            }
            yield return new WaitForSecondsRealtime(.6f);
            Capture("mapa");
            yield return Press(GamepadButton.South);
            if (!playing || ride.Story == null) throw new InvalidOperationException("Largada não iniciou");
            var run = ride.Story;
            int frame = 0;
            bool shot = false, mirrorShot = false, alert = false, savedWave = false;
            float limit = Time.realtimeSinceStartup + 85;
            while (ride.State != Stage.Finished && Time.realtimeSinceStartup < limit)
            {
                var state = new GamepadState();
                if (ride.State == Stage.Ready && (serial || Rhythm < 65))
                    InputSystem.QueueDeltaStateEvent(mouse.scroll, new Vector2(0, serial ? -10 : (65 - Rhythm) / P.sensitivity));
                if (ride.State == Stage.Paused && ride.Reason.Contains("foco")) Resume();
                if (ride.State == Stage.Riding)
                {
                    if (serial && (sim.Rhythm != 0 || Mathf.Abs(Rhythm - 65) > .5f))
                        throw new InvalidOperationException("A velocidade deve vir só do USB");
                    int lane = ride.Lane;
                    if (run.Passed == 1 && !savedWave)
                    {
                        var p = new Records(records.Folder).Current;
                        if ((serial ? p.adventure : p.adventurePractice).checkpoint != 1)
                            throw new InvalidOperationException("Ponto de retorno ausente");
                        savedWave = true;
                    }
                    if (run.Fighting)
                    {
                        if (run.Enemy.Escape)
                        {
                            if (run.Targeted && run.AttackIn < .9f) state = state.WithButton(GamepadButton.West);
                            if (run.Shield && run.AttackIn < .42f && !mirrorShot && rearCamera && rearCamera.enabled)
                            {
                                Capture("fuga");
                                mirrorShot = true;
                            }
                        }
                        else
                        {
                            lane = run.Lane;
                            if (run.Aligned(ride.Side)) state = state.WithButton(GamepadButton.West);
                            if (!shot && run.Hits > 0 && run.Pulses.Count > 0 && run.Pulses[0].Travel > 6)
                            {
                                Capture("disparo");
                                shot = true;
                            }
                            if (!alert && run.Targeted)
                            {
                                Capture("alerta");
                                alert = true;
                            }
                        }
                    }
                    else
                    {
                        var s = ride.Course.Ahead(ride.Distance);
                        if (s.Kind == Challenge.Holes) lane = s.SafeLane;
                        if (s.Kind == Challenge.Footbridge) state = state.WithButton(GamepadButton.East);
                    }
                    if (ride.Lane != lane && frame++ % 2 == 0)
                        state = state.WithButton(lane < ride.Lane ? GamepadButton.DpadLeft : GamepadButton.DpadRight);
                }
                InputSystem.QueueStateEvent(pad, state);
                yield return null;
            }
            if (!run.Complete || !shot || !mirrorShot || run.Blocks == 0 || !savedWave)
                throw new InvalidOperationException($"Confronto incompleto {ride.Reason}, {run.Hits} acertos, {run.Blocks} bloqueios, {ride.Distance} m");
            yield return null;
            Capture("resultado");
            yield return new WaitForSecondsRealtime(.2f);
            yield return Press(GamepadButton.South);
            if (page != Page.Adventure || chapterIndex != 1 || Progress.completed != 1 || records.Data.results.Count > 0)
                throw new InvalidOperationException("Próxima fase ou histórico");
            yield return Press(GamepadButton.East);
            if (page != Page.Home || ride.Story != null) throw new InvalidOperationException("Saída da aventura");
            File.WriteAllText(Path.Combine(folder, serial ? "rota-usb.txt" : "rota-treino.txt"),
                $"PASS: menu, {(serial ? "USB" : "scroll")}, {run.Hits} acertos, {run.Blocks} bloqueios, retrovisor, retomada, desbloqueio e saída.");
            Application.Quit();
        }
    }
}
#endif
