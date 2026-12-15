using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Trilha
{
    public sealed partial class TrailGame
    {
        // IMGUI can add and remove buttons between frames. Resolve the pending input
        // against this frame's Layout, before any button can fire during Repaint.
        readonly List<Rect> menuButtons = new List<Rect>(24);
        int selected, buttonIndex, moveX, moveY, menuStep;
        float? menuColumn;
        int buttonCount => menuButtons.Count;
        Rect? CurrentButton => selected < buttonCount ? menuButtons[selected] : (Rect?)null;
        Rect? previousButton, homeReturn, setupReturn, musicReturn, profilesButton;
        bool menuStickHeld, editingText;

        static int Cycle(int value, int step, int count) => (value + step + count) % count;

        void ChangeMenu(Page target)
        {
            if (page == Page.Home) homeReturn = CurrentButton;
            if (page == Page.Setup && target == Page.Controls) setupReturn = CurrentButton;
            if (page == Page.Music && target == Page.Profiles) musicReturn = CurrentButton;
            if (page == Page.Profiles && target == Page.ProfileEditor) profilesButton = CurrentButton;
            ResetMenu(target switch
            {
                Page.Home => homeReturn,
                Page.Setup when page == Page.Controls => setupReturn,
                Page.Music when page == Page.Profiles => musicReturn,
                Page.Profiles when page == Page.ProfileEditor => profilesButton,
                _ => null
            });
        }

        void ResetMenu(Rect? restore = null)
        {
            previousButton = restore;
            menuColumn = null;
            menuButtons.Clear();
            selected = moveX = moveY = menuStep = 0;
            pressed = editingText = false;
        }

        void ReadMenuDirection(Keyboard kb, Gamepad gp)
        {
            bool left = gp?.dpad.left.wasPressedThisFrame == true || (!editingText && kb?.leftArrowKey.wasPressedThisFrame == true);
            bool right = gp?.dpad.right.wasPressedThisFrame == true || (!editingText && kb?.rightArrowKey.wasPressedThisFrame == true);
            bool up = gp?.dpad.up.wasPressedThisFrame == true || kb?.upArrowKey.wasPressedThisFrame == true;
            bool down = gp?.dpad.down.wasPressedThisFrame == true || kb?.downArrowKey.wasPressedThisFrame == true;
            moveY = up == down ? 0 : up ? -1 : 1;
            moveX = moveY != 0 || left == right ? 0 : left ? -1 : 1;

            var stick = gp?.leftStick.ReadValue() ?? Vector2.zero;
            if (stick.sqrMagnitude < .3f * .3f) menuStickHeld = false;
            if (menuStickHeld || stick.sqrMagnitude < .6f * .6f) return;
            menuStickHeld = true;
            if (moveX != 0 || moveY != 0) return;
            if (Mathf.Abs(stick.x) > Mathf.Abs(stick.y)) moveX = stick.x > 0 ? 1 : -1;
            else moveY = stick.y > 0 ? -1 : 1;
        }

        int MenuButton(Rect bounds, string label)
        {
            int index = buttonIndex++;
            if (Event.current.type == EventType.Layout) menuButtons.Add(bounds);
#if TRILHA_CHECK || UNITY_EDITOR
            if (Event.current.type == EventType.Repaint && selected == index) checkedFocus = label;
#endif
            return index;
        }

        void BeginMenuLayout()
        {
            buttonIndex = 0;
            if (Event.current.type != EventType.Layout) return;
            previousButton = CurrentButton ?? previousButton;
            menuButtons.Clear();
        }

        void EndMenuLayout()
        {
            if (Event.current.type != EventType.Layout) return;
            int dx = moveX, dy = moveY;
            moveX = moveY = 0;
            if (buttonCount == 0) return;
            // Keep the same screen position when optional items appear above it.
            int same = previousButton.HasValue ? menuButtons.IndexOf(previousButton.Value) : -1;
            previousButton = null;
            selected = same >= 0 ? same : Mathf.Min(selected, buttonCount - 1);
            if (dx == 0 && dy == 0) return;
            if (editingText) GUI.FocusControl(null);

            // The outfit editor has two value selectors per garment. Left/right
            // edits each value, so up/down must still reach both selectors.
            if (page == Page.ProfileEditor && selected <= lastStepper)
            {
                if (dx != 0) { menuStep = dx; return; }
                if (selected + dy >= 0 && selected + dy <= lastStepper)
                {
                    selected += dy;
                    return;
                }
            }

            var from = menuButtons[selected].center;
            // Keep the column when crossing a full-width button such as "Perfil".
            if (dx != 0) menuColumn = null;
            else menuColumn ??= from.x;
            int next = -1;
            float distance = float.PositiveInfinity, across = float.PositiveInfinity;

            for (int i = 0; i < buttonCount; i++)
            {
                if (i == selected) continue;
                var delta = menuButtons[i].center - from;
                bool sameRow = Mathf.Abs(delta.y) < 1;
                if (sameRow != (dx != 0)) continue;
                float forward = dx != 0 ? delta.x * dx : delta.y * dy;
                float offset = Mathf.Abs(menuButtons[i].center.x - (menuColumn ?? from.x));
                if (forward <= 0 || forward > distance || (forward == distance && offset >= across)) continue;
                next = i;
                distance = forward;
                across = offset;
            }
            if (next >= 0) selected = next;
            else if (dy != 0)
            {
                selected = dy > 0 ? 0 : buttonCount - 1;
                menuColumn = null;
            }
            else menuStep = dx;
        }
    }
}
