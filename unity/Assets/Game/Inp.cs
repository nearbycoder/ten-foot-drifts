using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace TenFoot
{
    /// <summary>What the player wants this frame, whatever they are holding. Stepped first, so everybody else in the frame sees the same answer.</summary>
    public class Inp : MonoBehaviour
    {
        /// <summary>Where to drive, in camera space: x right, y away from the camera, length 0..1.</summary>
        public Vector2 Move;
        /// <summary>How far to swing the camera this frame, in degrees: x round, y up.</summary>
        public Vector2 Look;
        /// <summary>Boost and Fire are held. Everything else is true for the one frame it was pressed; BoostUp for the one frame it was let go.</summary>
        public bool Boost, BoostUp, Fire, Horn, Use, Back, Pause, MapKey, Flask, Next, Prev, Swap;
        /// <summary>The pointer in screen pixels, origin bottom left.</summary>
        public Vector2 Point;
        /// <summary>Tap: a short press that did not go anywhere and did not start on the interface. Held: a finger or button is down on the world.</summary>
        public bool Tap, Held, Touch, Pad;
        /// <summary>What was used last: "keys" (keyboard and mouse), "pad" or "touch". Decides which prompts to draw.</summary>
        public string Device = "keys";
        /// <summary>Any deliberate input at all this frame: starts the game from the title.</summary>
        public bool Any;

        // ---- the interface talks back
        /// <summary>The pointer is over a button or panel. UI sets it; presses that start there are not for driving.</summary>
        public bool OverUI;
        /// <summary>Better than OverUI for touch, where nothing hovers before it presses: is this screen point (pixels, origin bottom left) on something clickable?</summary>
        public Func<Vector2, bool> UIHit;
        /// <summary>On-screen buttons. The first two are held, the rest are one press each and are cleared here once read.</summary>
        public bool TouchBoost, TouchFire, TouchHorn, TouchUse, TouchFlask, TouchMap, TouchPause, TouchSwap, TouchNext, TouchPrev;
        /// <summary>The stick under the thumb, for drawing: on, where it is anchored and where the thumb is (pixels), and how far it reaches.</summary>
        public bool StickOn; public Vector2 StickAt, StickKnob; public float StickReach = 90;
        /// <summary>A robot at the wheel: called last, may overwrite anything.</summary>
        public Action<Inp> Auto;

        public static readonly (string, string)[] Controls =
        {
            ("Drive", "W A S D, arrows, left stick, or hold and drag anywhere"),
            ("Look about", "Right mouse button, right stick, or drag with a second finger"),
            ("Run-up", "Hold Space, then let go. A or right trigger. Or hold a second finger down"),
            ("Flame bar", "Hold F, or X, or left trigger"),
            ("Horn", "H, or B"),
            ("Use, go in", "E or Enter, or Y"),
            ("Tea", "T, or up on the pad"),
            ("Change blade", "Q, or down on the pad"),
            ("Map", "M or Tab, or Select"),
            ("Stop for a bit", "Esc or P, or Start"),
        };

        bool wasBoost, drag, dragTouch, panned, lookDrag; Vector2 anchor, last, lastLook; float downAt, moved; int stickId = -1, secondId = -1; Vector2 secondFrom, secondLast; float secondAt, fingerT = -9; bool secondLook;
        public void Init() { }
        void OnApplicationFocus(bool on) { if (!on) Drop(); }
        void OnApplicationPause(bool on) { if (on) Drop(); }
        /// <summary>Everything is let go of.</summary>
        public void Drop() { drag = dragTouch = lookDrag = secondLook = StickOn = Held = TouchBoost = TouchFire = false; stickId = secondId = -1; Move = Look = Vector2.zero; Boost = Fire = false; wasBoost = false; }

        public void Step(float dt)
        {
            Move = Look = Vector2.zero; Boost = BoostUp = Fire = Horn = Use = Back = Pause = MapKey = Flask = Next = Prev = Swap = Tap = Any = false; float ut = Time.unscaledTime, ud = Mathf.Clamp(Time.unscaledDeltaTime, 0, .1f);
            Keys(); Sticks(ud); if (Fingers(ut)) { fingerT = ut; drag = lookDrag = false; } else if (ut - fingerT > .7f) Mice(ut); // browsers follow a tap with a pretend mouse click: that is not somebody picking up a mouse
            Boost |= TouchBoost; Fire |= TouchFire; Horn |= TouchHorn; Use |= TouchUse; Flask |= TouchFlask; MapKey |= TouchMap; Pause |= TouchPause; Swap |= TouchSwap; Next |= TouchNext; Prev |= TouchPrev; if (TouchBoost || TouchHorn || TouchUse || TouchFlask) Any = true;
            TouchHorn = TouchUse = TouchFlask = TouchMap = TouchPause = TouchSwap = TouchNext = TouchPrev = false;
            if (Shots.Running) Robot(); Auto?.Invoke(this);
            if (Move.sqrMagnitude > 1) Move.Normalize(); if (float.IsNaN(Move.x + Move.y)) Move = Vector2.zero; if (float.IsNaN(Look.x + Look.y)) Look = Vector2.zero;
            BoostUp = wasBoost && !Boost; wasBoost = Boost; Pad = Device == "pad"; Touch = Device == "touch"; if (Move.sqrMagnitude > .04f || Boost || Horn || Use || Tap) Any = true;
        }

        /// <summary>The picture tool drives: a stick, or a compass heading.</summary>
        void Robot()
        {
            if (Shots.Stick != Vector2.zero) { var s = Shots.Stick; if (Shots.Steering && G.Eye != null) { var w = new V2(s.x, s.y); var f = V2.Dir(G.Eye.Heading); s = new Vector2(w.Dot(f.Right), w.Dot(f)); } Move = s; } Boost |= Shots.Boost; Fire |= Shots.Flame;
        }

        void Keys()
        {
            var k = Keyboard.current; if (k == null) return; float x = 0, y = 0;
            if (k.aKey.isPressed || k.leftArrowKey.isPressed) x -= 1; if (k.dKey.isPressed || k.rightArrowKey.isPressed) x += 1; if (k.sKey.isPressed || k.downArrowKey.isPressed) y -= 1; if (k.wKey.isPressed || k.upArrowKey.isPressed) y += 1;
            if (x != 0 || y != 0) { Move = new Vector2(x, y).normalized; Device = "keys"; }
            Boost |= k.spaceKey.isPressed || k.leftShiftKey.isPressed || k.rightShiftKey.isPressed; Fire |= k.fKey.isPressed; Horn |= k.hKey.wasPressedThisFrame; Use |= k.eKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame;
            bool esc = k.escapeKey.wasPressedThisFrame; Back |= esc || k.backspaceKey.wasPressedThisFrame && !G.Playing; Pause |= esc || k.pKey.wasPressedThisFrame; MapKey |= k.mKey.wasPressedThisFrame || k.tabKey.wasPressedThisFrame; Flask |= k.tKey.wasPressedThisFrame; Swap |= k.qKey.wasPressedThisFrame;
            Next |= k.rightBracketKey.wasPressedThisFrame || k.pageDownKey.wasPressedThisFrame; Prev |= k.leftBracketKey.wasPressedThisFrame || k.pageUpKey.wasPressedThisFrame; if (k.anyKey.wasPressedThisFrame) { Device = "keys"; Any = true; }
        }

        void Sticks(float dt)
        {
            var p = Gamepad.current; if (p == null) return; var l = Dead(p.leftStick.ReadValue(), .18f); var r = Dead(p.rightStick.ReadValue(), .16f);
            if (l != Vector2.zero) { Move = l; Device = "pad"; } if (r != Vector2.zero) { Look += new Vector2(r.x, r.y * .7f) * (150 * dt * r.magnitude); Device = "pad"; }
            bool a = p.buttonSouth.isPressed, rt = p.rightTrigger.ReadValue() > .3f, lt = p.leftTrigger.ReadValue() > .3f; Boost |= a || rt; Fire |= p.buttonWest.isPressed || lt; bool b = p.buttonEast.wasPressedThisFrame; Horn |= b; if (b && !G.Playing) Back = true; Use |= p.buttonNorth.wasPressedThisFrame;
            Pause |= p.startButton.wasPressedThisFrame; MapKey |= p.selectButton.wasPressedThisFrame; Flask |= p.dpad.up.wasPressedThisFrame; Swap |= p.dpad.down.wasPressedThisFrame; Next |= p.rightShoulder.wasPressedThisFrame || p.dpad.right.wasPressedThisFrame; Prev |= p.leftShoulder.wasPressedThisFrame || p.dpad.left.wasPressedThisFrame;
            if (a || rt || lt || b || p.buttonNorth.isPressed || p.buttonWest.isPressed || p.startButton.isPressed || p.selectButton.isPressed || p.dpad.ReadValue() != Vector2.zero || p.leftShoulder.isPressed || p.rightShoulder.isPressed) { Device = "pad"; Any = true; }
        }
        static Vector2 Dead(Vector2 v, float d) { float m = v.magnitude; if (m < d || float.IsNaN(m)) return Vector2.zero; return v / m * Mathf.Clamp01((m - d) / (.95f - d)); }

        bool OnUI(Vector2 p) { try { return UIHit != null ? UIHit(p) : OverUI; } catch { return OverUI; } }

        /// <summary>First finger: a stick wherever it lands. Second finger: held still it winds the engine up, dragged it swings the camera.</summary>
        bool Fingers(float t)
        {
            var ts = Touchscreen.current; if (ts == null) return false; bool any = false; TouchControl a = null, b = null; float dpi = Dpi; StickReach = Mathf.Clamp(dpi * .42f, 48, Mathf.Min(Screen.width, Screen.height) * .22f); float slack = StickReach * .14f; var all = ts.touches;
            for (int i = 0; i < all.Count; i++)
            {
                var c = all[i]; var ph = c.phase.ReadValue(); if (ph == UnityEngine.InputSystem.TouchPhase.None || ph == UnityEngine.InputSystem.TouchPhase.Ended || ph == UnityEngine.InputSystem.TouchPhase.Canceled) { if (ph != UnityEngine.InputSystem.TouchPhase.None) any |= c.press.wasReleasedThisFrame; continue; }
                any = true; int id = c.touchId.ReadValue(); var p = c.position.ReadValue();
                if (id == stickId) a = c; else if (id == secondId) b = c;
                else if (c.press.wasPressedThisFrame && !OnUI(p)) { if (stickId < 0) { stickId = id; a = c; anchor = last = p; downAt = t; moved = 0; panned = false; } else if (secondId < 0) { secondId = id; b = c; secondFrom = secondLast = p; secondAt = t; secondLook = false; } }
            }
            if (any) { Device = "touch"; }
            if (a != null)
            {
                var p = a.position.ReadValue(); if (t - downAt < .09f && OverUI && UIHit == null) { stickId = -1; Held = StickOn = false; return true; }
                Point = last = p; Held = true; var d = p - anchor; float m = d.magnitude; moved = Mathf.Max(moved, m); if (m > StickReach) { anchor = p - d / m * StickReach; d = p - anchor; m = StickReach; }
                if (moved > slack) panned = true; StickOn = panned || t - downAt > .16f; StickAt = anchor; StickKnob = p;
                if (panned) { float k = Mathf.Clamp01((m - slack) / (StickReach * .72f - slack)); if (m > 1e-3f) Move = d / m * k; }
                else if (t - downAt > .16f) { var q = Towards(p, true); Move = q.y < -.2f ? Vector2.up : q; } // just holding: off we go
            }
            else if (stickId >= 0) { if (moved < slack && t - downAt < .32f) { Tap = true; Point = last; } stickId = -1; Held = StickOn = false; }
            if (b != null)
            {
                var p = b.position.ReadValue(); float m = (p - secondFrom).magnitude; if (!secondLook && m > StickReach * .3f && t - secondAt < .5f) secondLook = true;
                if (secondLook) Look += Turn(p - secondLast, .16f * 160 / dpi); else if (t - secondAt > .13f) Boost = true; secondLast = p;
            }
            else secondId = -1;
            return any || stickId >= 0;
        }
        Vector2 Turn(Vector2 px, float k) { px *= k; return G.Set.InvertDrag ? -px : px; }
        static float Dpi { get { float d = Screen.dpi; return d < 40 || float.IsNaN(d) ? 96 : Mathf.Min(d, 640); } }

        /// <summary>Mouse: hold the left button and she drives to where you point. The right button swings the camera.</summary>
        void Mice(float t)
        {
            bool down, press, up; Vector2 p; var m = Mouse.current; var pen = Pen.current;
            if (pen != null && (pen.tip.isPressed || pen.tip.wasReleasedThisFrame)) { p = pen.position.ReadValue(); down = pen.tip.isPressed; press = pen.tip.wasPressedThisFrame; up = pen.tip.wasReleasedThisFrame; }
            else if (m != null) { p = m.position.ReadValue(); down = m.leftButton.isPressed; press = m.leftButton.wasPressedThisFrame; up = m.leftButton.wasReleasedThisFrame; }
            else { Held = false; return; }
            if ((p - Point).sqrMagnitude > 16 && Device == "touch") Device = "keys"; Point = p;
            if (press) { Device = "keys"; if (!OnUI(p)) { drag = true; anchor = p; downAt = t; moved = 0; } }
            if (drag)
            {
                moved = Mathf.Max(moved, (p - anchor).magnitude); if (t - downAt < .09f && OverUI && UIHit == null) drag = false;
                else if (down) { if (t - downAt > .1f || moved > 8) Move = Towards(p, false); } else { if (moved < 10 && t - downAt < .28f) Tap = true; drag = false; }
            }
            Held = drag; StickOn = false; if (m == null) return;
            bool rb = m.rightButton.isPressed || m.middleButton.isPressed; if (rb && !lookDrag) { lookDrag = !OnUI(p); lastLook = p; } if (!rb) lookDrag = false; if (lookDrag) { Look += Turn(p - lastLook, 240f / Mathf.Max(400, Screen.height)); lastLook = p; Device = "keys"; }
        }

        /// <summary>From the truck to the ground under a screen point, in camera space. Shorter when it is close, so she stops at your finger.</summary>
        Vector2 Towards(Vector2 px, bool finger)
        {
            var eye = G.Eye; var tr = G.Truck; if (eye == null || eye.Cam == null || tr == null) return Vector2.zero; var at = G.At(tr.Pos, .5f); var ray = eye.Cam.ScreenPointToRay(px); Vector3 d;
            if (ray.direction.y < -.02f) { float s = (at.y - ray.origin.y) / ray.direction.y; d = ray.origin + ray.direction * Mathf.Min(s, 400) - at; } else { d = ray.direction * 100; }
            var v = new V2(d.x, d.z); var f = V2.Dir(eye.Heading); float len = v.Len; if (len < 3.6f) return Vector2.zero; float k = Mathf.Clamp01((len - 3.6f) / 5) / len; return new Vector2(v.Dot(f.Right), v.Dot(f)) * k;
        }
    }
}
