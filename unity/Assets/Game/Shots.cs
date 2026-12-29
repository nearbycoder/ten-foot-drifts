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
    /// Commands: wait s · play · title · drive heading s · stick x y s · at x z yaw · pose x y z yaw pitch [fov] · follow · money n · biscuits n · buy id [level] · all (every upgrade) · open n (first n segments) · openregion r · thaw r (at once) · dothaw r (the real thing) · depot · map · menu · mood r · lab k on|off · freeze on|off (the world stands still, for two pictures of one moment) · quality n · hud on|off · haste n · horn · boost s · flame s · road id metres 1|-1 [off] (put her on a road, facing along it) · go id 1|-1 [off] [push] (she drives along it by the real stick until halt) · steer heading (until halt) · halt · keep boost|flame|none · openseg a b · clear x z r · polish x z r (ice, as the Ice Shoe leaves it) · cam dolly|ride seconds, then two or more of: x height z  lookx lookheight lookz fov (film camera; dolly: metres on the map, heights above the floor; ride: right, up, forwards of the lorry) · stat · shot name · film name seconds fps · end
    /// </summary>
    [DefaultExecutionOrder(32000)]
    public class Shots : MonoBehaviour
    {
        public static bool Running; public static Vector2 Stick; public static bool Steering, Boost, Flame; public static bool Posed; public static Vector3 PoseAt; public static Quaternion PoseRot; public static float PoseFov = 55; static bool Rel; static Vector3 RelAt; static Quaternion RelRot; RenderTexture rt; string dir; int w = 1600, h = 900; bool hud = true;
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
                        case "pose": Posed = true; Rel = false; camKeys = null; PoseAt = new Vector3(F(a[1]), F(a[2]), F(a[3])); PoseRot = Quaternion.Euler(F(a[5]), F(a[4]), 0); PoseFov = a.Length > 6 ? F(a[6]) : 55; break;
                        case "look": /* look truck|<site key> [distance 12] [turn 30, 0 = its front] [pitch 12] [height of what to look at 1.4] [fov 40] */ { float A(int i, float d) => a.Length > i ? F(a[i]) : d; Vector3 o; float ya; if (a[1] == "truck") { o = new Vector3(G.Truck.Pos.X, G.Floor(G.Truck.Pos.X, G.Truck.Pos.Z), G.Truck.Pos.Z); ya = G.Truck.Yaw; } else { var st = Array.Find(G.C.Sites, q => q.Key == a[1]); if (st == null) break; o = new Vector3(st.Pos.X, G.Floor(st.Pos.X, st.Pos.Z), st.Pos.Z); ya = st.Yaw; } PoseRot = Quaternion.Euler(A(4, 12), ya * Mathf.Rad2Deg + 180 + A(3, 30), 0); PoseAt = o + Vector3.up * A(5, 1.4f) - PoseRot * Vector3.forward * A(2, 12); PoseFov = A(6, 40); Posed = true; } break;
                        case "follow": Posed = false; Rel = false; camKeys = null; break;
                        case "rel": Posed = Rel = true; camKeys = null; RelAt = new Vector3(F(a[1]), F(a[2]), F(a[3])); RelRot = Quaternion.Euler(F(a[5]), F(a[4]), 0); PoseFov = a.Length > 6 ? F(a[6]) : 55; break; // the camera rides along: right, up, forwards of the lorry, yaw and pitch from its nose
                        case "road": { var ro = G.C.Roads[(int)F(a[1])]; float s = F(a[2]), d = F(a[3]); var q = ro.At(s); var f = ro.Dir(s) * d; G.Truck.Place(q + f.Right * (a.Length > 4 ? F(a[4]) : 0), f.Yaw); G.Eye.Snap(); camPiv = G.At(G.Truck.Pos); camYaw = G.Truck.Yaw; } break;
                        case "go": lane = G.C.Roads[(int)F(a[1])]; laneDir = F(a[2]); laneOff = a.Length > 3 ? F(a[3]) : 0; lanePush = a.Length > 4 ? F(a[4]) : 1; break; case "steer": { float q = F(a[1]) * Mathf.Deg2Rad; lane = null; Steering = true; Stick = new Vector2(Mathf.Sin(q), Mathf.Cos(q)); } break; case "halt": lane = null; Stick = Vector2.zero; Steering = false; break;
                        case "keep": keepB = a[1] == "boost"; keepF = a[1] == "flame"; break; case "openseg": for (int i = (int)F(a[1]); i <= (int)F(a[2]); i++) Open(i); G.Life.Rebuild(); break;
                        case "polish": { V2 o = new(F(a[1]), F(a[2])); float R = F(a[3]); var ice = new Blade { Width = 5, Bite = 6, Scrape = true }; for (int pass = 0; pass < 2; pass++) for (float z = -R; z <= R; z += 3) for (float x = -R; x < R; x += 2) if (x * x + z * z < R * R) G.Snow.Sweep(ice, o + new V2(x, z), Mathf.PI / 2, o + new V2(x + 2, z), Mathf.PI / 2); } break; // what an afternoon with the Ice Shoe does
                        case "clear": G.Snow.Clear(new V2(F(a[1]), F(a[2])), F(a[3])); break; case "cam": camRide = a[1] == "ride"; camFor = F(a[2]); camT = 0; camKeys = new float[(a.Length - 3) / 7 * 7]; for (int i = 0; i < camKeys.Length; i++) camKeys[i] = F(a[3 + i]); camPiv = G.At(G.Truck.Pos); camYaw = G.Truck.Yaw; Posed = true; Rel = false; CamStep(0); break;
                        case "after": later.Add((F(a[1]), string.Join(" ", a, 2, a.Length - 2).Split(' '))); break;
                        case "burst": { var q = G.Truck.Body.rotation * new Vector3(F(a[2]), 0, F(a[3])) + G.Truck.Body.position; G.Fx.Burst(a[1], G.At(new V2(q.x, q.z), G.Snow.Depth(q.x, q.z) + F(a[4])), a.Length > 5 ? F(a[5]) : 1); } break;
                        case "lineup": { var ro = G.C.Roads[(int)F(a[1])]; var way = new V2[(int)(ro.Length / 3)]; for (int i = 0; i < way.Length; i++) way[i] = ro.At(i * 3); G.Life.LineTheRoad(way, true); } break;
                        case "money": G.R.S.Pounds += F(a[1]); break; case "biscuits": G.R.S.Biscuits += F(a[1]); break;
                        case "buy": { var u = G.R.Find(a[1]); if (u != null) { G.R.S.Levels[a[1]] = Mathf.Max(a.Length > 2 ? Mathf.Min((int)F(a[2]), u.Max) : 1, G.R.Level(a[1])); G.R.S.Pounds += 1; } G.R.Refit(); G.Truck.Refit(); } break;
                        case "all": foreach (var u in G.R.All) if (u.Slot != Slot.Spring && u.Group == null) G.R.S.Levels[u.Id] = u.Max; G.R.Refit(); G.Truck.Refit(); break;
                        case "open": for (int i = 0, n = Mathf.Min((int)F(a[1]), G.C.Segments.Length); i < n; i++) Open(i); G.Life.Rebuild(); break;
                        case "openregion": foreach (var s in G.C.Segments) if ((int)s.Region == (int)F(a[1])) Open(s.Id); foreach (var s in G.C.Sites) if ((int)s.Region == (int)F(a[1]) && !G.R.S.SiteOpen[s.Id]) { G.Snow.FinishSite(s.Id); G.R.S.SiteOpen[s.Id] = true; G.World.Open(s.Id, true); } G.Life.Rebuild(); break;
                        case "thaw": { int k = (int)F(a[1]); G.R.S.Thawed[k] = true; G.Snow.SetThaw(k, 1); G.Land.Climate(k, 1, 1); if (k == 3) G.PackLevel = 0; } break;
                        case "dothaw": G.R.Thaw((int)F(a[1]), G.R.ThawChoices((int)F(a[1])).Item1); break;
                        case "depot": G.Depot.Enter(); break; case "map": G.Boot.Mode = Mode.Map; break; case "menu": G.Boot.Mode = Mode.Menu; break;
                        case "mood": G.Look.Mood((int)F(a[1]), 0); break; case "lab": G.Look.Lab((int)F(a[1]), a[2] == "on"); if (!G.Boot.enabled) G.Look.Step(0); break; case "freeze": G.Boot.enabled = a[1] != "on"; Time.timeScale = G.Boot.enabled ? 1 : 0; break; case "quality": G.Set.Quality = (int)F(a[1]); break;
                        case "hud": hud = a[1] == "on"; break; case "haste": G.Boot.Haste = F(a[1]); break; case "horn": G.R.Horn(G.Truck.Pos, G.Truck.Yaw); break;
                        case "boost": Boost = true; hold = F(a[1]); break; case "flame": Flame = true; hold = F(a[1]); break; case "say": G.UI.Say("Pauline", string.Join(" ", a, 1, a.Length - 1), 6); break;
                        case "res": { var q = a[1].Split('x'); w = int.Parse(q[0]); h = int.Parse(q[1]); UI.TestDpr = a.Length > 2 ? F(a[2]) : 0; var o = rt; Target(); if (o) Destroy(o, 1); } hold = .4f; break; case "ui": hold = G.UI.Test(a); break; // sizes and screens: see UI.Test
                        case "stat": Debug.Log($"SHOT stat pos {G.Truck.Pos} yaw {G.Truck.Yaw * Mathf.Rad2Deg:0} speed {G.Truck.Speed:0.0} pounds {G.R.S.Pounds:0} bared {G.R.S.Bared:0} heat {G.R.S.Heat:0.00} mode {G.Boot.Mode} fps {1 / Mathf.Max(.0001f, Time.smoothDeltaTime):0} tier {G.Look.Tier} world batches {G.World.Batches} things {G.World.Things} tris {G.World.Triangles}"); break;
                    }
                }
                catch (Exception e) { Debug.LogError("SHOT " + line + ": " + e); }
                if (a[0] == "shot") { yield return null; yield return new WaitForEndOfFrame(); Snap(Path.Combine(dir, a[1] + ".png")); continue; }
                if (a[0] == "film") { yield return Film(a[1], F(a[2]), a.Length > 3 ? (int)F(a[3]) : 30); continue; }
                if (a[0] == "end") break; float t = 0; while (t < hold) { t += Mathf.Min(Time.unscaledDeltaTime, .05f); yield return null; } if (!keepB) Boost = false; if (!keepF) Flame = false; if (a[0] is "drive" or "stick") { Stick = Vector2.zero; Steering = false; } yield return null;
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
        void Target() { rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear) { name = "Shots" }; /* half floats: URP draws in the format of its target, and in 8 bits everything over 1 is cut off (no bloom, grey snow), which the screen never does */ rt.Create(); if (G.Eye.Cam) G.Eye.Cam.targetTexture = rt; foreach (var d in FindObjectsByType<UIDocument>(FindObjectsSortMode.None)) if (d.panelSettings) { d.panelSettings.targetTexture = rt; d.panelSettings.clearColor = false; } }
/// <summary>A player without a window draws no cameras by itself: ask for every frame. The panels are drawn after this, on top.</summary>
        /// <summary>Things that happen while the film runs: after seconds ui ...|horn|halt|boost|flame|none</summary>
        readonly System.Collections.Generic.List<(float t, string[] a)> later = new();
        void Later(float dt) { for (int i = later.Count - 1; i >= 0; i--) { var (t, a) = later[i]; if (t > dt) { later[i] = (t - dt, a); continue; } later.RemoveAt(i); switch (a[0]) { case "ui": G.UI.Test(a); break; case "horn": G.R.Horn(G.Truck.Pos, G.Truck.Yaw); break; case "halt": lane = null; Stick = Vector2.zero; Steering = false; break; default: keepB = a[0] == "boost"; keepF = a[0] == "flame"; if (!keepB) Boost = false; if (!keepF) Flame = false; break; } } }
        void LateUpdate() { Wheel(); if (later.Count > 0) Later(Time.captureDeltaTime > 0 ? Time.captureDeltaTime : Mathf.Min(Time.unscaledDeltaTime, .05f)); CamStep(Time.captureDeltaTime > 0 ? Time.captureDeltaTime : Mathf.Min(Time.unscaledDeltaTime, .05f)); if (rt && G.Eye && G.Eye.Cam && G.Eye.Cam.targetTexture != rt) G.Eye.Cam.targetTexture = rt; if (Rel && G.Truck) { var o = Quaternion.Euler(0, G.Truck.Yaw * Mathf.Rad2Deg, 0); PoseAt = G.At(G.Truck.Pos) + o * RelAt; PoseRot = o * RelRot; } if (Posed && G.Eye.Cam) { G.Eye.Cam.transform.SetPositionAndRotation(PoseAt, PoseRot); G.Eye.Cam.fieldOfView = PoseFov; } foreach (var d in FindObjectsByType<UIDocument>(FindObjectsSortMode.None)) if (d.panelSettings) { if (d.panelSettings.targetTexture != rt) { d.panelSettings.targetTexture = rt; d.panelSettings.clearColor = false; } if (d.rootVisualElement != null) d.rootVisualElement.style.display = hud ? DisplayStyle.Flex : DisplayStyle.None; } if (rt && G.Eye && G.Eye.Cam && Application.isBatchMode) { var rq = new RenderPipeline.StandardRequest { destination = rt }; if (RenderPipeline.SupportsRenderRequest(G.Eye.Cam, rq)) RenderPipeline.SubmitRenderRequest(G.Eye.Cam, rq); else G.Eye.Cam.Render(); } }
        // ---- the film camera and a steady pair of hands
        static float[] camKeys; static float camT, camFor, camYaw; static bool camRide, keepB, keepF; static Vector3 camPiv; static Road lane; static float laneDir, laneOff, lanePush;
        /// <summary>Holds the real stick so that she follows a road, looking a little way ahead.</summary>
        static void Wheel()
        {
            if (keepB) Boost = true; if (keepF) Flame = true; if (lane == null || !G.Truck) return; var p = G.Truck.Pos; int b = 0; float bd = 1e9f; for (int i = 0; i < lane.Pts.Length; i++) { float d = (lane.Pts[i] - p).Len2; if (d < bd) { bd = d; b = i; } }
            float s = lane.Len[b] + laneDir * (6 + Mathf.Abs(G.Truck.Speed) * .45f); if (s < 0 || s > lane.Length) { lane = null; Stick = Vector2.zero; Steering = false; return; } var to = (lane.At(s) + (lane.Dir(s) * laneDir).Right * laneOff - p).Unit; Steering = true; Stick = new Vector2(to.X, to.Z) * lanePush;
        }
        static float Rom(float a, float b, float c, float d, float t) => .5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t);
        static void CamStep(float dt)
        {
            if (camKeys == null || camKeys.Length < 7 || !Posed || Rel) return; camT += dt; int n = camKeys.Length / 7; float u = Mathf.Clamp01(camT / Mathf.Max(.01f, camFor)) * (n - 1); int i = Mathf.Min((int)u, Mathf.Max(0, n - 2)); float t = u - i; float K(int k, int j) => camKeys[Mathf.Clamp(k, 0, n - 1) * 7 + j]; float V(int j) => Rom(K(i - 1, j), K(i, j), K(i + 1, j), K(i + 2, j), t);
            Vector3 at = new(V(0), V(1), V(2)), look = new(V(3), V(4), V(5));
            if (camRide) { if (G.Truck) { float k = 1 - Mathf.Exp(-9 * dt), y = 1 - Mathf.Exp(-3.2f * dt); camPiv = Vector3.Lerp(camPiv, G.At(G.Truck.Pos), k); camYaw += Mth.Angle(camYaw, G.Truck.Yaw) * y; } var o = Quaternion.Euler(0, camYaw * Mathf.Rad2Deg, 0); at = camPiv + o * at; look = camPiv + o * look; float low = G.Top(at.x, at.z) + .35f; if (at.y < low) at.y = low; }
            else { float Lay(int j) { float H(int k) { k = Mathf.Clamp(k, 0, n - 1); return camKeys[k * 7 + j + 1] + G.Floor(camKeys[k * 7 + j], camKeys[k * 7 + j + 2]); } return Rom(H(i - 1), H(i), H(i + 1), H(i + 2), t); } at.y = Lay(0); look.y = Lay(3); }
            PoseAt = at; PoseRot = Quaternion.LookRotation((look - at).sqrMagnitude > .001f ? look - at : Vector3.forward); PoseFov = V(6);
        }
        void Snap(string file, bool log = true)
        {
            var o = RenderTexture.active; var flat = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); Graphics.Blit(rt, flat); RenderTexture.active = flat; var t = new Texture2D(w, h, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply(); RenderTexture.active = o; RenderTexture.ReleaseTemporary(flat); File.WriteAllBytes(file, file.EndsWith("jpg") ? t.EncodeToJPG(92) : t.EncodeToPNG()); Destroy(t); if (log) Debug.Log("SHOT " + file);
        }
        /// <summary>A picture sequence at a steady clock, for the trailer and the site: name_0001.jpg ...</summary>
        IEnumerator Film(string name, float seconds, int fps)
        {
            // Boot goes by the real clock, at most a twentieth of a second to a picture: so every picture takes at least that long, and haste makes a twentieth into a thirtieth
            Time.captureFramerate = fps; string d = Path.Combine(dir, name); Directory.CreateDirectory(d); int n = Mathf.RoundToInt(seconds * fps); float haste = G.Boot.Haste; G.Boot.Haste = haste * 20f / Mathf.Max(20, fps); var clock = System.Diagnostics.Stopwatch.StartNew(); void Even() { while (clock.ElapsedMilliseconds < 58) System.Threading.Thread.Sleep(1); clock.Restart(); } Even(); yield return new WaitForEndOfFrame(); Even();
            for (int i = 0; i < n; i++) { yield return new WaitForEndOfFrame(); Snap(Path.Combine(d, $"{i:0000}.jpg"), false); Even(); } Time.captureFramerate = 0; G.Boot.Haste = haste; Debug.Log($"SHOT film {name} {n} frames"); }
    }
}
