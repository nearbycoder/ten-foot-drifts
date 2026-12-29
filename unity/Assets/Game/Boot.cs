using System;
using UnityEngine;

namespace TenFoot
{
    /// <summary>The one object in the scene. Builds the county, makes every part, runs the frame in a fixed order.</summary>
    [DefaultExecutionOrder(-100)]
    public class Boot : MonoBehaviour
    {
        public Mode Mode = Mode.Title; public static bool Reduced => G.Set.ReducedMotion; /// <summary>Seconds the game has been running, menus excluded.</summary>
        public float Clock; /// <summary>Time multiplier for the autopilot and tests.</summary>
        public float Haste = 1; public bool Ready; public Away Away; public static string[] Args = Array.Empty<string>();
        /// <summary>-name value on the command line, or ?name=value in the address of the page.</summary>
        public static string Arg(string name, string none = null)
        {
            int i = Array.IndexOf(Args, "-" + name); if (i >= 0) return i + 1 < Args.Length && !(Args[i + 1].StartsWith("-") && Args[i + 1].Length > 1 && !char.IsDigit(Args[i + 1][1])) ? Args[i + 1] : "1";
            string u = Application.absoluteURL; int q = string.IsNullOrEmpty(u) ? -1 : u.IndexOf('?'); if (q < 0) return none; foreach (var p in u.Substring(q + 1).Split('&', '#')) { int e = p.IndexOf('='); if ((e < 0 ? p : p.Substring(0, e)) == name) return e < 0 ? "1" : Uri.UnescapeDataString(p.Substring(e + 1)); } return none;
        }
        T Make<T>() where T : Component { var g = new GameObject(typeof(T).Name); g.transform.SetParent(transform, false); return g.AddComponent<T>(); }
        void Awake()
        {
            Args = Environment.GetCommandLineArgs(); Application.targetFrameRate = -1; Time.maximumDeltaTime = .1f; Screen.sleepTimeout = SleepTimeout.NeverSleep; float t0 = Time.realtimeSinceStartup;
            G.Boot = this; Store.Off = Arg("nosave") != null; Store.Settings(); if (Arg("quality") is string ql && int.TryParse(ql, out int qi)) G.Set.Quality = qi; if (Arg("mute") != null) G.Set.Master = 0;
            G.C = County.Build(); float t1 = Time.realtimeSinceStartup; G.R = Arg("new") != null ? null : Store.Load(); if (G.R == null) { G.Snow = new SnowField(G.C); G.R = new Rules(G.C, G.Snow); }
            G.PackLevel = G.R.S.Thawed[3] ? 0 : 1; try { if (G.R.S.SavedAt > 0) Away = G.R.Offline(DateTimeOffset.UtcNow.ToUnixTimeSeconds()); } catch (Exception e) { Debug.LogException(e); }
            G.Inp = Make<Inp>(); G.Look = Make<Look>(); G.Land = Make<LandView>(); G.World = Make<WorldView>(); G.Truck = Make<Truck>(); G.Eye = Make<Eye>(); G.Fx = Make<Fx>(); G.Life = Make<Life>(); G.Depot = Make<DepotView>(); G.Snd = Make<Snd>(); G.UI = Make<UI>(); G.Acts = Make<Acts>();
            Do("Inp", () => G.Inp.Init()); Do("Look", () => G.Look.Init()); Do("Land", () => G.Land.Init()); Do("World", () => G.World.Init()); Do("Truck", () => G.Truck.Init()); Do("Eye", () => G.Eye.Init()); Do("Fx", () => G.Fx.Init()); Do("Life", () => G.Life.Init()); Do("Depot", () => G.Depot.Init()); Do("Snd", () => G.Snd.Init()); Do("UI", () => G.UI.Init()); Do("Acts", () => G.Acts.Init());
            Place(); Restore(); Store.Hook(); Ready = true; Debug.Log($"TFD ready: county {t1 - t0:0.00} s, all {Time.realtimeSinceStartup - t0:0.00} s, {G.C.Segments.Length} segments, {G.C.Sites.Length} sites, {G.C.Props.Length} props, {SystemInfo.graphicsDeviceName} {SystemInfo.graphicsDeviceType}"); Shots.Begin();
        }
        /// <summary>One broken part must not take the others with it.</summary>
        public static void Do(string what, Action a) { try { a(); } catch (Exception e) { Debug.LogError("TFD " + what + ": " + e); } }
        void Place() { var s = G.R.S; bool fresh = s.PlayTime < .5 || s.Pos.Len2 < 1; G.Truck.Place(fresh ? G.C.Start : s.Pos, fresh ? G.C.StartYaw : s.Yaw); G.Truck.Refit(); G.Eye.Snap(); }
        /// <summary>Everything that is already open, lit and thawed, put there at once.</summary>
        void Restore()
        {
            var s = G.R.S; Do("restore", () => { for (int i = 0; i < 5; i++) if (s.Thawed[i]) { G.Snow.SetThaw(i, 1); G.Land.Climate(i, 1, 1); } for (int i = 0; i < s.SegOpen.Length; i++) if (s.SegOpen[i]) G.World.Light(i, true); for (int i = 0; i < s.SiteOpen.Length; i++) if (s.SiteOpen[i]) G.World.Open(i, true); G.Life.Rebuild(); });
        }
        /// <summary>After an import or a reset: the rules and the snow are new, everything else looks again.</summary>
        public void Restored() { G.PackLevel = G.R.S.Thawed[3] ? 0 : 1; UnityEngine.SceneManagement.SceneManager.LoadScene(0); }
        public void NewGame() { Store.Erase(); Store.Off = true; UnityEngine.SceneManagement.SceneManager.sceneLoaded += Back; UnityEngine.SceneManagement.SceneManager.LoadScene(0); }
        static void Back(UnityEngine.SceneManagement.Scene s, UnityEngine.SceneManagement.LoadSceneMode m) { UnityEngine.SceneManagement.SceneManager.sceneLoaded -= Back; Store.Off = Arg("nosave") != null; }

        void Update()
        {
            if (!Ready) return; float real = Mathf.Min(Time.unscaledDeltaTime, .05f); G.Inp.Step(real);
            if (Auto.On) { owed += real * Haste * 60; int k = Mathf.Min((int)owed, 512); owed = Mathf.Min(owed - k, 60); for (int i = 0; i < k; i++) Frame(1 / 60f, i == k - 1); }   // the autopilot plays at an even sixty steps a second, however many of them fit into a picture
            else { int n = Mathf.Clamp(Mathf.CeilToInt(Haste), 1, 64); for (int i = 0; i < n; i++) Frame(real * (Haste < 1 ? Haste : 1), i == n - 1); }
            Show(real); Store.Step();
        }
        float owed;
        /// <summary>One step of the game itself. With haste there are several to a picture.</summary>
        void Frame(float real, bool last)
        {
            float dt = real * (Auto.On ? 1 : G.Eye.TimeK); bool run = Mode != Mode.Menu; if (!run) return; Clock += dt; bool drive = Mode == Mode.Play || Mode == Mode.Ending || Mode == Mode.Title;
            if (drive) G.Truck.Step(dt); G.R.S.Pos = G.Truck.Pos; G.R.S.Yaw = G.Truck.Yaw; G.R.Still = !drive; if (Mode != Mode.Title) G.R.Tick(dt, G.Truck.Pos, drive ? Mathf.Abs(G.Truck.Speed) : 0);
            while (G.R.Events.Count > 0) { var e = G.R.Events.Dequeue(); try { G.Raise(e); } catch (Exception x) { Debug.LogException(x); } }
            G.Acts.Step(dt); if (!last) return;
        }
        void Show(float real)
        {
            float dt = Mode == Mode.Menu ? 0 : real * G.Eye.TimeK * Mathf.Min(Haste, 4); G.World.Step(dt); G.Life.Step(dt); G.Land.Step(real); G.Look.Step(real); G.Eye.Step(real); G.Fx.Step(dt); G.Snd.Step(real); G.UI.Step(real); G.Depot.Step(real);
        }
        void OnApplicationQuit() => Store.Now();
    }
}
