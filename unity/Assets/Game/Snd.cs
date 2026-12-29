using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TenFoot
{
    /// <summary>
    /// Everything you hear. Three kinds of thing: shots (a pool of voices), hums (loops that somebody has to keep asking for, every frame) and music (sets of up to three layers that run in step).
    /// Distance and direction are worked out by hand from the camera, so that the browser and the desktop sound the same.
    /// </summary>
    public class Snd : MonoBehaviour
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        const bool Web = true;
#else
        const bool Web = false;
#endif
        /// <summary>A bar of 6/8 at a dotted crotchet of 84. The whole score is in it: 63000 samples.</summary>
        public const double Bar = 63000.0 / 44100.0;
        /// <summary>Set to go quiet while the window is not the one in front.</summary>
        public static bool MuteUnfocused;

        enum Bus { Sfx, Radio, Music, Ui }
        /// <summary>A shot and its variants: "ding" is ding_1..8.</summary>
        sealed class Fam { public string Name; public int N, Max, Last = -1; public float Vol, Near, Far, Jit, Gap, At = -9; public Bus Bus; public AudioClip[] Clips; public Voice Live; }
        sealed class Voice { public AudioSource S; public Fam F; public int I; public float Base, T0, End; }
        /// <summary>A loop. Goal is what was asked for since the last frame; nobody asks, it fades away and stops.</summary>
        sealed class Hum { public string Name; public float Vol, Up, Down, Goal, Now, Pitch = 1, Pan, Still, For, ForVol, ForPitch, Set = -1, SetPitch = 1; public bool Placed, On; public Bus Bus; public AudioSource S; public AudioClip Clip; }
        struct Later { public float T, Vol, Pitch, Unless; /* not if the same family has been heard since then (0: always) */ public Fam F; public int I; public Vector3 At; public bool Placed; }
        struct Job { public string Path; public Fam F; public int I; public Hum H; public ResourceRequest R; }

        readonly Dictionary<string, Fam> fams = new(); readonly Dictionary<string, (Fam f, int i)> exact = new(); readonly Dictionary<string, Hum> hums = new(); readonly List<Hum> humList = new(); Voice[] voices; readonly Later[] later = new Later[48]; readonly List<Job> queue = new(); readonly Job[] busy = new Job[2]; int next; string missing = "";
        readonly System.Random rng = new(97); Transform cam; Vector3 ear, right = Vector3.right; float now, master, sfx, radio, music, loud, press = 1; bool live, ready; AudioSource probe; bool touched; float touchedAt = -1;
        float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);

        // ------------------------------------------------------------------ what there is
        void F(string name, int n = 0, float vol = .7f, int max = 2, float near = 16, float far = 95, float jit = .04f, float gap = .06f, Bus bus = Bus.Sfx) { var f = new Fam { Name = name, N = Math.Max(1, n), Vol = vol, Max = max, Near = near, Far = far, Jit = jit, Gap = gap, Bus = bus }; f.Clips = new AudioClip[f.N]; fams[name] = f; for (int i = 0; i < f.N; i++) { string s = n > 0 ? name + "_" + (i + 1) : name; exact[s] = (f, i); queue.Add(new Job { Path = "Audio/Sfx/" + s, F = f, I = i }); } }
        void H(string name, float vol, float up = 6, float down = 4, bool placed = false, Bus bus = Bus.Sfx) { var h = new Hum { Name = name, Vol = vol, Up = up, Down = down, Placed = placed, Bus = bus, S = Source(name, true, 60) }; if (placed && Web) h.S.spatialBlend = 1; hums[name] = h; humList.Add(h); if (bus != Bus.Music) queue.Add(new Job { Path = "Audio/Sfx/" + name, H = h }); }
        void Table()
        {
            // in the order they are wanted: the first push happens three seconds in
            H("engine_idle", .55f, 9, 7); H("engine_low", .6f, 9, 7); H("engine_mid", .65f, 9, 7); H("engine_high", .7f, 9, 7); H("plough_soft", .8f, 11, 6); H("plough_heavy", .82f, 9, 5); H("wind_calm", .45f, .8f, .8f);
            F("ui_hover", 0, .35f, 2, bus: Bus.Ui, gap: .03f); F("ui_tap", 0, .5f, 3, bus: Bus.Ui); F("puff", 3, .8f, 3); F("ding", 8, .8f, 4, 45, 320, 0); F("thump", 3, .9f, 3, 18, 120); F("crunch", 4, .7f, 4); F("coin", 4, .55f, 4, 20, 90, .05f, .045f); F("lamp_on", 4, .85f, 4, 22, 120, .03f);
            H("scrape_road", .42f, 7, 5); H("scrape_ice", .5f, 6, 4); F("clunk", 3, .8f, 3, 18, 110); F("site_open", 3, .85f, 2, 40, 220, 0, .5f); F("biscuit", 3, .7f, 3); F("radio_on", 0, .6f, 1, bus: Bus.Radio, jit: .01f); F("radio_off", 0, .55f, 1, bus: Bus.Radio, jit: .01f); F("radio_talk", 6, 1.05f, 1, bus: Bus.Radio); H("radio_static", .3f, 8, 6, bus: Bus.Radio);
            F("ui_open", 0, .5f, 2, bus: Bus.Ui, jit: 0); F("ui_close", 0, .5f, 2, bus: Bus.Ui, jit: 0); F("deny", 0, .6f, 1, bus: Bus.Ui); F("buy", 0, .8f, 1, bus: Bus.Ui, jit: .01f); F("bolt", 0, .65f, 3, bus: Bus.Ui); F("stamp", 0, .85f, 2, bus: Bus.Ui); F("whoosh", 0, .55f, 3); F("heater_on", 0, .55f, 1); F("warm_up", 0, .65f, 1); F("horn", 2, .8f, 3, 40, 420, .01f); F("horn_1", 0, .8f, 2); F("town_cheer", 0, .75f, 2, 24, 170, .05f, 1.6f); H("turbo_whistle", .2f, 10, 7);
            F("ice_crack", 3, .7f, 2, 20, 190); F("ice_over", 0, .75f, 1); F("towed", 0, .75f, 1); H("birds_spring", .5f, .6f, .8f); H("brine", .35f, 6, 5); H("blower", .6f, 4, 3); H("flame", .65f, 10, 6); H("wind_strong", .55f, .8f, .8f); H("hot_spring", .55f, 2, 2, true); H("cat_purr", .4f, 1, 3);
            F("traffic_pass", 3, .5f, 2, 14, 85, .05f, 1.2f); F("dog_bark", 2, .5f, 1, 14, 110, .05f, .8f); F("church_bell", 0, .7f, 3, 40, 420, 0, 1); F("skates", 3, .42f, 3, 12, 60, .06f); F("penguin", 0, .6f, 1, 14, 80); F("step_snow", 4, .4f, 4, 8, 45, .06f, .05f); F("train_whistle", 0, .8f, 1, 60, 600, 0, 3);
            H("water_stream", .5f, 1.5f, 1.5f, true); H("city_hum", .5f, .7f, .7f); H("rotary", .7f, 4, 3); H("blizzard", .7f, .8f, .8f); H("avalanche_far", .8f, 3, 1.2f); F("avalanche", 0, 1, 2, 90, 600, .02f, 1); F("thaw_rise", 0, .95f, 1, jit: 0, gap: 3); H("machine_loop", .6f, 3, 3, true); F("machine_stop", 0, .85f, 1, jit: 0, gap: 3);
            H("depot", 1.15f, 1.6f, 2, true, Bus.Music); fams.Remove("horn_1"); exact["horn_1"] = (fams["horn"], 0); queue.RemoveAll(q => q.F != null && q.F.Name == "horn_1");
            // what the others call things
            A("ui_tick", "ui_hover"); A("tick", "ui_hover"); A("ui_click", "ui_tap"); A("ui_no", "deny"); A("ui_back", "ui_close"); A("paper", "ui_open", 1, .84f); A("sign", "clunk", .42f, 1.3f); A("till", "coin", 1.2f, .95f); A("lift", "ui_open", .7f, 1.15f); A("ratchet", "bolt", .75f, 1.25f); A("bolt_on", "buy"); A("hook", "clunk", .4f, 1.6f); A("hired", "horn_1", .7f, 1.12f); A("biscuits", "biscuit"); A("depot_in", "heater_on"); A("depot_out", "horn_1", .4f, 1.05f); A("door_roll", "whoosh", .9f, .7f); A("reverse", "clunk", .5f, .75f); A("hiss", "puff", .7f, 1.35f);
            A("gust", "wind_strong", .9f); A("flask", "heater_on", .8f, 1.2f); A("car_free", "site_open"); A("hush", "whoosh", .7f, .55f); A("engine_off", "clunk", .55f, .7f); A("horn_echo", "horn_2"); A("crack", "ice_crack", 1.2f, .72f); A("avalanche_land", "thump", 1.1f, .7f); A("drip", "ding_3", .3f, 1.5f); A("thaw_whoosh", "thaw_rise"); A("roof_slide", "crunch", 1, .8f); A("stream_start", "water_stream"); A("birds", "birds_spring"); A("cheer", "town_cheer"); A("avalanche_go", "avalanche");
            A("car_horn", "horn_1", .7f, 1.2f); A("tram_bell", "ding_2", .55f, .75f); A("gasp", "puff", .3f, 1.7f); A("gasp_kid", "puff", .3f, 2); A("snowball", "crunch", .7f, 1.5f); A("snow", "crunch", .7f); A("chime", "ding"); A("coins", "coin"); A("iced", "ice_over"); A("tow", "towed"); A("bark", "dog_bark"); A("bell", "church_bell"); A("step", "step_snow"); A("boost", "whoosh"); A("horn_big", "horn_2"); A("bite", "thump"); A("knock", "clunk");
            A("tin", "biscuit", .9f); A("start", "whoosh", .9f, .8f); A("milk", "whoosh", .7f, 1.1f); A("roof", "crunch", .9f, .8f); A("chuff", "puff", .7f, .7f); A("robin", "birds_spring", .5f); A("warm", "warm_up"); A("site", "site_open"); foreach (var q in new[] { "", "radio", "voice", "sheep", "hen", "crow", "melt" }) A(q, ""); // somebody else already does these, or nobody can
        }
        void A(string name, string is_, float vol = 1, float pitch = 1) { if (!fams.ContainsKey(name) && !exact.ContainsKey(name) && !hums.ContainsKey(name)) also[name] = (is_, vol, pitch); }
        readonly Dictionary<string, (string to, float vol, float pitch)> also = new(); readonly HashSet<string> strange = new();
        AudioSource Source(string name, bool loop, int priority)
        {
            var g = new GameObject(name); g.transform.SetParent(transform, false); g.transform.localPosition = Vector3.forward; var s = g.AddComponent<AudioSource>(); s.playOnAwake = false; s.loop = loop; s.priority = priority; s.dopplerLevel = 0; s.spatialBlend = 0; s.rolloffMode = AudioRolloffMode.Linear; s.minDistance = 500; s.maxDistance = 1000; s.reverbZoneMix = 0; s.volume = 0; return s;
        }

        // ------------------------------------------------------------------ for everybody
        /// <summary>A sound without a place. "ding" picks a variant (and climbs the scale when roads open one after another), "ding_3" is that one. The name of a loop rings it for a couple of seconds.</summary>
        public void Play(string name, float volume = 1, float pitch = 1) { if (Find(ref name, ref volume, ref pitch, out var f, out int i)) Fire(f, i, volume, pitch, 0); else Swell(name, volume, pitch); }
        /// <summary>The same, somewhere in the county: quieter with distance, and to the side it is on.</summary>
        public void At(string name, Vector3 where, float volume = 1, float pitch = 1) { if (Find(ref name, ref volume, ref pitch, out var f, out int i)) { float g = Hear(where, f.Near, f.Far, out float pan); if (g * volume > .012f) Fire(f, i, volume * g, pitch, pan); } else Swell(name, volume * Hear(where, 20, 140, out _), pitch); }
        void Swell(string name, float volume, float pitch) { if (name != null && hums.TryGetValue(name, out var h)) { h.For = 2.6f; h.ForVol = volume; h.ForPitch = pitch; } }
        /// <summary>In a moment.</summary>
        public void After(float seconds, string name, float volume = 1, float pitch = 1) => Put(seconds, name, default, false, volume, pitch);
        public void AfterAt(float seconds, string name, Vector3 where, float volume = 1, float pitch = 1) => Put(seconds, name, where, true, volume, pitch);
        /// <summary>Keeps a loop going. Call it every frame for as long as it should be heard (loops: see audio/sfx/LIST.md); it fades by itself when nobody does.</summary>
        public void Hold(string name, float volume = 1, float pitch = 1) { if (name != null && hums.TryGetValue(name, out var h) && volume > h.Goal) { h.Goal = volume; h.Pitch = pitch; h.Pan = 0; } }
        public void HoldAt(string name, Vector3 where, float volume = 1, float pitch = 1, float near = 12, float far = 80) { if (name != null && hums.TryGetValue(name, out var h)) { float g = Hear(where, near, far, out float pan) * volume; if (g > h.Goal) { h.Goal = g; h.Pitch = pitch; h.Pan = pan; } } }

        bool Find(ref string name, ref float vol, ref float pitch, out Fam f, out int i)
        {
            i = -1; f = null; if (name == null) return false; if (also.TryGetValue(name, out var a)) { if (a.to.Length == 0) return false; name = a.to; vol *= a.vol; pitch *= a.pitch; } if (fams.TryGetValue(name, out f)) { if (f.Name == "ding") pitch = 1; return true; } if (exact.TryGetValue(name, out var e)) { f = e.f; i = e.i; return true; }
            if (ready && !hums.ContainsKey(name) && strange.Count < 40 && strange.Add(name)) Debug.Log("TFD snd: nobody knows what \"" + name + "\" sounds like"); return false;
        }
        void Put(float s, string name, Vector3 at, bool placed, float vol, float pitch, bool unless = false)
        {
            if (!Find(ref name, ref vol, ref pitch, out var f, out int i)) return; int k = 0; for (int j = 0; j < later.Length; j++) { if (later[j].F == null) { k = j; break; } if (later[j].T < later[k].T) k = j; } later[k] = new Later { T = now + Mathf.Max(0, s), F = f, I = i, At = at, Placed = placed, Vol = vol, Pitch = pitch, Unless = unless ? now - .05f : 0 };
        }
        float hushK = 1, hushGoal = 1, hushRate = 1; bool crowd; float crowdAt;
        /// <summary>Everything that goes on by itself (engine, wind, music) sinks to a level in so many seconds. 1 brings it back. Single sounds, the radio and the ending are not touched.</summary>
        public void Quiet(float level, float seconds) { hushGoal = Mathf.Clamp01(level); hushRate = 1 / Mathf.Max(.05f, seconds); }
        /// <summary>People along the verge, for as long as it is on.</summary>
        public void Crowd(bool on) { crowd = on; crowdAt = now + .8f; }

        /// <summary>How loud, and how far to the side (-1..1).</summary>
        float Hear(Vector3 w, float near, float far, out float pan) { Vector3 d = w - ear; float l = d.magnitude; pan = Mathf.Clamp(Vector3.Dot(d, right) / Mathf.Max(l, 9) * .8f, -.8f, .8f); if (l <= near) return 1; if (l >= far) return 0; float k = (far - l) / (far - near); return k * k; }
        float Gain(Bus b) => b == Bus.Radio ? radio : b == Bus.Music ? music : sfx;

        int chain; float chainAt = -99;
        int Scale() { if (now - chainAt > 20) chain = 0; chainAt = now; int k = chain++; return k < 8 ? k : 5 + (k - 5) % 3; }
        int Pick(Fam f)
        {
            if (f.N == 1) return 0; if (f.Name == "ding") return Scale(); if (f.Name == "horn") return 0; int i = rng.Next(f.N - (f.Last >= 0 ? 1 : 0)); if (f.Last >= 0 && i >= f.Last) i++; return i;
        }
        void Fire(Fam f, int i, float vol, float pitch, float pan)
        {
            if (!live || vol <= 0 || float.IsNaN(vol) || Gain(f.Bus) <= 0) return; var l = f.Live;
            // the same thing twice at once is one louder thing
            if (now - f.At < f.Gap && (i < 0 || i == f.Last) && l != null && l.F == f && now < l.End) { l.Base = Mathf.Min(l.Base + vol * f.Vol * .2f, Mathf.Max(l.Base, f.Vol * 1.15f)); l.S.volume = Mathf.Clamp01(l.Base * Gain(f.Bus)); return; }
            if (i < 0) i = Pick(f); var c = f.Clips[i]; if (!c) { for (int k = 0; k < f.N && !c; k++) c = f.Clips[k]; if (!c) return; } if (c.loadState != AudioDataLoadState.Loaded) { if (c.loadState == AudioDataLoadState.Unloaded) c.LoadAudioData(); return; }
            Voice v = null, old = null; int n = 0; float b = vol * f.Vol; for (int k = 0; k < voices.Length; k++) { var o = voices[k]; if (now >= o.End) { v ??= o; continue; } if (o.F == f) { n++; if (old == null || o.T0 < old.T0) old = o; } }
            if (n >= f.Max) { if (old.Base > b * 3) return; v = old; } else if (v == null) { float w = float.MaxValue; for (int k = 0; k < voices.Length; k++) { var o = voices[k]; float s = o.Base * (o.End - now) / Mathf.Max(.1f, o.End - o.T0); if (s < w) { w = s; v = o; } } if (w > b) return; }
            float p = Mathf.Clamp(pitch * (1 + R(-f.Jit, f.Jit)), .3f, 3); if (v.S.isPlaying) v.S.Stop(); v.F = f; v.I = i; v.Base = b * (Web && Mathf.Abs(pan) > .05f ? 1.25f : 1); v.T0 = now; v.End = now + c.length / p + .03f; f.At = now; f.Last = i; f.Live = v;
            Pan(v.S, pan); v.S.clip = c; v.S.pitch = p; v.S.volume = Mathf.Clamp01(v.Base * Gain(f.Bus)); v.S.Play();
        }
        /// <summary>A flat source has no left and right in a browser, but one with a place does: put it on a circle round the listener.</summary>
        static void Pan(AudioSource s, float pan)
        {
            if (!Web) { s.panStereo = pan; return; } bool side = Mathf.Abs(pan) > .05f; s.spatialBlend = side ? 1 : 0; if (side) Place(s, pan);
        }
        static void Place(AudioSource s, float pan) { float a = pan * 1.3f; s.transform.localPosition = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)); }

        // ------------------------------------------------------------------ setting up
        public void Init()
        {
            Table(); voices = new Voice[Web || Application.isMobilePlatform ? 16 : 24]; for (int i = 0; i < voices.Length; i++) voices[i] = new Voice { S = Source("shot " + i, false, 128), End = -1 }; talker = Source("radio", false, 20);
            for (int i = 0; i < 2; i++) { decks[i] = new Deck(); for (int k = 0; k < 3; k++) decks[i].S[k] = Source("music " + i + "abc"[k], true, 0); } Ears(); if (!GetComponent<AudioListener>()) gameObject.AddComponent<AudioListener>(); AudioListener.volume = 1; AudioListener.pause = false;
            live = !Web; if (Web) { probe = Source("probe", true, 200); try { var c = AudioClip.Create("quiet", 22050, 1, 22050, false); c.SetData(new float[22050], 0); probe.clip = c; probe.volume = .001f; probe.Play(); } catch (Exception e) { Debug.LogWarning("TFD snd probe: " + e.Message); probe = null; } }
#if !UNITY_WEBGL
            if (Boot.Arg("sndrec") is string tape) gameObject.AddComponent<SndTape>().Path = tape;
#endif
            tell = Boot.Arg("sndlog") != null; G.On += Heard; AudioSettings.OnAudioConfigurationChanged += Rewired; ready = true;
        }
        /// <summary>There can only be one pair, and ours stays put.</summary>
        void Ears() { if (G.Eye && G.Eye.Cam && G.Eye.Cam.TryGetComponent<AudioListener>(out var l)) l.enabled = false; }
        void OnDestroy() { G.On -= Heard; AudioSettings.OnAudioConfigurationChanged -= Rewired; AudioListener.pause = false; }
        void OnApplicationPause(bool p) { AudioListener.pause = p; }
        void OnApplicationFocus(bool f) { if (MuteUnfocused) AudioListener.pause = !f; else if (f) AudioListener.pause = false; }
        /// <summary>Somebody pulled the headphones out: every source has stopped, start again.</summary>
        void Rewired(bool device) { foreach (var h in humList) { h.On = false; h.Now = 0; } foreach (var d in decks) if (d != null && d.On) d.Again = true; }

        void Load()
        {
            for (int k = 0; k < busy.Length; k++)
            {
                if (busy[k].R != null)
                {
                    if (!busy[k].R.isDone) continue; var j = busy[k]; busy[k] = default; var c = j.R.asset as AudioClip; if (!c) { missing += (missing == "" ? "" : ", ") + j.Path.Substring(j.Path.LastIndexOf('/') + 1); continue; }
                    if (c.loadState == AudioDataLoadState.Unloaded) c.LoadAudioData(); if (j.F != null) j.F.Clips[j.I] = c; else { j.H.Clip = c; j.H.S.clip = c; }
                }
                if (next < queue.Count) { var j = queue[next++]; j.R = Resources.LoadAsync<AudioClip>(j.Path); busy[k] = j; if (next == queue.Count) queue.Clear(); if (queue.Count == 0) next = 0; }
            }
            if (missing != "" && queue.Count == 0 && busy[0].R == null && busy[1].R == null) { Debug.LogWarning("TFD snd: not there: " + missing); missing = ""; }
        }
        /// <summary>A browser keeps quiet until somebody touches the page. Nothing is started before that, so nothing comes in halfway.</summary>
        void Unlock()
        {
            if (live) return; if (!touched) { touched = Keyboard.current != null && Keyboard.current.anyKey.isPressed || Mouse.current != null && (Mouse.current.leftButton.isPressed || Mouse.current.rightButton.isPressed) || Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed; if (touched) touchedAt = now; }
            bool going = probe && probe.time > .02f; if (going || touched && now - touchedAt > 1.5f) { live = true; if (probe) { probe.Stop(); Destroy(probe.gameObject); probe = null; } Debug.Log("TFD snd: on"); }
        }

        // ------------------------------------------------------------------ the frame
        public void Step(float dt)
        {
            if (!ready) return; now += Time.captureDeltaTime > 0 ? Time.captureDeltaTime : Mathf.Min(Time.unscaledDeltaTime, .25f); dt = Mathf.Clamp(dt, 0, .1f); var set = G.Set; master = Mathf.Clamp01(set.Master) * 1.2f; sfx = Mathf.Clamp01(set.Sfx) * master; radio = Mathf.Clamp01(set.Radio) * master * 1.1f; music = Mathf.Clamp01(set.Music) * master;
            var c = G.Eye ? G.Eye.Cam : null; if (c && c.transform != cam) { cam = c.transform; Ears(); } if (cam) { Vector3 tr = G.At(G.Truck.Pos, 1); ear = Vector3.Lerp(cam.position, tr, .6f); right = cam.right; }
            Load(); Unlock(); mode = G.Boot.Mode; hushK = Mathf.MoveTowards(hushK, hushGoal, dt * hushRate); if (crowd && now >= crowdAt) { crowdAt = now + R(2.4f, 5.5f); Fire(fams["town_cheer"], 0, R(.35f, .65f), R(.92f, 1.08f), R(-.7f, .7f)); }
            Lorry(dt); Air(dt); Talking(dt); Score(dt);
            // shots that were waiting, and what they do to the rest
            loud = 0; for (int i = 0; i < later.Length; i++) { ref var l = ref later[i]; if (l.F == null || now < l.T) continue; var f = l.F; float g = 1, pan = 0; if (l.Unless > 0 && f.At >= l.Unless) { l.F = null; continue; } if (l.Placed) g = Hear(l.At, f.Near, f.Far, out pan); if (g * l.Vol > .012f) Fire(f, l.I, l.Vol * g, l.Pitch, pan); l.F = null; }
            for (int i = 0; i < voices.Length; i++) { var v = voices[i]; if (now >= v.End) continue; float g = Mathf.Clamp01(v.Base * Gain(v.F.Bus)); if (Mathf.Abs(g - v.S.volume) > .004f) v.S.volume = g; if (now - v.T0 < .3f) loud += v.Base * v.Base; }
            if (tell && now > tellAt) Tell(); press = Mathf.MoveTowards(press, 1 / (1 + .3f * Mathf.Max(0, loud - .7f)), dt * (loud > .7f ? 9 : 1.6f)); for (int i = 0; i < humList.Count; i++) Run(humList[i], dt);
        }
        void Run(Hum h, float dt)
        {
            float k = h.Bus == Bus.Sfx ? press * (1 - .32f * talkK) * hushK : h.Bus == Bus.Music ? press * (1 - .5f * talkK) * hushK : 1; if (h.For > 0) { h.For -= dt; if (h.ForVol > h.Goal) { h.Goal = h.ForVol; h.Pitch = h.ForPitch; } } float g = Mathf.Clamp01(h.Goal) * h.Vol; h.Goal = 0; h.Now = Mth.Damp(h.Now, g, g > h.Now ? h.Up : h.Down, dt); float v = Mathf.Clamp01(h.Now * k * Gain(h.Bus)); if (!live || !h.Clip) return;
            if (v < .003f) { if (h.On && (h.Still += dt) > 1.5f) { h.S.Stop(); h.On = false; } v = 0; } else h.Still = 0;
            if (!h.On) { if (v <= 0 || h.Clip.loadState != AudioDataLoadState.Loaded) return; h.On = true; h.S.volume = 0; h.Set = 0; h.S.pitch = h.SetPitch = Mathf.Clamp(h.Pitch, .3f, 3); h.S.timeSamples = h.Bus == Bus.Music ? 0 : rng.Next(Math.Max(1, h.Clip.samples - 1)); if (h.Placed) { if (Web) Place(h.S, h.Pan); else h.S.panStereo = h.Pan; } h.S.Play(); }
            if (Mathf.Abs(v - h.Set) > .002f || v == 0 && h.Set != 0) h.S.volume = h.Set = v; float p = Mathf.Clamp(h.Pitch, .3f, 3); if (Mathf.Abs(p - h.SetPitch) > .003f) h.S.pitch = h.SetPitch = p;
            if (h.Placed) { if (Web) Place(h.S, h.Pan); else if (Mathf.Abs(h.S.panStereo - h.Pan) > .01f) h.S.panStereo = Mathf.MoveTowards(h.S.panStereo, h.Pan, dt * 3); }
        }

        bool tell; float tellAt;
        /// <summary>-sndlog 1: what is sounding, once a second.</summary>
        void Tell()
        {
            tellAt = now + 1; var b = new System.Text.StringBuilder("TFD snd "); b.Append(now.ToString("0")).Append("s ").Append(mode).Append(live ? "" : " (locked)").Append(" v ").Append(v.ToString("0.0")).Append(" depth ").Append(depth.ToString("0.00")).Append(" load ").Append(load.ToString("0.00")).Append(" gear ").Append(gear).Append(" rev ").Append(rev.ToString("0.00")).Append(" |"); foreach (var h in humList) if (h.On && h.Set > .01f) b.Append(' ').Append(h.Name).Append(' ').Append(h.Set.ToString("0.00")).Append('@').Append(h.SetPitch.ToString("0.00"));
            b.Append(" | "); foreach (var d in decks) if (d.Set != null) b.Append(d.Set).Append(d.On ? " " : " (waiting) ").Append((d.On ? d.S[0].time : 0).ToString("0.0")).Append("s ").Append(d.V[0].ToString("0.00")).Append('/').Append(d.V[1].ToString("0.00")).Append('/').Append(d.V[2].ToString("0.00")).Append(d.N == 3 && d.On && d.C[1] ? " apart " + (d.S[0].timeSamples - d.S[1].timeSamples) : "").Append("; "); b.Append("| shots"); foreach (var o in voices) if (now < o.End) b.Append(' ').Append(o.F.Name).Append(o.I + 1); if (Speaking) b.Append(" talk ").Append(who); b.Append(" dsp ").Append(AudioSettings.dspTime.ToString("0.0")); Debug.Log(b.ToString());
        }

        // ------------------------------------------------------------------ Maureen
        Mode mode, was = Mode.Title; float v, depth, load, rev, shift, worn, crust, idle, flare, tired; int gear;
        static readonly float[] Hz = { 25.5f, 40.5f, 60, 85.5f }; readonly Hum[] engine = new Hum[4];
        static readonly float[] Up = { .3f, .62f, 9 }, Low = { 0, .3f, .62f };
        void Lorry(float dt)
        {
            var t = G.Truck; if (!t || G.R == null) return; ref readonly var last = ref t.Last; var T = G.R.T; bool drive = mode == Mode.Play || mode == Mode.Ending || mode == Mode.Title, on = mode != Mode.Depot, up = t.Reversing || t.Following || mode == Mode.Ending; engine[0] ??= hums["engine_idle"]; engine[1] ??= hums["engine_low"]; engine[2] ??= hums["engine_mid"]; engine[3] ??= hums["engine_high"];
            if (was == Mode.Depot && on) flare = .8f; was = mode; float speed = drive ? Mathf.Abs(t.Speed) : 0, d = drive ? last.Depth : 0, ld = drive ? Mathf.Clamp01(t.Load) : 0; if (float.IsNaN(speed)) speed = 0; if (float.IsNaN(d)) d = 0;
            v = Mth.Damp(v, speed, 9, dt); depth = Mth.Damp(depth, d, d > depth ? 13 : 6, dt); load = Mth.Damp(load, ld, 6, dt); float amb = mode switch { Mode.Play => 1, Mode.Title => .6f, Mode.Ending => .5f, Mode.Credits => .3f, Mode.Thaw => .3f, Mode.Map => .35f, Mode.Menu => .2f, _ => 0 };
            // gearbox: three gears, a breath between them
            float top = Mathf.Max(6, T.TopSpeed), x = v / top; if (gear < 2 && x > Up[gear] + .02f) { gear++; shift = .24f; } else if (gear > 0 && x < Low[gear] - .06f) { gear--; shift = .1f; } shift -= dt;
            float gt = Mathf.Clamp01((x - Low[gear]) / ((gear == 2 ? 1.05f : Up[gear]) - Low[gear])), goal = gear == 0 ? Mathf.Lerp(0, .78f, gt) : Mathf.Lerp(.4f + .05f * gear, .84f + .06f * gear, gt); goal += load * .1f; if (shift > 0) goal -= .16f;
            float charge = drive ? Mathf.Clamp01(t.Charge) : 0, surge = drive ? Mathf.Clamp01(t.Surge) : 0; bool boost = surge > 0; if (charge > .02f) goal = Mathf.Max(goal, Mathf.Lerp(.42f, 1.05f, charge)); if (boost) goal = Mathf.Max(goal, .85f + .25f * surge); if (flare > 0) { flare -= dt; goal = Mathf.Max(goal, .5f * flare); }
            rev = Mth.Damp(rev, goal, goal > rev ? 4.5f : 6.5f, dt); float wob = Noise.Value(now * 1.7f, 3.3f) - .5f, hz = 25.5f * Mathf.Pow(88 / 25.5f, Mathf.Clamp(rev, 0, 1.12f)) * (1 + wob * .028f), lg = Mathf.Log(hz);
            // steady driving tires the ear, so she settles down behind the snow; any change brings her back
            tired = Mathf.MoveTowards(tired, Mathf.Abs(goal - rev) < .06f && load < .5f ? 1 : 0, dt * (Mathf.Abs(goal - rev) < .06f ? .12f : 1.2f)); float body = (.52f + .3f * load + .22f * Mathf.Clamp01(goal - rev) * 3 + .14f * charge + .3f * surge) * (1 - .3f * tired) * (shift > 0 ? .7f : 1) * amb;
            for (int i = 0; i < 4; i++)
            {
                float c = Mathf.Log(Hz[i]), w = lg < c ? i == 0 ? 1 : Mathf.InverseLerp(Mathf.Log(Hz[i - 1]), c, lg) : i == 3 ? 1 : 1 - Mathf.InverseLerp(c, Mathf.Log(Hz[i + 1]), lg); engine[i].Goal = Mathf.Max(engine[i].Goal, Mathf.Sin(w * Mathf.PI * .5f) * body); engine[i].Pitch = hz / Hz[i];
            }
            Hold("turbo_whistle", Mathf.Max(charge * charge, surge * .8f, load * Mathf.Clamp01(rev) * .3f) * amb, .7f + .65f * Mathf.Max(charge, rev * .6f) + .1f * surge);
            // the snow. It breathes: two slow waves that never line up, and it leans with the wheel
            float b1 = Noise.Value(now * .37f, 1.7f), b2 = Noise.Value(now * 1.3f, 8.1f), breath = .62f + .4f * b1 + .16f * b2, flow = Mth.Smooth(.4f, 5.5f, v), bare = up ? 0 : 1 - Mth.Smooth(.03f, .22f, depth), deep = Mth.Smooth(.5f, 1.7f, depth);
            float soft = Mth.Smooth(.03f, .3f, depth) * (1 - .5f * deep) * flow * breath * (1 + .12f * Mathf.Abs(t.Steer)); if (mode == Mode.Ending) soft *= .5f; Hold("plough_soft", soft, .92f + .14f * Noise.Value(now * .29f, 4.4f) + .1f * Mathf.Clamp01(x) - .06f * deep);
            Hold("plough_heavy", deep * (.45f + .55f * load) * Mathf.Max(Mth.Smooth(.2f, 3.5f, v), load > .6f ? .2f : 0) * (.66f + .3f * Noise.Value(now * .41f, 6.2f) + .16f * b2), .9f + .16f * Noise.Value(now * .33f, 2.2f) + .06f * Mathf.Clamp01(x));
            // steel on the road, for as long as that is news
            if (drive && v > .8f && !up) { var s = G.C.SurfaceAt(t.Pos.X, t.Pos.Z); int reg = (int)G.C.RegionOf(t.Pos.X, t.Pos.Z); bool thawed = Thawed(reg), ice = s == Surf.Ice && !thawed; float hard = s switch { Surf.Asphalt => 1, Surf.Cobble => .9f, Surf.Paving => .85f, Surf.Gravel => .6f, Surf.Rock => .7f, Surf.Dirt => .25f, Surf.Ice => 0, _ => .1f }, fast = Mth.Smooth(.8f, 7, v); if (thawed && !ice) hard *= .15f; float sc = (bare * .85f + .1f) * fast * (1 - .68f * worn) * (.7f + .45f * b1); worn = Mathf.MoveTowards(worn, bare > .5f ? 1 : 0, dt * (bare > .5f ? .22f : .5f)); if (ice) Hold("scrape_ice", Mathf.Max(sc, .3f * fast * (last.Polished > 0 ? 1 : .4f)), .94f + .12f * Noise.Value(now * .31f, 7.7f)); else Hold("scrape_road", sc * hard, (s == Surf.Cobble ? .86f : .95f) + .1f * Noise.Value(now * .5f, 5.5f)); if (ice && (crack -= dt) < 0) { crack = R(7, 22); float a = R(0, 6.28f), r = R(20, 90); At("ice_crack", new Vector3(t.Pos.X + Mathf.Sin(a) * r, ear.y, t.Pos.Z + Mathf.Cos(a) * r), R(.35f, .8f), R(.8f, 1.05f)); } } else worn = Mathf.MoveTowards(worn, 0, dt * .4f);
            if (drive && last.Crust && v > .5f && (crust -= dt) < 0) { crust = R(.16f, .36f) / Mathf.Clamp(v / 5, .6f, 1.5f); Fire(fams["crunch"], -1, R(.35f, .7f) * (.6f + .4f * load), R(.88f, 1.08f), R(-.25f, .25f)); }
            // what is bolted on
            bool spin = mode == Mode.Play && !up; if (spin && T.BladeId == "blower") Hold("blower", (.2f + .8f * Mth.Smooth(.05f, .8f, depth) * Mathf.Max(.4f, flow)) * amb * (.9f + .15f * b2), .9f + .12f * Mathf.Clamp01(rev) - .07f * load); if (spin && (T.BladeId == "rotary" || T.Rotary && T.BladeId == null)) Hold("rotary", (.24f + .76f * Mth.Smooth(.05f, .9f, depth) * Mathf.Max(.4f, flow)) * amb * (.9f + .15f * b2), .92f + .1f * Mathf.Clamp01(rev) - .06f * load);
            if (drive && t.Flaming) Hold("flame", .85f + .2f * b2, .95f + .1f * b1); if (drive && T.Brine && v > 1) Hold("brine", .75f * flow * (1 - .45f * worn), 1); if (T.Cat && mode is Mode.Play or Mode.Depot && T.Cat) { idle = v < .5f ? idle + dt : 0; if (idle > 3) Hold("cat_purr", .7f); }
        }
        float crack = 6;
        static bool Thawed(int r) { var a = G.R?.S?.Thawed; return a != null && r >= 0 && r < a.Length && a[r]; }

        // ------------------------------------------------------------------ the air
        float airAt, aCalm, aStrong, aBliz, aBirds, aCity, aStream, rumble; Vector3 stream, rumbleAt; float bell = 40;
        void Air(float dt)
        {
            if (G.R == null || G.C == null) return; var p = G.Truck.Pos; var s = G.R.S;
            if (now >= airAt)
            {
                airAt = now + .25f; int r = (int)G.C.RegionOf(p.X, p.Z); bool spring = Thawed(r); float y = G.Floor(p.X, p.Z), gust = Noise.Value(now * .09f, 2.5f), storm = spring || s.Ended && !(G.Acts && G.Acts.Storm > .2f) ? 0 : r == 4 ? .5f + .5f * Mth.Smooth(105, 180, y) : r == 2 ? .5f * Mth.Smooth(55, 125, y) : r == 3 ? .22f : r == 1 ? .15f : .05f; if (G.Acts) storm = Mathf.Clamp01(storm * .6f + G.Acts.Storm * .5f); float blow = G.Acts ? G.Acts.Gust : 0;
                aCalm = (spring ? .35f : .5f + .45f * gust) * (1 - .7f * storm); aStrong = Mathf.Min(1, Mth.Smooth(.12f, .7f, storm + (gust - .5f) * .35f) * (.6f + .4f * gust) + blow * (spring ? .12f : .35f)); aBliz = Mth.Smooth(.45f, .95f, storm) * (.65f + .45f * Noise.Value(now * .14f, 9.5f)); aBirds = spring && !(s.Ended && !s.Endless && mode == Mode.Ending) ? .9f : 0; if (mode == Mode.Thaw) aBirds = song == "thaw" ? .5f : aBirds * .4f;
                aCity = 0; if (G.C.Regions != null && G.C.Regions.Length > 3 && G.C.Regions[3] != null) { var c = G.C.Regions[3]; aCity = (1 - Mth.Smooth(c.Radius * .7f, c.Radius * 1.35f, (c.Centre - p).Len)) * (Thawed(3) ? .95f : .25f + .35f * Share(3)); }
                aStream = 0; float best = 55 * 55; var st = G.C.Streams; if (st != null) for (int i = 0; i < st.Count; i++) { var a = st[i]; if (a == null) continue; for (int k = 0; k < a.Length; k += 2) { float d = (a[k] - p).Len2; if (d < best && Thawed((int)G.C.RegionOf(a[k].X, a[k].Z))) { best = d; stream = new Vector3(a[k].X, y, a[k].Z); aStream = 1; } } }
            }
            float m = mode switch { Mode.Play => 1, Mode.Title => .8f, Mode.Depot => .22f, Mode.Map => .5f, Mode.Menu => .4f, Mode.Thaw => .8f, _ => .7f }; if (G.Acts) m *= 1 - Mathf.Clamp01(G.Acts.Hang);
            Hold("wind_calm", Mathf.Min(1, aCalm + .3f * Mth.Smooth(9, 18, v)) * m, .95f + .1f * Noise.Value(now * .11f, 1)); Hold("wind_strong", aStrong * m, .92f + .14f * Noise.Value(now * .13f, 5)); Hold("blizzard", aBliz * m, .94f + .1f * Noise.Value(now * .1f, 7)); Hold("birds_spring", aBirds * m); Hold("city_hum", aCity * m);
            if (aStream > 0) HoldAt("water_stream", stream, m, 1, 8, 55); if (G.C.SpringR > 0) HoldAt("hot_spring", new Vector3(G.C.Spring.X, ear.y, G.C.Spring.Z), m, 1, G.C.SpringR + 5, G.C.SpringR + 55);
            if ((!s.Ended || endAt > 0 && fams["machine_stop"].At < endAt) && G.C.Machine.Len2 > 1) HoldAt("machine_loop", new Vector3(G.C.Machine.X, ear.y, G.C.Machine.Z), m, 1, 12, 75);
            if (rumble > 0) { rumble -= dt; HoldAt("avalanche_far", rumbleAt, Mathf.Clamp01(rumble * .5f), .95f, 120, 700); }
            // the church strikes now and then, once somebody can get at the rope
            if (mode == Mode.Play && (bell -= dt) < 0) { bell = R(70, 130); var sites = G.C.Sites; if (sites != null && s.SiteOpen != null) for (int i = 0; i < sites.Length && i < s.SiteOpen.Length; i++) if (sites[i].Kind == SiteKind.Church && s.SiteOpen[i]) { var at = G.At(sites[i].Pos, 12); int n = 1 + rng.Next(3); for (int k = 0; k < n; k++) AfterAt(k * 2.6f, "church_bell", at, .55f); break; } }
        }
        float Share(int r) { try { return Mathf.Clamp01(G.R.RegionProgress(r)); } catch { return 0; } }

        // ------------------------------------------------------------------ Radio Mither
        AudioSource talker; float talk, talkNext, talkEnd, talkK, voice = 1; bool onAir; string who = ""; int lastWord = -1;
        /// <summary>Somebody says something for about so many seconds. No words, but you can tell who it is.</summary>
        public void Talk(string speaker, float seconds)
        {
            speaker ??= ""; if (seconds <= 0) seconds = 2.5f; seconds = Mathf.Min(seconds, 14); if (talk > 0 && speaker == who) { talk = Mathf.Max(talk, seconds); return; }
            who = speaker; talk = seconds; voice = Voice01(speaker); if (!onAir) { onAir = true; Play("radio_on"); talkNext = now + .55f; talk += .5f; } else talkNext = Mathf.Max(now + .12f, Mathf.Min(talkEnd, now + .5f));
        }
        /// <summary>Stops them.</summary>
        public void Hush() { talk = 0; }
        public bool Speaking => talk > 0 || onAir;
        static float Voice01(string s) { if (s.StartsWith("Pauline") || s == "" || s.StartsWith("Radio")) return 1; if (s.Contains("child") || s.Contains("Child") || s.Contains("Tim")) return 1.32f; uint h = 7; for (int i = 0; i < s.Length; i++) h = h * 31 + s[i]; return .8f + .38f * ((Noise.Mix(h) & 1023) / 1023f); }
        void Talking(float dt)
        {
            if (mode == Mode.Menu) { talkK = Mathf.MoveTowards(talkK, 0, dt * 2); return; } bool say = talk > 0; talkK = Mathf.MoveTowards(talkK, say ? 1 : 0, dt * (say ? 4 : 1.1f)); if (!onAir) return; Hold("radio_static", .8f);
            if (say)
            {
                talk -= dt; if (now >= talkNext && talk > .3f && live)
                {
                    var f = fams["radio_talk"]; int i = rng.Next(f.N - (lastWord >= 0 ? 1 : 0)); if (lastWord >= 0 && i >= lastWord) i++; lastWord = i; var c = f.Clips[i]; if (!c || c.loadState != AudioDataLoadState.Loaded || radio <= 0) talkNext = now + .5f; else { float p = voice * R(.96f, 1.05f); talker.Stop(); talker.clip = c; talker.pitch = p; talker.volume = Mathf.Clamp01(f.Vol * radio * R(.88f, 1)); talker.Play(); talkEnd = now + c.length / p; talkNext = talkEnd + (rng.Next(4) == 0 ? R(.22f, .45f) : R(.03f, .12f)); }
                }
            }
            else if (now > talkEnd + .1f) { onAir = false; who = ""; Play("radio_off"); }
        }

        // ------------------------------------------------------------------ music
        sealed class Deck { public readonly AudioSource[] S = new AudioSource[3]; public readonly AudioClip[] C = new AudioClip[3]; public readonly ResourceRequest[] Q = new ResourceRequest[3]; public readonly float[] G = new float[3], V = { -1, -1, -1 }; public string Set; public int N; public bool Loading, On, Once, Again; public float Level, Goal, Rate = 1; public double T0, FadeAt; }
        readonly Deck[] decks = new Deck[2]; int cur; float work, run, rest, played, span = 170, near; bool bOn, cOn, spring, endingDone, ended; string song; bool songOnce; int region = -1, regionNew = -1; float regionFor;
        static readonly string[] Sets = { "village", "lake", "pass", "city", "station" };
        /// <summary>Seconds into the piece that is playing, or -1.</summary>
        public float SongTime { get { var d = decks[cur]; return d != null && d.On && AudioSettings.dspTime >= d.T0 ? d.S[0].time : -1; } }
        /// <summary>The name of the piece that is playing, or null.</summary>
        public string Playing => decks[cur] is { On: true } d ? d.Set : null;
        /// <summary>0..1 through the current half bar (three quavers): for anything that would like to sway.</summary>
        public float Beat { get { float t = SongTime; if (t < 0) t = now; return (float)(t / (Bar / 2) % 1); } }
        /// <summary>Asks for a piece by name instead of whatever the place would play: "ending", "thaw", "trailer", "title". It comes in at once, and asking again while it plays changes nothing. Once: it ends by itself, and the county carries on. Null: see SongEnd.</summary>
        public void Song(string name, bool once = true) { if (name == null) { SongEnd(); return; } if (name == song || gone.Contains(name)) return; song = name; songOnce = once; soon = null; if (name == "ending") { endingDone = false; ended = true; } }
        /// <summary>Back to what the place plays. A piece that ends by itself is allowed to finish, unless it is cut.</summary>
        public void SongEnd(bool cut = false) { if (cut || !songOnce || Playing != song) song = null; }
        /// <summary>Have it ready: it is going to be asked for soon.</summary>
        public void SongSoon(string name) { if (Playing != name) soon = name; }
        string soon; readonly HashSet<string> gone = new();
        string Want() { string w = Ask(); return w != null && gone.Contains(w) ? null : w; }
        string Ask()
        {
            if (song != null) return song; switch (mode)
            {
                case Mode.Title: return "title"; case Mode.Depot: return null; case Mode.Ending: return ended && !endingDone ? "ending" : null; case Mode.Credits: return ended && !endingDone ? "ending" : "title"; case Mode.Thaw: if (ended && !endingDone) return null; break;
            }
            return rest > 0 || region < 0 ? null : Thawed(region) && spring ? "spring_a" : Sets[region];
        }
        static bool Single(string s) => s is "title" or "thaw" or "spring_a" or "ending" or "depot" or "trailer";
        static bool Prompt(string s) => s is "thaw" or "ending" or "trailer";
        void Score(float dt)
        {
            // where we are, once we have been there for a moment
            var p = G.Truck.Pos; int r = (int)G.C.RegionOf(p.X, p.Z); if (r > 4) r = 4; if (region < 0) { region = r; spring = Thawed(r); } else if (r != region) { if (r != regionNew) { regionNew = r; regionFor = 0; } regionFor += dt; if (regionFor > 3) { region = r; rest = 0; played = 0; spring = Thawed(r); work *= .5f; run = 0; } } else regionNew = r;
            bool busyNow = mode == Mode.Play && depth > .08f && v > 1.5f; work = Mathf.Clamp01(work + dt * (busyNow ? .16f : -.04f)); run = Mathf.Max(0, run - dt / 55); if (work > .5f) bOn = true; else if (work < .12f) bOn = false; if (run > .6f) cOn = true; else if (run < .12f) cOn = false;
            // the garage has a radio of its own
            near = 0; var dp = G.C.Depot; Hum w = hums["depot"]; if (dp.Len2 > 1) { float d = (dp - p).Len; if (!w.Clip && (d < 140 || mode == Mode.Depot) && queue.Count == 0 && busy[0].R == null) { if (!w.On && !asked) { asked = true; queue.Add(new Job { Path = "Audio/Music/depot", H = w }); } } if (mode == Mode.Depot) { near = 1; Hold("depot", 1); } else if (mode == Mode.Play) { near = (1 - Mth.Smooth(7, 22, d)) * .55f; HoldAt("depot", new Vector3(dp.X, ear.y, dp.Z), .5f, 1, 6, 32); } }
            float all = music * press * (1 - .5f * talkK) * (mode == Mode.Depot && song == null ? 0 : 1 - near) * (mode switch { Mode.Map => .75f, Mode.Menu => .55f, _ => 1 }); double dsp = AudioSettings.dspTime; string want = Want(); var a = decks[cur]; var b = decks[1 - cur];
            if (mode != Mode.Depot || song != null) Turn(want, a, b, dsp, dt); a = decks[cur]; b = decks[1 - cur]; Mix(a, all, dsp, dt); Mix(b, all, dsp, dt);
        }
        bool asked;
        void Turn(string want, Deck a, Deck b, double dsp, float dt)
        {
            // a piece that has had its say
            if (a.On && a.Once && dsp > a.T0 + 1 && !a.S[0].isPlaying && !AudioListener.pause && !a.Again) { if (a.Set == "ending") endingDone = true; if (song == a.Set) song = null; Free(a); return; }
            if (a.On && !a.Once && mode == Mode.Play && a.Goal > 0) { played += dt; if (played > span) { float left = a.C[0] ? a.C[0].length - a.S[0].time : 0; if (left < Bar * 2) { Fade(a, dsp, 3.2f); rest = R(24, 55); played = 0; span = R(150, 260); spring = !spring; return; } } }
            if (rest > 0) rest -= dt; if (soon != null && !b.On && b.Set != soon && a.Set != soon && !gone.Contains(soon)) { Free(b); Fetch(b, soon); } if (b.Loading) Fetched(b); if (!live) { if (want != null && a.Set != want && !a.On) { Free(a); Fetch(a, want); } Fetched(a); return; }
            if (want == null) { if (a.On && a.Goal > 0) Fade(a, dsp, mode is Mode.Ending or Mode.Play ? 2.5f : 1.2f); return; }
            if (a.Set == want) { if (a.On) { if (a.Goal <= 0 && !Prompt(want)) { a.Goal = 1; a.Rate = .7f; a.FadeAt = 0; } } else if (Fetched(a)) Begin(a, dsp + .12, Prompt(want) || want == "title"); return; }
            if (!a.On) { if (b.Set == want) { cur = 1 - cur; return; } Free(a); Fetch(a, want); return; }
            // the other deck comes in on a bar line, and this one goes out on it
            if (b.Set != want) { if (b.On && b.Level > .02f && b.Goal > 0) return; if (b.On && b.Level > .02f && !Prompt(want)) return; Free(b); Fetch(b, want); return; }
            if (b.On || !Fetched(b)) return; double t = dsp + .08; if (!Prompt(want) && a.Level > .05f && a.S[0].isPlaying) { double left = Bar - a.S[0].time % Bar; if (left < .1) left += Bar; t = dsp + left; } Begin(b, t, Prompt(want)); Fade(a, t, Prompt(want) ? .9f : (float)Bar * 1.5f); cur = 1 - cur; played = 0;
        }
        void Fetch(Deck d, string set)
        {
            d.Set = set; d.N = Single(set) ? 1 : 3; d.Loading = true; for (int i = 0; i < d.N; i++) d.Q[i] = Resources.LoadAsync<AudioClip>("Audio/Music/" + (d.N == 1 ? set : set + "_" + (i == 0 ? "a" : i == 1 ? "b" : "c")));
        }
        bool Fetched(Deck d)
        {
            if (d.Set == null) return false; bool all = true; for (int i = 0; i < d.N; i++)
            {
                if (d.Q[i] != null) { if (!d.Q[i].isDone) { all = false; continue; } d.C[i] = d.Q[i].asset as AudioClip; d.S[i].clip = d.C[i]; d.Q[i] = null; if (d.C[i] && d.C[i].loadState == AudioDataLoadState.Unloaded) d.C[i].LoadAudioData(); }
                if (d.C[i] && d.C[i].loadState == AudioDataLoadState.Loading) all = false;
            }
            d.Loading = !all; if (all && !d.C[0]) { Debug.LogWarning("TFD snd: no music called " + d.Set); gone.Add(d.Set); if (song == d.Set) song = null; if (d.Set == "ending") endingDone = true; Free(d); return false; } return all;
        }
        void Begin(Deck d, double t, bool full)
        {
            d.On = true; d.Again = false; d.Once = d.Set is "thaw" or "ending" or "trailer" || song == d.Set && songOnce; d.T0 = t; d.Goal = 1; d.FadeAt = 0; d.Level = full ? 1 : 0; d.Rate = 1 / (float)Bar; bool one = d.N == 1; d.G[0] = 1; d.G[1] = one || !bOn ? 0 : 1; d.G[2] = one || !cOn ? 0 : 1;
            for (int i = 0; i < d.N; i++) { d.V[i] = -1; if (!d.C[i]) continue; var s = d.S[i]; s.Stop(); s.loop = !d.Once; s.pitch = 1; s.volume = 0; s.time = 0; s.PlayScheduled(t); }
        }
        void Fade(Deck d, double at, float seconds) { d.Goal = 0; d.FadeAt = at; d.Rate = 1 / Mathf.Max(.05f, seconds); }
        void Free(Deck d)
        {
            for (int i = 0; i < 3; i++) { var s = d.S[i]; if (d.On) s.Stop(); s.clip = null; var c = d.C[i]; if (d.Q[i] != null && d.Q[i].isDone) c = d.Q[i].asset as AudioClip; d.Q[i] = null; d.C[i] = null; if (c) Resources.UnloadAsset(c); d.V[i] = -1; } d.Set = null; d.On = d.Again = d.Once = false; d.Level = 0; d.Goal = 0;
        }
        void Mix(Deck d, float all, double dsp, float dt)
        {
            if (!d.On) return; if (d.Again && live) { d.Again = false; Begin(d, dsp + .15, false); } if (d.Goal > d.Level && dsp >= d.T0 || d.Goal < d.Level && dsp >= d.FadeAt) d.Level = Mathf.MoveTowards(d.Level, d.Goal, d.Rate * dt);
            if (d.Goal <= 0 && d.Level <= 0) { if (d == decks[cur] && dsp < d.FadeAt + .1) return; string s = d.Set; if (s == "ending") endingDone = true; if (song == s && songOnce) song = null; Free(d); return; }
            if (d.N == 3) { d.G[1] = Mathf.MoveTowards(d.G[1], bOn ? 1 : 0, dt * (bOn ? .35f : .12f)); d.G[2] = Mathf.MoveTowards(d.G[2], cOn ? 1 : 0, dt * (cOn ? .5f : .1f)); } float lv = Mathf.Sin(d.Level * Mathf.PI * .5f) * all * (d.Set == "ending" ? 1.35f : hushK);
            for (int i = 0; i < d.N; i++) { if (!d.C[i]) continue; float g = Mathf.Clamp01(lv * Mathf.Sin(d.G[i] * Mathf.PI * .5f)); if (Mathf.Abs(g - d.V[i]) > .002f || g == 0 && d.V[i] != 0) d.S[i].volume = d.V[i] = g; }
        }

        // ------------------------------------------------------------------ what happens
        float warmAt = -99, endAt;
        void Heard(GameEvent e)
        {
            if (!ready) return; var c = G.C; switch (e.Kind)
            {
                case Ev.SegmentOpen:
                    {
                        var s = c.Segments != null && e.A >= 0 && e.A < c.Segments.Length ? c.Segments[e.A] : null; Vector3 at = s != null ? G.At(s.Mid, 2) : ear; AfterAt(.02f, "puff", at, .9f); Put(.28f, "ding", at, true, .9f, 1, true); AfterAt(.24f, "coin", at, .6f); work = 1; run = Mathf.Min(1.3f, run + .36f); if (rest > 4 && rest < 40) rest = 4; break;
                    }
                case Ev.SiteOpen:
                    {
                        var s = c.Sites != null && e.A >= 0 && e.A < c.Sites.Length ? c.Sites[e.A] : null; Put(.3f, "site_open", default, false, .9f, 1, true); Play("puff", .6f); int n = Mathf.Clamp((int)e.V, 0, 4); for (int k = 0; k < n; k++) After(.75f + k * .17f, "biscuit", .75f, .96f + k * .05f); work = 1; run = Mathf.Min(1.3f, run + .5f); if (rest > 4 && rest < 40) rest = 4; if (s == null) break; var at = G.At(s.Pos, 2);
                        switch (s.Kind)
                        {
                            case SiteKind.Church: for (int k = 0; k < 3; k++) AfterAt(1.4f + k * 1.9f, "church_bell", at, .9f); break; case SiteKind.Train: AfterAt(1.2f, "train_whistle", at); AfterAt(2.6f, "town_cheer", at); break; case SiteKind.Bandstand: case SiteKind.Pub: case SiteKind.Cinema: case SiteKind.Hotel: case SiteKind.School: AfterAt(1, "town_cheer", at, .9f); break;
                            case SiteKind.Car: case SiteKind.Van: AfterAt(1.1f, "horn_1", at, .4f, 1.25f); break; case SiteKind.Bus: case SiteKind.Tram: AfterAt(1.1f, "horn_1", at, .5f, .85f); break; case SiteKind.Boat: AfterAt(1, "horn_1", at, .5f, .6f); break;
                            case SiteKind.Animal: string key = s.Key ?? ""; AfterAt(.9f, key.Contains("penguin") ? "penguin" : key.Contains("cat") ? "cat_purr" : "dog_bark", at, 1); break;
                        }
                        break;
                    }
                case Ev.Radio: Talk(e.Who, e.Text == null ? 2.5f : Mathf.Clamp(.9f + e.Text.Length * .052f, 1.6f, 9)); break;
                case Ev.ThawStart: Song("thaw"); After(.15f, "ice_crack", .5f, .8f); After(1, "ice_crack", .35f, .95f); Put(2.8f, "thaw_rise", default, false, 1, 1, true); break;
                case Ev.ThawDone: Put(.6f, "town_cheer", default, false, .8f, 1, true); spring = true; played = 0; rest = 0; break;
                case Ev.Bought: if (mode != Mode.Depot) { Play("buy"); After(.34f, "bolt", .8f, 1); After(.62f, "bolt", .7f, 1.06f); } break;
                case Ev.HeatLow: Play("ice_crack", .4f, 1.3f); break;
                case Ev.IcedOver: Play("ice_over"); break;
                case Ev.Towed: Play("towed"); break;
                case Ev.Warm: if (now - warmAt > 40) { warmAt = now; Play("warm_up", .7f); } break;
                case Ev.Avalanche:
                    {
                        var s = c.Slopes != null && e.A >= 0 && e.A < c.Slopes.Length ? c.Slopes[e.A] : null; rumbleAt = s != null ? G.At(V2.Lerp(s.Top, s.Bottom, .5f), 5) : ear; rumble = 8; Put(2.4f, "avalanche", rumbleAt, true, 1, 1, true); break;
                    }
                case Ev.DriverHired: Put(.3f, "horn_1", default, false, .6f, 1.1f, true); break;
                case Ev.DriverRoute: Play("stamp", .8f); break;
                case Ev.Secret: Play("site_open", .8f, 1.12f); After(.5f, "ding_8", .5f); After(.7f, "ding_6", .4f); break;
                case Ev.Notice: Put(.4f, "ui_open", default, false, .8f, .84f, true); break;
                case Ev.Ending: endAt = now; ended = true; endingDone = false; song = null; soon = "ending"; Put(14, "machine_stop", default, false, 1, 1, true); break;
                case Ev.Toast: Put(.05f, "ui_open", default, false, .45f, 1, true); break;
                case Ev.BusRound: Play("coin", .7f); Play("horn_1", .25f, .9f); break;
                case Ev.Milestone: Play("ding_5", .6f); After(.12f, "ding_7", .55f); After(.24f, "ding_8", .55f); After(.3f, "town_cheer", .5f); break;
            }
        }
    }
#if !UNITY_WEBGL
    /// <summary>-sndrec file.wav: everything the listener hears, for checking and for the trailer. Sits next to the listener.</summary>
    public class SndTape : MonoBehaviour
    {
        public string Path; System.IO.FileStream f; byte[] buf = new byte[8192]; int rate, ch; long size; readonly object gate = new();
        void Start() { rate = AudioSettings.outputSampleRate; try { f = System.IO.File.Create(Path); f.Write(new byte[44], 0, 44); } catch (Exception e) { Debug.LogWarning("TFD snd tape: " + e.Message); f = null; } }
        void OnAudioFilterRead(float[] d, int channels)
        {
            lock (gate) { if (f == null) return; ch = channels; int n = d.Length * 2; if (buf.Length < n) buf = new byte[n]; for (int i = 0; i < d.Length; i++) { float x = d[i] * 32767; short v = (short)(x > 32767 ? 32767 : x < -32768 ? -32768 : x); buf[i * 2] = (byte)v; buf[i * 2 + 1] = (byte)(v >> 8); } f.Write(buf, 0, n); size += n; }
        }
        void OnDisable()
        {
            lock (gate) { if (f == null) return; f.Position = 0; if (ch < 1) ch = 2; using (var w = new System.IO.BinaryWriter(f)) { w.Write(0x46464952); w.Write((int)(36 + size)); w.Write(0x45564157); w.Write(0x20746d66); w.Write(16); w.Write((short)1); w.Write((short)ch); w.Write(rate); w.Write(rate * ch * 2); w.Write((short)(ch * 2)); w.Write((short)16); w.Write(0x61746164); w.Write((int)size); } f = null; }
        }
    }
#endif
}
