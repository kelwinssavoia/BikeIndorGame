#if TRILHA_CHECK || UNITY_EDITOR
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using static UnityEngine.InputSystem.LowLevel.GamepadButton;

namespace Trilha
{
    public sealed partial class TrailGame
    {
        string checkedFocus;

        IEnumerator CheckMenu(Gamepad pad)
        {
            void Check(bool ok, string expected)
            {
                if (ok) return;
                Debug.LogError($"Menu: esperado {expected}, foco em {checkedFocus} ({page})");
                Application.Quit(1);
                throw new InvalidOperationException("Ordem do menu");
            }

            IEnumerator Tap(GamepadButton button, string expected)
            {
                checkedFocus = null;
                yield return MenuTap(pad, button);
                Check(checkedFocus != null && checkedFocus.StartsWith(expected, StringComparison.Ordinal), expected);
            }

            yield return new WaitForSecondsRealtime(.5f);
            yield return Tap(DpadDown, "Circuito Neon");
            yield return Tap(South, "Adiantar 10 ms");
            yield return Tap(DpadRight, "Atrasar 10 ms");
            Check(P.noteDelayMs == 0, "navegar sem alterar sincronia");
            yield return Tap(South, "Atrasar 10 ms");
            Check(P.noteDelayMs == 10, "um único ajuste");
            yield return Tap(DpadDown, "Perfil ·");
            yield return Tap(DpadDown, "Jogar por notas");
            yield return Tap(DpadUp, "Perfil ·");
            yield return Tap(DpadUp, "Atrasar 10 ms");
            yield return Tap(DpadDown, "Perfil ·");
            yield return Tap(South, P.name);
            yield return Tap(East, "Perfil ·");
            yield return Tap(DpadDown, "Ritmo médio");
            yield return Tap(DpadRight, "Jogar por notas");
            yield return Tap(DpadDown, "Adiantar 10 ms");
            yield return Tap(DpadUp, "Jogar por notas");
            yield return Tap(DpadLeft, "Ritmo médio");
            yield return Tap(DpadLeft, "Voltar");
            yield return Tap(East, "Circuito Neon");

            yield return Tap(South, "Adiantar 10 ms");
            Check(buttonCount == 6 && P.noteDelayMs == 10, "apenas os dois modos de Blue e a sincronia salva");
            // A diagonal tilt and a held stick must move the focus only once.
            InputSystem.QueueStateEvent(pad, new GamepadState { leftStick = new Vector2(.5f, -.8f) });
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(pad, new GamepadState { leftStick = Vector2.right });
            yield return null;
            InputSystem.QueueStateEvent(pad, new GamepadState());
            yield return null;
            Check(checkedFocus.StartsWith("Perfil"), "um passo por inclinação");
            yield return Tap(DpadDown, "Ritmo médio");
            InputSystem.QueueStateEvent(pad, new GamepadState { leftStick = Vector2.right });
            yield return null;
            InputSystem.QueueStateEvent(pad, new GamepadState());
            yield return null;
            Check(checkedFocus == "Jogar por notas", "analógico horizontal");
            yield return MenuTap(pad, South);
            Check(page == Page.Neon && neonPlay == NeonPlay.Notes, "início por notas");
            yield return Tap(GamepadButton.Start, "Continuar");
            yield return Tap(DpadDown, "Encerrar e salvar");
            yield return Tap(South, "Pedalar de novo");
            yield return Tap(DpadDown, "Voltar ao menu");
            yield return Tap(South, "Circuito Neon");

            yield return Tap(DpadDown, "Aventura");
            yield return Tap(DpadDown, "Corrida");
            yield return Tap(DpadDown, "Configurar trilha");
            yield return Tap(South, "Desafio de recorde");
            yield return Tap(DpadDown, "Passeio");
            yield return Tap(DpadLeft, "Intenso");
            yield return Tap(DpadRight, "Passeio");
            yield return Tap(DpadUp, "Desafio de recorde");
            yield return Tap(DpadUp, "Iniciar tentativa");
            yield return Tap(DpadLeft, "Voltar");
            yield return Tap(DpadUp, "Editar comandos");
            yield return Tap(South, "Teclado");
            yield return Tap(DpadRight, "Controle");
            yield return Tap(East, "Editar comandos");
            yield return Tap(East, "Configurar trilha");
            yield return Tap(DpadDown, "Perfis");
            yield return Tap(DpadDown, "Histórico");
            yield return Tap(South, "Meu histórico");
            yield return Tap(DpadRight, "Ranking local");
            yield return Tap(South, "Ranking local");
            yield return Tap(DpadDown, "Neon");
            yield return Tap(East, "Histórico");
            Debug.Log("PASS menu");
            Application.Quit();
        }
    }
}
#endif
