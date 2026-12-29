using System;
using System.Collections.Generic;
using UnityEngine;

namespace TenFoot
{
    /// <summary>
    /// The county depot: the shop, and a place. She rolls in backwards, the stove is lit, the parts hang on boards, lie on the map table and sit on the bench, and whatever is bought flies over and gets bolted to her in front of you.
    /// Local space: the middle of the floor, +Z out of the door. Items and stations are in DepotItems.cs, what is written on the cards in DepotCards.cs, joinery in DepotKit.cs.
    /// </summary>
    public partial class DepotView : MonoBehaviour
    {
        float tour = -1; int toured = -1; bool acted; // -depottour seconds [-depotact 1]: walks round the stations by itself, for pictures
        enum Phase { Off, In, Room, Out }
        Phase phase; float t, clock, armed = 6, refuse; bool swapped; /// <summary>The camera is in the depot, or on its way in or out.</summary>
        public bool Inside => phase != Phase.Off; /// <summary>The station in front of the camera, 0..6, and the part in hand (upgrade id or null). For the autopilot and tests.</summary>
        public int At => at; public string Focus => focus >= 0 && focus < items.Count ? items[focus].U.Id : null; /// <summary>The player is close enough to the door for Use to go in.</summary>
        public bool Near { get; private set; }
        Transform root, set; Vector3 origin; Quaternion facing; const float W = 7.5f, D = 6.5f, H = 4.8f, Mark = -.7f; /* inside of the walls, under the tie beams, where she stands */ float truckZ, truckV; readonly List<int> lamps = new(); int spot = -1; Transform door; Vector3 doorHome; float doorUp, stood = -99, ticked; Camera Cam => G.Eye ? G.Eye.Cam : null;
        struct Pose { public Vector3 P; public Quaternion R; public float Fov; } Pose from, cam, outside; float glide = 1, glideFor = .45f, arc, shake; Vector2 look, lookGoal; float savedNear;
        static bool Calm => G.Set.ReducedMotion;

        // ---------------------------------------------------------------- setting up
        public void Init()
        {
            root = new GameObject("Depot set").transform; root.SetParent(transform, false); origin = G.At(G.C.Depot); facing = Quaternion.Euler(0, G.C.DepotYaw * Mathf.Rad2Deg, 0); root.SetPositionAndRotation(origin, facing); root.gameObject.SetActive(false); G.On -= Hear; G.On += Hear;
        }
        void OnDestroy() { G.On -= Hear; Dark(); }
        void Hear(GameEvent e) { if (e.Kind == Ev.Bought) dirty = true; }
        /// <summary>How big the real room is, and where its door hangs.</summary>
        void Measure()
        {
            GameObject o = null; foreach (var s in G.C.Sites) if (s.Kind == SiteKind.Depot) { o = G.World ? G.World.SiteObject(s.Id) : null; break; }
            origin = G.At(G.C.Depot); facing = Quaternion.Euler(0, G.C.DepotYaw * Mathf.Rad2Deg, 0);             root.SetPositionAndRotation(origin, facing); door = o ? Find(o.transform, "door") : null; if (door) doorHome = door.localPosition;
        }
        static Transform Find(Transform t, string name) { if (t.name == name) return t; for (int i = 0; i < t.childCount; i++) { var r = Find(t.GetChild(i), name); if (r) return r; } return null; }

        // ---------------------------------------------------------------- in and out
        /// <summary>Go in. From anywhere: the truck is brought along.</summary>
        public void Enter()
        {
            if (phase != Phase.Off || G.R == null || !Cam) return; phase = Phase.In; t = 0; swapped = false; G.Boot.Mode = Mode.Depot; Measure(); outside = from = cam = Here(); savedNear = Cam.nearClipPlane; clock = 0; shake = 0; truckZ = 5.2f; truckV = 0; try { G.Snow.Clear(G.C.Depot, 7.4f); for (int i = 0; i < 4; i++) { var w = root.TransformPoint(new Vector3((i & 1) * 10 - 5, 0, (i >> 1) * 8 - 4)); G.Snow.Clear(new V2(w.x, w.z), 3.4f); } /* the corners too: it does not snow in here */ G.Snow.Clear(G.C.Depot + V2.Dir(G.C.DepotYaw) * 9, 3.6f); } catch (Exception e) { Debug.LogException(e); }
            G.Truck.Speed = 0; Play("whoosh", .8f); BuildCards(); Shade(new Color(.03f, .035f, .05f), 0);
        }
        /// <summary>The set goes up while the screen is dark for a moment.</summary>
        void Arrive()
        {
            swapped = true; boostWas = fireWas = driving = true; held = 0; startedToday.Clear(); restock = false; root.gameObject.SetActive(true); BuildSet(); Light(); at = -1; Go(Best(), true); from = Wide(); cam = from; glide = 0; glideFor = .55f; arc = 0; truckV = -9; Play("heater_on", .6f); ShowCards(true);
        }
        /// <summary>Drive out.</summary>
        public void Leave()
        {
            if (phase == Phase.Off || phase == Phase.Out) return; if (!swapped) Arrive(); Land(true); phase = Phase.Out; t = 0; Hold(DoorPose(), .4f); truckV = 0; ShowCards(false); Play("whoosh", .7f, .85f); Play("warm_up", .35f, 1.2f); focus = -1;
        }
        void Gone()
        {
            Land(true); phase = Phase.Off; Dark(); G.Look.Mood(Look.Auto, 0); stood = -99; ticked = 0; TearSet(); root.gameObject.SetActive(false); if (door) { door.localPosition = doorHome; } var d = V2.Dir(G.C.DepotYaw); G.Truck.Place(G.C.Depot + d * (D + 5.5f), G.C.DepotYaw); G.Truck.Speed = 0; Refreeze(); G.Truck.Refit(); Cam.nearClipPlane = savedNear; G.Boot.Mode = Mode.Play; G.Eye.Release(0); G.Eye.Snap(); armed = 0; away = false; veil = 1; Store.Now();
        }
        bool away;
        Pose Here() { var c = Cam.transform; return new Pose { P = c.position, R = c.rotation, Fov = Cam.fieldOfView }; }

        public void Step(float dt)
        {
            if (G.R == null || !root) return; dt = Mathf.Clamp(dt, 0, .05f); clock += dt; Veil(dt); if (phase == Phase.Off) { Outside(dt); return; }
            if (!Cam) return; if (G.Boot.Mode != Mode.Depot) { if (G.Boot.Mode is Mode.Menu or Mode.Map) return; Abandon(); return; }
            t += dt; if (tour < 0) { float.TryParse(Boot.Arg("depottour", "0"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out tour); tour = Mathf.Max(0, tour); } if (tour > 0 && phase == Phase.Room) { int k = (int)((clock - .9f) / tour); if (k != toured) { toured = k; acted = false; if (k < stations.Count) Go(k); } if (!acted && (clock - .9f) % tour > tour * .62f) { acted = true; if (at < stations.Count - 1 && Boot.Arg("depotact") != null) Press(); } }
            switch (phase)
            {
                case Phase.In: In(dt); break;
                case Phase.Room: Keys(dt); break;
                case Phase.Out: Out(dt); break;
            }
            if (phase == Phase.Off) return; if (swapped) { Roll(dt); Items(dt); Flights(dt); Camera_(dt); Cards(dt); }
        }
        /// <summary>Somebody else took the game somewhere (a scene, a test): clear up without a word.</summary>
        void Abandon() { var m = G.Boot.Mode; Refreeze(); G.Truck.Refit(); Land(true); phase = Phase.Off; Dark(); G.Look.Mood(Look.Auto, .4f); stood = -99; ticked = 0; TearSet(); root.gameObject.SetActive(false); ShowCards(false); Wipe(); if (door) door.localPosition = doorHome; Cam.nearClipPlane = savedNear; veil = 0; G.Eye.Release(.4f); G.Boot.Mode = m; armed = 0; away = false; }
        void Outside(float dt)
        {
            armed += dt; var p = G.Truck.Pos; var d = V2.Dir(G.C.DepotYaw); var rel = p - G.C.Depot; float ahead = rel.Dot(d), side = Mathf.Abs(rel.Cross(d)); bool play = G.Boot.Mode == Mode.Play; Near = play && ahead > -D && ahead < D + 9 && side < 7;
            if (!play) { armed = 0; return; } bool gate = ahead < D + 3.6f && ahead > 0 && side < 3.4f; if (rel.Len > D + 11) away = true; if (Near && G.Inp.Use && armed > .5f || gate && away && armed > 1.5f && G.Truck.Speed > -.5f && V2.Dir(G.Truck.Yaw).Dot(d) < -.3f) Enter();
        }
        void In(float dt)
        {
            const float a = .34f, b = .9f; if (!swapped)
            {
                float k = Mathf.Clamp01(t / a); var way = V2.Dir(G.C.DepotYaw); var gate = G.C.Depot + way * (D + 3); var c = Cam.transform; var goal = new Vector3(gate.X, origin.y + 2.3f, gate.Z); float e = Calm ? 1 : k * k; c.position = Vector3.Lerp(outside.P, goal, e * .8f); c.rotation = Quaternion.Slerp(outside.R, facing * Quaternion.Euler(2, 180, 0), Mathf.SmoothStep(0, 1, k)); Cam.fieldOfView = Mathf.Lerp(outside.Fov, 52, e); veil = Mathf.SmoothStep(0, 1, Mathf.Clamp01((t - a * .45f) / (a * .55f)));
                if (t >= a || t > .1f && Skipped) { Arrive(); t = Mathf.Max(t, a); }
            }
            else { Keys(dt); if (t >= b) phase = phase == Phase.In ? Phase.Room : phase; }
        }
        static bool Skipped => G.Inp.Tap || G.Inp.Use || G.Inp.Back;
        void Out(float dt)
        {
            doorUp = Mathf.MoveTowards(doorUp, 1, dt * 3.2f); if (t > .22f) { truckV = Mathf.Min(16, truckV + 34 * dt); truckZ += truckV * dt; } float k = Mathf.Clamp01((t - .3f) / .5f); Shade(Color.Lerp(new Color(.80f, .88f, .98f), new Color(.93f, .96f, 1), k), 0); veil = k * k; if (t >= .82f || t > .15f && Skipped) Gone();
        }
        /// <summary>She backs up to her mark and settles on her springs.</summary>
        void Roll(float dt)
        {
            if (phase != Phase.Out) { float was = truckZ; truckZ = Mth.Damp(truckZ, 0, 6.5f, dt); if (Mathf.Abs(truckZ) < .01f) truckZ = 0; if (was > .12f && truckZ <= .12f) { shake += .12f; Play("clunk", .35f, 1.2f); } doorUp = Mathf.MoveTowards(doorUp, clock > .8f ? .12f : .8f, dt * 1.6f); }
            var d = V2.Dir(G.C.DepotYaw); if (truckZ != stood) { stood = truckZ; G.Truck.Place(G.C.Depot + d * (truckZ + Mark), G.C.DepotYaw); Wheels(); var sl = G.Truck.Part("sledge"); if (sl) sl.gameObject.SetActive(false); /* it waits outside: there is a wall there */ }
            if (G.Truck.Body && !Calm) { float tick = Mathf.Sin(clock * 71) * .0011f + Mathf.Sin(clock * 53) * .0008f; G.Truck.Body.position += Vector3.up * (tick - ticked); ticked = tick; }
            Thaw(dt); if (door) door.localPosition = doorHome + Vector3.up * (doorUp * 3.6f);
        }

        // it is warm in here: the snow on her roof lets go, and sinks away
        float thawed; void Thaw(float dt) { var cap = Cap(); if (!cap) return; thawed = Mathf.Min(1, thawed + dt / 9); if (!cap.gameObject.activeSelf) return; if (thawed >= 1) { cap.gameObject.SetActive(false); return; } cap.localPosition = new Vector3(0, -.2f * thawed * thawed, 0); }
        static Transform Cap() { var b = G.Truck ? G.Truck.Part("truck") : null; return b ? b.Find("snow") : null; } void Refreeze() { thawed = 0; var cap = Cap(); if (cap) cap.localPosition = Vector3.zero; }
        static readonly string[] Hubs = { "hub0", "hub1", "hub2", "hub3" };
        /// <summary>Set down afresh every frame, her wheels would slide: turn them by how far she still has to go.</summary>
        void Wheels() { if (!G.Truck.Body) return; var q = Quaternion.Euler(truckZ / Truck.Wheel * Mathf.Rad2Deg % 360, 0, 0); foreach (var h in Hubs) { var hub = G.Truck.Body.Find(h); var w = hub ? hub.Find("roll") : null; if (w) w.localRotation *= q; } }

        // ---------------------------------------------------------------- the camera
        float Aspect => Mathf.Clamp(Cam.pixelWidth / Mathf.Max(1f, Cam.pixelHeight), .3f, 4); bool Tall => Aspect < .85f;
        Pose Shot(Vector3 p, Vector3 look, float wide)
        {
            float a = Aspect; if (Tall) { p = look + (p - look) * 1.12f; look.y -= .95f; wide *= .8f; } else if (a > 1.95f) { wide = 2 * Mathf.Atan(Mathf.Tan(wide * .5f * Mathf.Deg2Rad) * Mathf.Min(1.3f, a / 1.8f)) * Mathf.Rad2Deg; look.y -= .1f; } /* a long low screen: step back, the card needs the floor */ p.x = Mathf.Clamp(p.x, -W + .35f, W - .35f); p.z = Mathf.Clamp(p.z, -D + .35f, D + 1.5f); p.y = Mathf.Min(p.y, H - .4f);
            float fov = 2 * Mathf.Atan(Mathf.Tan(wide * .5f * Mathf.Deg2Rad) / a) * Mathf.Rad2Deg; return new Pose { P = root.TransformPoint(p), R = facing * Quaternion.LookRotation(look - p), Fov = Mathf.Clamp(fov, 26, 82) };
        }
        Pose Wide() => Shot(new Vector3(-3.0f, 3.3f, 6.5f), new Vector3(1.0f, 1.2f, -1), 76);
        Pose DoorPose() => Shot(new Vector3(3.7f, 1.55f, -4.1f), new Vector3(.5f, 1.5f, D), 66);
        void Hold(Pose p, float seconds) { from = cam; goalPose = p; glide = 0; glideFor = Calm ? .01f : seconds; var a = root.InverseTransformPoint(from.P); var b = root.InverseTransformPoint(p.P); bool through = a.x * b.x < 0 || Mathf.Abs((a.x + b.x) * .5f) < 1.9f; arc = through && Mathf.Abs((a.z + b.z) * .5f) < 4.6f ? 1.7f : Mathf.Abs(a.z - b.z) > 6 && a.x + b.x < 0 ? 1.9f : 0; /* over the lorry, or over the engine board */ }
        Pose goalPose; float peek, lean, leanT; Vector3 peekAt, leanAt; /* the head follows the part to the lorry */ void Camera_(float dt)
        {
            if (phase != Phase.Out && at >= 0) goalPose = PoseOf(at); if (peek > 0) { peek -= dt; goalPose = Shot(stations[at].Cam, peekAt + Vector3.up * .3f, 46); if (peek <= 0) { goalPose = PoseOf(at); from = cam; glide = 0; arc = 0; glideFor = .4f; } } glide = Mathf.Min(1, glide + dt / Mathf.Max(.01f, glideFor)); float k = 1 - Mathf.Pow(1 - glide, 3); cam = new Pose { P = Vector3.Lerp(from.P, goalPose.P, k) + Vector3.up * (arc * Mathf.Sin(k * Mathf.PI)), R = Quaternion.Slerp(from.R, goalPose.R, k), Fov = Mathf.Lerp(from.Fov, goalPose.Fov, k) };
            leanT -= dt; lean = Mth.Damp(lean, leanT > 0 && phase != Phase.Out ? 1 : 0, leanT > 0 ? 7 : 4, dt); if (lean > .003f) { var to = root.TransformPoint(leanAt) - cam.P; if (to.sqrMagnitude > .04f) { cam.R = Quaternion.Slerp(cam.R, Quaternion.LookRotation(to), .42f * lean); cam.Fov *= 1 - .10f * lean; } }
            var P = G.Inp.Point; lookGoal = G.Inp.Touch || G.Inp.Pad ? Vector2.zero : new Vector2(Mathf.Clamp(P.x / Mathf.Max(1, Cam.pixelWidth) - .5f, -.5f, .5f), Mathf.Clamp(P.y / Mathf.Max(1, Cam.pixelHeight) - .5f, -.5f, .5f)); if (!(lookGoal.sqrMagnitude < 1)) lookGoal = Vector2.zero; look = Vector2.Lerp(look, lookGoal, 1 - Mathf.Exp(-4 * dt)); float br = Calm ? 0 : 1; shake = Mathf.Max(0, shake - dt * 1.8f); for (int i = 0; i < stationLamp.Count; i++) if (stationLamp[i] >= 0 && stationLamp[i] < lamps.Count) G.Look.LampLevel(lamps[stationLamp[i]], i == at ? 1 : G.Look.Low ? 0 : .3f); if (stoveLamp >= 0 && stoveLamp < lamps.Count) G.Look.LampLevel(lamps[stoveLamp], .8f + .2f * Mathf.PerlinNoise(clock * 5, .5f)); float s = Mathf.Min(.6f, shake) * Mathf.Min(.6f, shake) * G.Set.Shake * br;
            var c = Cam.transform; var side = cam.R * Vector3.right; c.position = cam.P + side * (look.x * .34f * br + Mathf.Sin(clock * .37f) * .035f * br) + Vector3.up * (look.y * .2f * br + Mathf.Sin(clock * .51f) * .02f * br); c.rotation = cam.R * Quaternion.Euler(-look.y * 2.2f * br + s * 9 * (Mathf.PerlinNoise(clock * 26, .3f) - .5f), look.x * 1.4f * br + s * 9 * (Mathf.PerlinNoise(.7f, clock * 26) - .5f), s * 7 * (Mathf.PerlinNoise(clock * 22, 4.1f) - .5f)); Cam.fieldOfView = cam.Fov; Cam.nearClipPlane = .08f;
        }

        // ---------------------------------------------------------------- hands
        float repeat; bool boostWas = true, fireWas = true, driving; /* whatever was held on the way in means the lorry, not the shop */ int held; Vector2 press; bool pressed, swiped; int hover = -1;
        void Keys(float dt)
        {
            var i = G.Inp; refuse = Mathf.Max(0, refuse - dt); if (i.Back || i.Pause) { Leave(); return; }
            int mx = i.Move.x > .55f ? 1 : i.Move.x < -.55f ? -1 : 0, my = i.Move.y > .55f ? 1 : i.Move.y < -.55f ? -1 : 0; if (i.Held && !i.Pad && (i.Touch || !Keyed)) mx = my = 0; // a finger on the glass is a swipe here, not a stick
            int now = my != 0 ? my * 2 : mx; if (driving) { if (now == 0) driving = false; else now = 0; } repeat -= dt; if (now != held) { held = now; repeat = 0; } if (now != 0 && repeat <= 0) { repeat = .32f; if (my != 0) Pick(-my); else Turn(mx); }
            if (i.Next) Turn(1); if (i.Prev) Turn(-1); if (i.Pad && i.Flask) Pick(-1); if (i.Pad && i.Swap) Pick(1); bool go = i.Boost && !boostWas, back = i.Fire && !fireWas; boostWas = i.Boost; fireWas = i.Fire; if (i.Use || go && !i.Touch) Press(); else if (back) GiveBack();
            Pointer(i);
        }
        static bool Keyed { get { var k = UnityEngine.InputSystem.Keyboard.current; return k != null && k.anyKey.isPressed; } }
        void Pointer(Inp i)
        {
            if (i.Held && !pressed) { pressed = true; press = i.Point; swiped = false; } else if (!i.Held) pressed = false;
            if (pressed && !swiped) { var d = i.Point - press; if (Mathf.Abs(d.x) > Mathf.Min(Screen.width, Screen.height) * .12f && Mathf.Abs(d.x) > Mathf.Abs(d.y) * 1.4f) { swiped = true; Turn(d.x < 0 ? 1 : -1); } }
            bool blocked = OverCards(i.Point); int under = blocked ? -1 : Under(i.Point); if (!i.Touch && !i.Pad && under >= 0 && under != hover) { hover = under; if (under != focus) { focus = under; Play("ui_hover", .7f); } } if (under < 0) hover = -1;
            if (i.Tap && !swiped && !blocked) { if (at == stations.Count - 1) { Leave(); return; } if (under < 0) return; if (i.Touch && under != focus) { focus = under; Play("ui_hover", .9f); } else { focus = under; Press(); } }
        }
        /// <summary>The next station that has anything in it.</summary>
        void Turn(int dir) { int n = stations.Count; if (n == 0) return; int k = at; for (int i = 0; i < n; i++) { k = (k + dir + n) % n; if (k == n - 1 || Any(k)) break; } Go(k); }
        /// <summary>To a station: 0 blades and front, 1 back, 2 engine, 3 cab, 4 crew, 5 town, 6 the door.</summary>
        public void Go(int k, bool quiet = false)
        {
            if (stations.Count == 0) return; k = Mathf.Clamp(k, 0, stations.Count - 1); if (k == at) return; peek = 0; at = k; focus = First(k); Hold(PoseOf(k), .48f); if (!quiet) Play("whoosh", .35f, .9f + .05f * k);
        }
        void Pick(int dir) { int n = items.Count, k = focus; if (n == 0) return; for (int i = 0; i < n; i++) { k = ((k < 0 ? (dir > 0 ? -1 : 0) : k) + dir + n) % n; if (items[k].St == at) { focus = k; Play("ui_hover", .9f); return; } } }
        void Press() { if (stations.Count > 0 && at == stations.Count - 1) { Leave(); return; } if (focus >= 0 && focus < items.Count) Act(items[focus]); }

        // ---------------------------------------------------------------- lamps
        void Light()
        {
            Dark(); if (!G.Look) return; G.Look.Mood(Look.Inside, .2f); stationLamp.Clear(); var warm = new Color(1, .80f, .52f); void L(float x, float y, float z, float r, Color c) => lamps.Add(G.Look.Lamp(root.TransformPoint(new Vector3(x, y, z)), r, c));
            for (int x = -1; x < 2; x += 2) { L(x * 3.6f, 3.7f, -2.9f, 5.8f, warm * 1.5f); L(x * 3.6f, 3.7f, 3.1f, 5.8f, warm * 1.5f); } L(-2.5f, 3.5f, 4.7f, 5.2f, new Color(1, .90f, .74f) * 1.5f); /* and one for her face */ for (int i = 0; i < stations.Count; i++) { var s = stations[i]; if (s.Lamp == Vector3.zero) { stationLamp.Add(-1); continue; } stationLamp.Add(lamps.Count); L(s.Lamp.x, s.Lamp.y, s.Lamp.z, 3.9f, new Color(1, .88f, .70f) * (i < 4 ? 2.5f : i == 4 ? .75f : 1.0f)); }
            if (G.Fx) kettle = G.Fx.Steam(root.TransformPoint(new Vector3(-6.10f, 1.30f, -2.9f)), .3f); stoveLamp = lamps.Count; L(-5.45f, .75f, -2.55f, 4.4f, new Color(1, .42f, .14f) * 3.2f); L(0, 2.8f, D + .8f, 8.5f, new Color(.40f, .62f, 1) * 1.9f); L(-2.4f, 1.2f, D + .2f, 5, new Color(.42f, .64f, 1) * 1f);
        }
        int stoveLamp = -1, kettle = -1; readonly List<int> stationLamp = new(); /* one over each board: the one you stand at is up, the others are only there */
        void Spot(Item it) { if (!G.Look) return; if (spot >= 0) { G.Look.LampOff(spot); spot = -1; } if (it != null) spot = G.Look.Lamp(it.Pivot.position + root.TransformVector(it.Out * .9f + Vector3.up * .55f), 2.2f, new Color(1, .92f, .80f) * (it.Kind == Kind.Bolt ? 2.6f : .7f)); }
        void Dark() { if (G.Look) { foreach (int l in lamps) G.Look.LampOff(l); if (spot >= 0) G.Look.LampOff(spot); } lamps.Clear(); spot = -1; if (kettle >= 0 && G.Fx) G.Fx.Stop(kettle); kettle = -1; }
        static void Play(string s, float v = 1, float p = 1) { if (G.Snd) G.Snd.Play(s, v, p); }
    }
}
