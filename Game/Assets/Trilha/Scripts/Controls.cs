using System;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace Trilha
{
    public enum Command
    {
        Left,
        Right,
        Jump,
        Duck,
        Brake,
        Pause,
        Rest,
        Lamp,
        Pulse
    }

    public static class Controls
    {
        public static readonly string[] Labels =
        {
            "Esquerda",
            "Direita",
            "Pular",
            "Abaixar",
            "Frear",
            "Pausar",
            "Recuperação",
            "Farol",
            "Disparo / escudo"
        };
        public static readonly string[] Keys =
        {
            "leftArrow",
            "rightArrow",
            "space",
            "downArrow",
            "leftShift",
            "escape",
            "r",
            "f",
            "c"
        };
        public static readonly string[] Pad =
        {
            "dpad/left",
            "dpad/right",
            "buttonSouth",
            "buttonEast",
            "leftTrigger",
            "start",
            "select",
            "buttonNorth",
            "buttonWest"
        };
        public static void Prepare(Profile p)
        {
            p.keys = Extend(p.keys, Keys);
            p.pad = Extend(p.pad, Pad);
        }

        static string[] Extend(string[] stored, string[] defaults)
        {
            if (stored != null && stored.Length == defaults.Length) return stored;
            var updated = (string[])defaults.Clone();
            if (stored != null) Array.Copy(stored, updated, Math.Min(stored.Length, updated.Length));
            return updated;
        }

        public static ButtonControl Key(Profile p, Command action) => Keyboard.current?.TryGetChildControl<ButtonControl>(p.keys[(int)action]);
        public static ButtonControl Button(Profile p, Command action) => Gamepad.current?.TryGetChildControl<ButtonControl>(p.pad[(int)action]);
        public static bool Press(Profile p, Command a) => Key(p, a)?.wasPressedThisFrame == true || Button(p, a)?.wasPressedThisFrame == true;
        public static bool Held(Profile p, Command a) => Key(p, a)?.isPressed == true || Button(p, a)?.isPressed == true;
        public static float Brake(Profile p) => Key(p, Command.Brake)?.isPressed == true ? 1 : Button(p, Command.Brake)?.ReadValue() ?? 0;
        public static string Friendly(string path)
        {
            switch (path)
            {
                case "leftArrow":
                    return "←";
                case "rightArrow":
                    return "→";
                case "downArrow":
                    return "↓";
                case "space":
                    return "Espaço";
                case "leftShift":
                    return "Shift";
                case "escape":
                    return "Esc";
                case "buttonSouth":
                    return "A";
                case "buttonEast":
                    return "B";
                case "buttonNorth":
                    return "Y";
                case "buttonWest":
                    return "X";
                case "leftTrigger":
                    return "LT";
                case "rightTrigger":
                    return "RT";
                case "start":
                    return "Menu";
                case "select":
                    return "View";
                case "dpad/left":
                    return "D-pad ←";
                case "dpad/right":
                    return "D-pad →";
                default:
                    return path.ToUpperInvariant();
            }
        }

        public static string Capture(bool gamepad)
        {
            if (!gamepad && Keyboard.current != null)
                foreach (var k in Keyboard.current.allKeys)
                    if (k.wasPressedThisFrame)
                        return k.name;
            if (gamepad && Gamepad.current != null)
                foreach (var c in Gamepad.current.allControls)
                    if (c is ButtonControl b && !b.synthetic && b.wasPressedThisFrame)
                        return c.path.Substring(Gamepad.current.path.Length + 1);
            return null;
        }
    }
}
