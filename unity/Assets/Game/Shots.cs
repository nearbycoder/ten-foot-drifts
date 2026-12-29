using System;
using System.Collections;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;

namespace TenFoot
{
    /// <summary>
    /// Pictures of the real game for the people building it:  -do "wait 2; play; drive 0 3; at 330 170 0; pose 330 30 170 45 10; lab 7 off; shot lake"  -out folder  -res 1600x900
    /// Commands: wait s · play · title · drive heading s · stick x y s · at x z yaw · pose x y z yaw pitch [fov] · follow · money n · biscuits n · buy id · all (every upgrade) · open n (first n segments) · openregion r · thaw r (at once) · dothaw r (the real thing) · depot · map · menu · mood r · lab k on|off · quality n · hud on|off · haste n · horn · boost s · flame s · stat · shot name · film name seconds fps · end
    /// </summary>
    [DefaultExecutionOrder(32000)]
    public class Shots : MonoBehaviour
    {
        public static bool Running; public static Vector2 Stick; public static bool Steering, Boost, Flame; public static bool Posed; public static Vector3 PoseAt; public static Quaternion PoseRot; public static float PoseFov = 55; RenderTexture rt; string dir; int w = 1600, h = 900; bool hud = true;
        public static void Begin() { string s = Boot.Arg("do"); if (string.IsNullOrEmpty(s)) return; Running = true; var g = new GameObject("Shots").AddComponent<Shots>(); g.StartCoroutine(g.Run(s)); }
        static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
        IEnumerator Run(string script)
        {
            dir = Boot.Arg("out", "shots"); Directory.CreateDirectory(dir); if (Boot.Arg("res") is string r) { var q = r.Split('x'); w = int.Parse(q[0]); h = int.Parse(q[1]); } Target(); yield return null; yield return null;
            foreach (var line in script.Split(';'))
            {
                var a = line.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries); if (a.Length == 0) continue; float hold = 0;
                try
                {
                    switch (a[0])
                    {
                        case "wait": hold = F(a[1]); break;
                        case "play": G.Boot.Mode = Mode.Play; break;
                        case "title": G.Boot.Mode = Mode.Title; break;
                        case "drive": Steering = true; float y = F(a[1]) * Mathf.Deg2Rad; Stick = new Vector2(Mathf.Sin(y), Mathf.Cos(y)); hold = F(a[2]); break;
                        case "stick": Steering = false; Stick = new Vector2(F(a[1]), F(a[2])); hold = F(a[3]); break;
                        case "at": G.Truck.Place(new V2(F(a[1]), F(a[2])), F(a[3]) * Mathf.Deg2Rad); G.Eye.Snap(); break;
                        case "pose": Posed = true; PoseAt = new Vector3(F(a[1]), F(a[2]), F(a[3])); PoseRot = Quaternion.Euler(F(a[5]), F(a[4]), 0); PoseFov = a.Length > 6 ? F(a[6]) : 55; break;
                        case "follow": Posed = false; break;
                        case "money": G.R.S.Pounds += F(a[1]); break; case "biscuits": G.R.S.Biscuits += F(a[1]); break;
                        case "buy": { var u = G.R.Find(a[1]); if (u != null) { G.R.S.Levels[a[1]] = Mathf.Max(1, G.R.Level(a[1])); G.R.S.Pounds += 1; } G.R.Refit(); G.Truck.Refit(); } break;
                        case "all": foreach (var u in G.R.All) if (u.Slot != Slot.Spring && u.Group == null) G.R.S.Levels[u.Id] = u.Max; G.R.Refit(); G.Truck.Refit(); break;
                        case "open": for (int i = 0, n = Mathf.Min((int)F(a[1]), G.C.Segments.Length); i < n; i++) Open(i); G.Life.Rebuild(); break;
                        case "openregion": foreach (var s in G.C.Segments) if ((int)s.Region == (int)F(a[1])) Open(s.Id); foreach (var s in G.C.Sites) if ((int)s.Region == (int)F(a[1]) && !G.R.S.SiteOpen[s.Id]) { G.Snow.FinishSite(s.Id); G.R.S.SiteOpen[s.Id] = true; G.World.Open(s.Id, true); } G.Life.Rebuild(); break;
                        case "thaw": { int k = (int)F(a[1]); G.R.S.Thawed[k] = true; G.Snow.SetThaw(k, 1); G.Land.Climate(k, 1, 1); if (k == 3) G.PackLevel = 0; } break;
                        case "dothaw": G.R.Thaw((int)F(a[1]), G.R.ThawChoices((int)F(a[1])).Item1); break;
                        case "depot": G.Depot.Enter(); break; case "map": G.Boot.Mode = Mode.Map; break; case "menu": G.Boot.Mode = Mode.Menu; break;
                        case "mood": G.Look.Mood((int)F(a[1]), 0); break; case "lab": G.Look.Lab((int)F(a[1]), a[2] == "on"); break; case "quality": G.Set.Quality = (int)F(a[1]); break;
                        case "hud": hud = a[1] == "on"; break; case "haste": G.Boot.Haste = F(a[1]); break; case "horn": G.R.Horn(G.Truck.Pos, G.Truck.Yaw); break;
                        case "boost": Boost = true; hold = F(a[1]); break; case "flame": Flame = true; hold = F(a[1]); break; case "say": G.UI.Say("Pauline", string.Join(" ", a, 1, a.Length - 1), 6); break;
                        case "stat": Debug.Log($"SHOT stat pos {G.Truck.Pos} yaw {G.Truck.Yaw * Mathf.Rad2Deg:0} speed {G.Truck.Speed:0.0} pounds {G.R.S.Pounds:0} bared {G.R.S.Bared:0} heat {G.R.S.Heat:0.00} mode {G.Boot.Mode} fps {1 / Mathf.Max(.0001f, Time.smoothDeltaTime):0} tier {G.Look.Tier}"); break;
                    }
                }
                catch (Exception e) { Debug.LogError("SHOT " + line + ": " + e); }
                if (a[0] == "shot") { yield return null; yield return new WaitForEndOfFrame(); Snap(Path.Combine(dir, a[1] + ".png")); continue; }
                if (a[0] == "film") { yield return Film(a[1], F(a[2]), a.Length > 3 ? (int)F(a[3]) : 30); continue; }
                if (a[0] == "end") break; float t = 0; while (t < hold) { t += Mathf.Min(Time.unscaledDeltaTime, .05f); yield return null; } Boost = Flame = false; if (a[0] is "drive" or "stick") { Stick = Vector2.zero; Steering = false; } yield return null;
            }
            Debug.Log("SHOT done"); yield return null; Quit();
        }
        static void Open(int i) { G.Snow.FinishSegment(i); G.R.S.SegOpen[i] = true; G.World.Light(i, true); }
        static void Quit() {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(0);
#else
            Application.Quit(0);
#endif
        }
        void Target() { rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { name = "Shots" }; rt.Create(); if (G.Eye.Cam) G.Eye.Cam.targetTexture = rt; foreach (var d in FindObjectsByType<UIDocument>(FindObjectsSortMode.None)) if (d.panelSettings) { d.panelSettings.targetTexture = rt; d.panelSettings.clearColor = false; } }
/// <summary>A player without a window draws no cameras by itself: ask for every frame. The panels are drawn after this, on top.</summary>
        void LateUpdate() { if (rt && G.Eye && G.Eye.Cam && G.Eye.Cam.targetTexture != rt) G.Eye.Cam.targetTexture = rt; if (Posed && G.Eye.Cam) { G.Eye.Cam.transform.SetPositionAndRotation(PoseAt, PoseRot); G.Eye.Cam.fieldOfView = PoseFov; } foreach (var d in FindObjectsByType<UIDocument>(FindObjectsSortMode.None)) if (d.panelSettings) { if (d.panelSettings.targetTexture != rt) { d.panelSettings.targetTexture = rt; d.panelSettings.clearColor = false; } if (d.rootVisualElement != null) d.rootVisualElement.style.display = hud ? DisplayStyle.Flex : DisplayStyle.None; } if (rt && G.Eye && G.Eye.Cam && Application.isBatchMode) { var rq = new RenderPipeline.StandardRequest { destination = rt }; if (RenderPipeline.SupportsRenderRequest(G.Eye.Cam, rq)) RenderPipeline.SubmitRenderRequest(G.Eye.Cam, rq); else G.Eye.Cam.Render(); } }
        void Snap(string file, bool log = true)
        {
            var o = RenderTexture.active; RenderTexture.active = rt; var t = new Texture2D(w, h, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply(); RenderTexture.active = o; File.WriteAllBytes(file, file.EndsWith("jpg") ? t.EncodeToJPG(92) : t.EncodeToPNG()); Destroy(t); if (log) Debug.Log("SHOT " + file);
        }
        /// <summary>A picture sequence at a steady clock, for the trailer and the site: name_0001.jpg ...</summary>
        IEnumerator Film(string name, float seconds, int fps) { Time.captureFramerate = fps; string d = Path.Combine(dir, name); Directory.CreateDirectory(d); int n = Mathf.RoundToInt(seconds * fps); for (int i = 0; i < n; i++) { yield return new WaitForEndOfFrame(); Snap(Path.Combine(d, $"{i:0000}.jpg"), false); } Time.captureFramerate = 0; Debug.Log($"SHOT film {name} {n} frames"); }
    }
}
