using UnityEngine;
using UnityEngine.InputSystem;

namespace HotMitts
{
    public enum Act { Jump, Use, Toot, Flash, Fire, Hug, Quilt, Pause, Home, Drop, Count }

    /// <summary>What the player wants, from keyboard and mouse, gamepad or touch. The touch buttons write into Touch*.</summary>
    public static class Controls
    {
        public enum Kind { Keys, Pad, Touch }
        public static Kind Now = Kind.Keys; public static Vector2 Move, Turn; public static bool Punch, Run, PunchDown; static readonly bool[] down = new bool[(int)Act.Count], held = new bool[(int)Act.Count];
        // written by the touch layer and by the autopilot
        public static Vector2 TouchMove, TouchTurn; public static bool TouchPunch, TouchRun; public static readonly bool[] TouchHeld = new bool[(int)Act.Count]; static readonly bool[] touchWas = new bool[(int)Act.Count]; static bool punchWas, oldEnter, oldClick;
        public static bool Robot; public static float Sensitivity = 1; public static bool InvertY; public static bool Locked; /// <summary>A browser keeps the pointer to itself until somebody clicks.</summary>
        public static bool WantLock;

        public static bool Down(Act a) => down[(int)a]; public static bool Held(Act a) => held[(int)a];
        public static string Key(Act a) => Now == Kind.Pad ? a switch { Act.Jump => "A", Act.Use => "X", Act.Toot => "Y", Act.Flash => "LB", Act.Fire => "RB", Act.Hug => "X", Act.Quilt => "View", Act.Pause => "Menu", Act.Home => "Down", _ => "B" } : a switch { Act.Jump => "Space", Act.Use or Act.Hug => Letter(Keyboard.current?.eKey, "E"), Act.Toot => Letter(Keyboard.current?.fKey, "F"), Act.Flash => Letter(Keyboard.current?.qKey, "Q"), Act.Fire => Letter(Keyboard.current?.rKey, "R"), Act.Quilt => "Tab", Act.Pause => "Esc", Act.Home => Letter(Keyboard.current?.tKey, "T"), _ => Letter(Keyboard.current?.xKey, "X") };
        /// <summary>What is printed on a key: keys are read by their place, and a French keyboard has an A where others have the Q. Browsers do not tell.</summary>
        static string Letter(InputControl key, string plain) { var s = key?.displayName; return s != null && s.Length == 1 && (s[0] | 32) is >= 'a' and <= 'z' ? s.ToUpperInvariant() : plain; }
        /// <summary>The keys to walk with: W A S D.</summary>
        public static string Walk { get { var k = Keyboard.current; return $"{Letter(k?.wKey, "W")} {Letter(k?.aKey, "A")} {Letter(k?.sKey, "S")} {Letter(k?.dKey, "D")}"; } }
        /// <summary>The key as a word in a sentence. Fingers have no keys, only buttons with pictures.</summary>
        public static string Name(Act a) => Now != Kind.Touch ? Key(a) : a switch { Act.Jump => "the jump button", Act.Use => "the hand button", Act.Toot => "the whistle button", Act.Flash => "the boil button", Act.Fire => "the fire button", Act.Quilt => "the quilt button", Act.Home => "the home button", Act.Hug => "the hug button", _ => "the button" };

        public static void Read(float dt)
        {
            var k = Keyboard.current; var m = Mouse.current; var g = Gamepad.current; Move = Vector2.zero; Turn = Vector2.zero; Punch = Run = false; for (int i = 0; i < down.Length; i++) { down[i] = false; held[i] = false; }
            bool Do(Act a, bool press, bool hold) { if (press) down[(int)a] = true; if (hold) held[(int)a] = true; return press; }
            if (k != null && !Robot)
            {
                Vector2 v = default; if (k.wKey.isPressed || k.upArrowKey.isPressed) v.y++; if (k.sKey.isPressed || k.downArrowKey.isPressed) v.y--; if (k.aKey.isPressed || k.leftArrowKey.isPressed) v.x--; if (k.dKey.isPressed || k.rightArrowKey.isPressed) v.x++; if (v != default) { Move = v.normalized; Now = Kind.Keys; }
                Run |= k.leftShiftKey.isPressed || k.rightShiftKey.isPressed; if (!k.enterKey.isPressed) oldEnter = false; else if (!oldEnter) Punch = true; bool any = k.anyKey.wasPressedThisFrame; if (any) Now = Kind.Keys;
                Do(Act.Jump, k.spaceKey.wasPressedThisFrame, k.spaceKey.isPressed); Do(Act.Use, k.eKey.wasPressedThisFrame, k.eKey.isPressed); Do(Act.Toot, k.fKey.wasPressedThisFrame, k.fKey.isPressed); Do(Act.Flash, k.qKey.wasPressedThisFrame, k.qKey.isPressed); Do(Act.Fire, k.rKey.wasPressedThisFrame, k.rKey.isPressed); Do(Act.Quilt, k.tabKey.wasPressedThisFrame || k.bKey.wasPressedThisFrame, false); Do(Act.Pause, k.escapeKey.wasPressedThisFrame || k.pKey.wasPressedThisFrame, false); Do(Act.Home, k.tKey.wasPressedThisFrame, k.tKey.isPressed); Do(Act.Drop, k.xKey.wasPressedThisFrame, k.xKey.isPressed);
            }
            if (m != null && !Robot && Now != Kind.Touch)
            {
                if (!Locked) oldClick = true; if (!m.leftButton.isPressed) oldClick = false; Locked = Cursor.lockState == CursorLockMode.Locked && !WantLock; if (Locked || m.rightButton.isPressed) { var d = m.delta.ReadValue(); Turn += Vector2.ClampMagnitude(d, 400) * .085f; }
                if (Locked) { Punch |= m.leftButton.isPressed && !oldClick; Do(Act.Fire, m.rightButton.wasPressedThisFrame, m.rightButton.isPressed); Do(Act.Toot, m.middleButton.wasPressedThisFrame, m.middleButton.isPressed); }
            }
            if (g != null && !Robot)
            {
                var v = g.leftStick.ReadValue(); if (v.sqrMagnitude > .03f) { Move = Vector2.ClampMagnitude(v, 1); Now = Kind.Pad; } var r = g.rightStick.ReadValue(); if (r.sqrMagnitude > .02f) { Turn += r * r.magnitude * 190 * dt; Now = Kind.Pad; }
                if (g.rightTrigger.ReadValue() > .35f) { Punch = true; Now = Kind.Pad; } if (g.leftTrigger.ReadValue() > .35f || g.leftStickButton.isPressed) Run = true;
                void B(Act a, UnityEngine.InputSystem.Controls.ButtonControl b) { if (Do(a, b.wasPressedThisFrame, b.isPressed)) Now = Kind.Pad; }
                B(Act.Jump, g.buttonSouth); B(Act.Use, g.buttonWest); B(Act.Toot, g.buttonNorth); B(Act.Flash, g.leftShoulder); B(Act.Fire, g.rightShoulder); B(Act.Quilt, g.selectButton); B(Act.Pause, g.startButton); B(Act.Home, g.dpad.down); B(Act.Drop, g.buttonEast);
            }
            if (Now == Kind.Touch || Robot)
            {
                if (TouchMove.sqrMagnitude > .001f) Move = Vector2.ClampMagnitude(TouchMove, 1); Turn += TouchTurn; TouchTurn = Vector2.zero; Punch |= TouchPunch; Run |= TouchRun;
                for (int i = 0; i < down.Length; i++) { if (TouchHeld[i]) held[i] = true; if (TouchHeld[i] && !touchWas[i]) down[i] = true; touchWas[i] = TouchHeld[i]; }
            }
            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame && !Robot) Now = Kind.Touch;
            PunchDown = Punch && !punchWas; punchWas = Punch; Turn *= Sensitivity; if (InvertY) Turn.y = -Turn.y;
        }

        /// <summary>Swallows everything, when a menu has just closed. Enter or a button that is still down from there does not punch until it is pressed again.</summary>
        public static void Quiet() { oldEnter = oldClick = true; Move = Turn = Vector2.zero; Punch = Run = PunchDown = false; for (int i = 0; i < down.Length; i++) down[i] = held[i] = false; }
    }
}
