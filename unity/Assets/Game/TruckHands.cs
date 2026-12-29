using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace TenFoot
{
    /// <summary>-hands 1: pretend fingers, pad, keys and mouse, to see in the log that all of them drive her. Does nothing otherwise.</summary>
    public class TruckHands : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Go() { if (Boot.Arg("hands") != null && G.Boot != null) G.Boot.gameObject.AddComponent<TruckHands>(); }
        static void Say(string w) { var i = G.Inp; Debug.Log($"SHOT hands {w,-22} move {i.Move:0.00} look {i.Look:0.0} boost {i.Boost} fire {i.Fire} stick {i.StickOn} device {i.Device} at {G.Truck.Pos} yaw {G.Truck.Yaw * Mathf.Rad2Deg:0} v {G.Truck.Speed:0.0}"); }
        IEnumerator Start()
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; var ts = InputSystem.AddDevice<Touchscreen>(); var gp = InputSystem.AddDevice<Gamepad>(); var kb = Keyboard.current ?? InputSystem.AddDevice<Keyboard>(); var ms = Mouse.current ?? InputSystem.AddDevice<Mouse>(); yield return new WaitForSeconds(2.5f); var s = new WaitForSeconds(.4f); var c = new Vector2(Screen.width * .3f, Screen.height * .5f); var d = new Vector2(Screen.width * .7f, Screen.height * .5f);
            void T(int id, UnityEngine.InputSystem.TouchPhase ph, Vector2 p) => InputSystem.QueueStateEvent(ts, new TouchState { touchId = id, phase = ph, position = p });
            const UnityEngine.InputSystem.TouchPhase B = UnityEngine.InputSystem.TouchPhase.Began, M = UnityEngine.InputSystem.TouchPhase.Moved, E = UnityEngine.InputSystem.TouchPhase.Ended;
            Say("nothing"); T(1, B, c); yield return s; Say("finger held"); T(1, M, c + new Vector2(0, 70)); yield return s; Say("dragged up"); T(1, M, c + new Vector2(90, 0)); yield return s; Say("dragged right"); T(1, M, c + new Vector2(0, 90)); T(2, B, d); yield return s; Say("second held"); T(2, E, d); yield return null; yield return null; Say("second up"); T(2, B, d); yield return null; for (int i = 1; i < 12; i++) { T(2, M, d + new Vector2(i * 14, 0)); yield return null; } Say("second dragged"); T(2, E, d); T(1, E, c); yield return s; Say("all up");
            InputSystem.QueueStateEvent(ms, new MouseState { position = c }.WithButton(MouseButton.Left)); yield return null; Say("ghost click"); InputSystem.QueueStateEvent(ms, new MouseState { position = c }); yield return new WaitForSeconds(1); InputSystem.QueueStateEvent(ms, new MouseState { position = c + new Vector2(20, 60) }.WithButton(MouseButton.Left)); yield return s; yield return s; Say("mouse held"); InputSystem.QueueStateEvent(ms, new MouseState { position = c }); yield return s;
            InputSystem.QueueStateEvent(gp, new GamepadState { leftStick = new Vector2(0, 1), rightTrigger = 1 }); yield return s; Say("pad up, trigger"); InputSystem.QueueStateEvent(gp, new GamepadState { rightStick = new Vector2(1, 0) }); yield return s; Say("pad look"); InputSystem.QueueStateEvent(gp, new GamepadState()); yield return s;
            InputSystem.QueueStateEvent(kb, new KeyboardState(Key.W, Key.Space)); yield return s; Say("W and space"); InputSystem.QueueStateEvent(kb, new KeyboardState(Key.S)); yield return s; yield return s; yield return s; yield return s; Say("S"); InputSystem.QueueStateEvent(kb, new KeyboardState()); yield return s; Say("nothing");
        }
    }
}
